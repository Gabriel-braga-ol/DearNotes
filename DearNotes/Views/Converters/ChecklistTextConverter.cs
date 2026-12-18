using System;
using System.Globalization;
using System.Windows.Data;
using DearNotes.Models;

namespace DearNotes.Views.Converters
{
    /// <summary>
    /// Converte o conteúdo da nota entre o markdown da checklist gravado no
    /// arquivo ("- [ ] " e "- [x] ") e os marcadores do editor, sobre os quais
    /// as caixas de seleção são desenhadas.
    /// </summary>
    public sealed class ChecklistTextConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return ChecklistText.ToEditorText(value as string);
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return ChecklistText.ToMarkdown(value as string);
        }
    }
}
