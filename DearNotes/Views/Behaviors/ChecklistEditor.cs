using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using DearNotes.Models;

namespace DearNotes.Views.Behaviors
{
    /// <summary>
    /// Edição dos itens de checklist num campo de texto de nota: atalhos,
    /// conversão de "[] " digitado, Enter, Backspace e Delete nos itens,
    /// cursor fora do marcador invisível e cópia e colagem em markdown.
    /// As regras do texto ficam em <see cref="ChecklistText"/>; aqui elas
    /// são aplicadas ao <see cref="TextBox"/> como uma única ação de desfazer.
    /// </summary>
    public static class ChecklistEditor
    {
        private const string SpaceInput = " ";

        private static readonly KeyEventHandler previewKeyDownHandler = OnPreviewKeyDown;
        private static readonly TextCompositionEventHandler previewTextInputHandler = OnPreviewTextInput;
        private static readonly RoutedEventHandler selectionChangedHandler = OnSelectionChanged;
        private static readonly DataObjectPastingEventHandler pastingHandler = OnPasting;
        private static readonly DataObjectCopyingEventHandler copyingHandler = OnCopying;

        // Durante a aplicação de uma alteração, o cursor passa por posições
        // intermediárias que não devem ser corrigidas.
        private static bool isApplyingEdit;

        public static readonly DependencyProperty IsEnabledProperty =
            DependencyProperty.RegisterAttached(
                "IsEnabled",
                typeof(bool),
                typeof(ChecklistEditor),
                new PropertyMetadata(false, OnIsEnabledChanged));

        /// <summary>
        /// Cor da nota (#RRGGBB), usada pelas caixas de seleção desenhadas
        /// sobre o campo.
        /// </summary>
        public static readonly DependencyProperty NoteColorProperty =
            DependencyProperty.RegisterAttached(
                "NoteColor",
                typeof(string),
                typeof(ChecklistEditor),
                new PropertyMetadata(null));

        public static bool GetIsEnabled(DependencyObject element)
        {
            ArgumentNullException.ThrowIfNull(element);

            return (bool)element.GetValue(IsEnabledProperty);
        }

        public static void SetIsEnabled(DependencyObject element, bool value)
        {
            ArgumentNullException.ThrowIfNull(element);

            element.SetValue(IsEnabledProperty, value);
        }

        public static string? GetNoteColor(DependencyObject element)
        {
            ArgumentNullException.ThrowIfNull(element);

            return (string?)element.GetValue(NoteColorProperty);
        }

        public static void SetNoteColor(DependencyObject element, string? value)
        {
            ArgumentNullException.ThrowIfNull(element);

            element.SetValue(NoteColorProperty, value);
        }

        /// <summary>
        /// Marca ou desmarca o item que começa em <paramref name="lineStart"/>,
        /// mantendo a seleção atual.
        /// </summary>
        public static void ToggleCheckAt(TextBox textBox, int lineStart)
        {
            ArgumentNullException.ThrowIfNull(textBox);

            Apply(textBox, ChecklistText.ToggleCheck(textBox.Text, lineStart));
        }

        private static void OnIsEnabledChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
        {
            if (element is not TextBox textBox)
            {
                return;
            }

            textBox.PreviewKeyDown -= previewKeyDownHandler;
            textBox.PreviewTextInput -= previewTextInputHandler;
            textBox.SelectionChanged -= selectionChangedHandler;
            DataObject.RemovePastingHandler(textBox, pastingHandler);
            DataObject.RemoveCopyingHandler(textBox, copyingHandler);

            if ((bool)e.NewValue)
            {
                textBox.PreviewKeyDown += previewKeyDownHandler;
                textBox.PreviewTextInput += previewTextInputHandler;
                textBox.SelectionChanged += selectionChangedHandler;
                DataObject.AddPastingHandler(textBox, pastingHandler);
                DataObject.AddCopyingHandler(textBox, copyingHandler);
            }
        }

        private static void OnPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (sender is not TextBox textBox)
            {
                return;
            }

            ChecklistEdit? edit = GetKeyEdit(textBox, e.Key, Keyboard.Modifiers);

            if (edit is not null)
            {
                Apply(textBox, edit);
                e.Handled = true;
                return;
            }

            e.Handled = TryMoveCaretLeft(textBox, e.Key, Keyboard.Modifiers);
        }

        private static ChecklistEdit? GetKeyEdit(TextBox textBox, Key key, ModifierKeys modifiers)
        {
            string text = textBox.Text;
            int caretIndex = textBox.CaretIndex;
            bool hasSelection = textBox.SelectionLength > 0;

            return (key, modifiers) switch
            {
                (Key.C, ModifierKeys.Control | ModifierKeys.Shift) =>
                    ChecklistText.ToggleLines(text, textBox.SelectionStart, textBox.SelectionLength),
                (Key.Return, ModifierKeys.Control) =>
                    ChecklistText.ToggleCheck(text, caretIndex),
                (Key.Return, ModifierKeys.None) when !hasSelection =>
                    ChecklistText.BreakLine(text, caretIndex, Environment.NewLine),
                (Key.Back, ModifierKeys.None) when !hasSelection =>
                    ChecklistText.RemoveMarkerBeforeCaret(text, caretIndex),
                (Key.Delete, ModifierKeys.None) when !hasSelection =>
                    ChecklistText.JoinNextItem(text, caretIndex),
                _ => null
            };
        }

        private static bool TryMoveCaretLeft(TextBox textBox, Key key, ModifierKeys modifiers)
        {
            if (key != Key.Left || modifiers != ModifierKeys.None || textBox.SelectionLength > 0)
            {
                return false;
            }

            int? target = ChecklistText.MoveCaretLeft(textBox.Text, textBox.CaretIndex);

            if (target is not int caretIndex)
            {
                return false;
            }

            textBox.CaretIndex = caretIndex;
            return true;
        }

        private static void OnPreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            if (sender is not TextBox textBox ||
                e.Text != SpaceInput ||
                textBox.SelectionLength > 0)
            {
                return;
            }

            ChecklistEdit? edit = ChecklistText.ConvertTypedPrefix(textBox.Text, textBox.CaretIndex);

            if (edit is not null)
            {
                Apply(textBox, edit);
                e.Handled = true;
            }
        }

        private static void OnSelectionChanged(object sender, RoutedEventArgs e)
        {
            if (isApplyingEdit || sender is not TextBox textBox || textBox.SelectionLength > 0)
            {
                return;
            }

            int snapped = ChecklistText.SnapCaret(textBox.Text, textBox.CaretIndex);

            if (snapped != textBox.CaretIndex)
            {
                textBox.CaretIndex = snapped;
            }
        }

        private static void OnPasting(object sender, DataObjectPastingEventArgs e)
        {
            if (e.DataObject.GetData(DataFormats.UnicodeText) is not string pasted)
            {
                return;
            }

            string converted = ChecklistText.ToEditorText(pasted);

            if (converted != pasted)
            {
                e.DataObject = new DataObject(DataFormats.UnicodeText, converted);
            }
        }

        private static void OnCopying(object sender, DataObjectCopyingEventArgs e)
        {
            if (e.DataObject.GetData(DataFormats.UnicodeText) is not string copied)
            {
                return;
            }

            // Fora do editor, os marcadores seriam espaços soltos: copia em markdown.
            string markdown = ChecklistText.ToMarkdown(copied);

            if (markdown != copied)
            {
                e.DataObject.SetData(DataFormats.UnicodeText, markdown);
                e.DataObject.SetData(DataFormats.Text, markdown);
            }
        }

        private static void Apply(TextBox textBox, ChecklistEdit? edit)
        {
            if (edit is null || edit.Edits.Count == 0)
            {
                return;
            }

            int selectionStart = textBox.SelectionStart;
            int selectionEnd = selectionStart + textBox.SelectionLength;

            isApplyingEdit = true;
            textBox.BeginChange();

            try
            {
                // De trás para a frente, para que os índices das alterações
                // seguintes continuem valendo.
                foreach (TextEdit textEdit in edit.Edits.OrderByDescending(textEdit => textEdit.Start))
                {
                    textBox.Select(textEdit.Start, textEdit.Length);
                    textBox.SelectedText = textEdit.Replacement;
                }
            }
            finally
            {
                textBox.EndChange();
                isApplyingEdit = false;
            }

            if (edit.CaretIndex is int caretIndex)
            {
                textBox.Select(caretIndex, 0);
                return;
            }

            int newStart = ChecklistText.MapIndex(selectionStart, edit.Edits);
            int newEnd = ChecklistText.MapIndex(selectionEnd, edit.Edits);
            textBox.Select(newStart, newEnd - newStart);
        }
    }
}
