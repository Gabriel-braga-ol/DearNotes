using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace DearNotes.Models
{
    /// <summary>
    /// Regras de texto da checklist das notas. No arquivo, os itens usam o
    /// markdown "- [ ] " e "- [x] "; no editor, o início do item é um marcador
    /// invisível de dois caracteres, sobre o qual a interface desenha a caixa
    /// de seleção. O primeiro caractere guarda o estado e o segundo completa a
    /// largura reservada para a caixa e o espaço até o texto.
    /// </summary>
    public static class ChecklistText
    {
        // EM SPACE e EM QUAD têm a mesma largura e não desenham nada: trocar
        // um pelo outro marca o item sem mover o texto da linha.
        public const char UncheckedMark = '\u2003';
        public const char CheckedMark = '\u2001';
        public const char MarkerSpacer = '\u2009';
        public const int MarkerLength = 2;

        public const string UncheckedMarkdown = "- [ ] ";
        public const string CheckedMarkdown = "- [x] ";

        private const string UppercaseCheckedMarkdown = "- [X] ";

        private static readonly char[] newLineCharacters = ['\r', '\n'];

        private static readonly string[] typedUncheckedPrefixes = ["[]", "[ ]", "- []", "- [ ]"];
        private static readonly string[] typedCheckedPrefixes = ["[x]", "[X]", "- [x]", "- [X]"];

        public static string UncheckedMarker { get; } = new([UncheckedMark, MarkerSpacer]);

        public static string CheckedMarker { get; } = new([CheckedMark, MarkerSpacer]);

        public static string ToEditorText(string? markdown)
        {
            return ConvertLines(markdown, ToEditorLine);
        }

        public static string ToMarkdown(string? editorText)
        {
            return ConvertLines(editorText, ToMarkdownLine);
        }

        public static int GetLineStart(string text, int index)
        {
            ArgumentNullException.ThrowIfNull(text);

            int position = Math.Clamp(index, 0, text.Length);
            int previousBreak = position == 0
                ? -1
                : text.LastIndexOfAny(newLineCharacters, position - 1);

            return previousBreak + 1;
        }

        public static int GetLineEnd(string text, int index)
        {
            ArgumentNullException.ThrowIfNull(text);

            return FindLineEnd(text, GetLineStart(text, index));
        }

        public static ChecklistState GetState(string text, int lineStart)
        {
            ArgumentNullException.ThrowIfNull(text);

            if (lineStart < 0 ||
                lineStart + MarkerLength > text.Length ||
                text[lineStart + 1] != MarkerSpacer)
            {
                return ChecklistState.None;
            }

            return text[lineStart] switch
            {
                UncheckedMark => ChecklistState.Unchecked,
                CheckedMark => ChecklistState.Checked,
                _ => ChecklistState.None
            };
        }

        /// <summary>
        /// Início de cada linha do texto que é um item de checklist.
        /// </summary>
        public static IEnumerable<int> GetItemLineStarts(string text)
        {
            ArgumentNullException.ThrowIfNull(text);

            return GetItemLineStartsIterator(text);
        }

        /// <summary>
        /// Fim do texto do item, sem os espaços que sobram no fim da linha.
        /// </summary>
        public static int GetItemContentEnd(string text, int lineStart)
        {
            ArgumentNullException.ThrowIfNull(text);

            int contentStart = lineStart + MarkerLength;
            int contentEnd = FindLineEnd(text, lineStart);

            while (contentEnd > contentStart && char.IsWhiteSpace(text[contentEnd - 1]))
            {
                contentEnd--;
            }

            return contentEnd;
        }

        /// <summary>
        /// Transforma as linhas da seleção em itens ou, se todas já forem
        /// itens, devolve-as ao texto normal. Numa seleção de várias linhas,
        /// as linhas em branco ficam como estão.
        /// </summary>
        public static ChecklistEdit? ToggleLines(string text, int selectionStart, int selectionLength)
        {
            ArgumentNullException.ThrowIfNull(text);

            List<int> lineStarts = GetSelectedLineStarts(text, selectionStart, selectionLength);
            List<int> targets = lineStarts.Count == 1
                ? lineStarts
                : lineStarts.Where(lineStart => !IsBlankLine(text, lineStart)).ToList();

            if (targets.Count == 0)
            {
                return null;
            }

            bool allAreItems = targets.All(lineStart => GetState(text, lineStart) != ChecklistState.None);

            List<TextEdit> edits = allAreItems
                ? targets.Select(lineStart => new TextEdit(lineStart, MarkerLength, string.Empty)).ToList()
                : targets
                    .Where(lineStart => GetState(text, lineStart) == ChecklistState.None)
                    .Select(lineStart => new TextEdit(lineStart, 0, UncheckedMarker))
                    .ToList();

            return new ChecklistEdit(edits);
        }

        /// <summary>
        /// Marca ou desmarca o item da linha que contém o índice.
        /// </summary>
        public static ChecklistEdit? ToggleCheck(string text, int index)
        {
            ArgumentNullException.ThrowIfNull(text);

            int lineStart = GetLineStart(text, index);
            char? newMark = GetState(text, lineStart) switch
            {
                ChecklistState.Unchecked => CheckedMark,
                ChecklistState.Checked => UncheckedMark,
                _ => null
            };

            return newMark is char mark
                ? new ChecklistEdit([new TextEdit(lineStart, 1, mark.ToString())])
                : null;
        }

        /// <summary>
        /// Converte "[] ", "[ ] " (ou a forma markdown, com hífen) digitado no
        /// início da linha em item. Chamado antes de o espaço ser inserido.
        /// </summary>
        public static ChecklistEdit? ConvertTypedPrefix(string text, int caretIndex)
        {
            ArgumentNullException.ThrowIfNull(text);

            int lineStart = GetLineStart(text, caretIndex);
            string typed = text[lineStart..Math.Clamp(caretIndex, lineStart, text.Length)];

            string? marker = typedUncheckedPrefixes.Contains(typed, StringComparer.Ordinal)
                ? UncheckedMarker
                : typedCheckedPrefixes.Contains(typed, StringComparer.Ordinal)
                    ? CheckedMarker
                    : null;

            return marker is null
                ? null
                : new ChecklistEdit([new TextEdit(lineStart, typed.Length, marker)], lineStart + MarkerLength);
        }

        /// <summary>
        /// Enter num item: num item vazio, remove a caixa; nos demais, a parte
        /// depois do cursor vai para um novo item desmarcado na linha de baixo.
        /// </summary>
        public static ChecklistEdit? BreakLine(string text, int caretIndex, string newLine)
        {
            ArgumentNullException.ThrowIfNull(text);
            ArgumentException.ThrowIfNullOrEmpty(newLine);

            int lineStart = GetLineStart(text, caretIndex);
            int contentStart = lineStart + MarkerLength;

            if (GetState(text, lineStart) == ChecklistState.None || caretIndex < contentStart)
            {
                return null;
            }

            if (FindLineEnd(text, lineStart) == contentStart)
            {
                return new ChecklistEdit([new TextEdit(lineStart, MarkerLength, string.Empty)], lineStart);
            }

            string insertion = newLine + UncheckedMarker;

            return new ChecklistEdit([new TextEdit(caretIndex, 0, insertion)], caretIndex + insertion.Length);
        }

        /// <summary>
        /// Backspace logo depois da caixa remove a caixa e mantém o texto.
        /// </summary>
        public static ChecklistEdit? RemoveMarkerBeforeCaret(string text, int caretIndex)
        {
            ArgumentNullException.ThrowIfNull(text);

            int lineStart = GetLineStart(text, caretIndex);

            return GetState(text, lineStart) != ChecklistState.None && caretIndex == lineStart + MarkerLength
                ? new ChecklistEdit([new TextEdit(lineStart, MarkerLength, string.Empty)], lineStart)
                : null;
        }

        /// <summary>
        /// Delete no fim da linha anterior a um item junta o texto do item à
        /// linha, sem deixar o marcador invisível no meio dela.
        /// </summary>
        public static ChecklistEdit? JoinNextItem(string text, int caretIndex)
        {
            ArgumentNullException.ThrowIfNull(text);

            if (caretIndex < 0 || caretIndex >= text.Length || caretIndex != GetLineEnd(text, caretIndex))
            {
                return null;
            }

            int nextLineStart = SkipNewLine(text, caretIndex);

            return GetState(text, nextLineStart) != ChecklistState.None
                ? new ChecklistEdit(
                    [new TextEdit(caretIndex, nextLineStart - caretIndex + MarkerLength, string.Empty)],
                    caretIndex)
                : null;
        }

        /// <summary>
        /// Posição válida para o cursor: num item, ele não fica antes nem no
        /// meio do marcador.
        /// </summary>
        public static int SnapCaret(string text, int caretIndex)
        {
            ArgumentNullException.ThrowIfNull(text);

            int lineStart = GetLineStart(text, caretIndex);
            int contentStart = lineStart + MarkerLength;

            return GetState(text, lineStart) != ChecklistState.None && caretIndex < contentStart
                ? contentStart
                : caretIndex;
        }

        /// <summary>
        /// Destino da seta para a esquerda no início do texto de um item: o fim
        /// da linha anterior, pulando o marcador. Nulo quando a seta segue o
        /// comportamento normal.
        /// </summary>
        public static int? MoveCaretLeft(string text, int caretIndex)
        {
            ArgumentNullException.ThrowIfNull(text);

            int lineStart = GetLineStart(text, caretIndex);

            if (GetState(text, lineStart) == ChecklistState.None || caretIndex != lineStart + MarkerLength)
            {
                return null;
            }

            return lineStart == 0 ? caretIndex : PreviousLineEnd(text, lineStart);
        }

        /// <summary>
        /// Posição equivalente de um índice depois das alterações, que estão
        /// em ordem crescente e se referem ao texto original.
        /// </summary>
        public static int MapIndex(int index, IReadOnlyList<TextEdit> edits)
        {
            ArgumentNullException.ThrowIfNull(edits);

            int shift = 0;

            foreach (TextEdit edit in edits)
            {
                if (index >= edit.End)
                {
                    shift += edit.Delta;
                }
                else if (index >= edit.Start)
                {
                    return edit.Start + shift + edit.Replacement.Length;
                }
            }

            return index + shift;
        }

        private static IEnumerable<int> GetItemLineStartsIterator(string text)
        {
            int lineStart = 0;

            while (true)
            {
                if (GetState(text, lineStart) != ChecklistState.None)
                {
                    yield return lineStart;
                }

                int lineEnd = FindLineEnd(text, lineStart);

                if (lineEnd == text.Length)
                {
                    yield break;
                }

                lineStart = SkipNewLine(text, lineEnd);
            }
        }

        private static string ToEditorLine(string line)
        {
            if (line.StartsWith(UncheckedMarkdown, StringComparison.Ordinal))
            {
                return UncheckedMarker + line[UncheckedMarkdown.Length..];
            }

            if (line.StartsWith(CheckedMarkdown, StringComparison.Ordinal) ||
                line.StartsWith(UppercaseCheckedMarkdown, StringComparison.Ordinal))
            {
                return CheckedMarker + line[CheckedMarkdown.Length..];
            }

            return line;
        }

        private static string ToMarkdownLine(string line)
        {
            return GetState(line, 0) switch
            {
                ChecklistState.Unchecked => UncheckedMarkdown + line[MarkerLength..],
                ChecklistState.Checked => CheckedMarkdown + line[MarkerLength..],
                _ => line
            };
        }

        private static string ConvertLines(string? text, Func<string, string> convertLine)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            var builder = new StringBuilder(text.Length);
            int lineStart = 0;

            while (true)
            {
                int lineEnd = FindLineEnd(text, lineStart);
                builder.Append(convertLine(text[lineStart..lineEnd]));

                if (lineEnd == text.Length)
                {
                    return builder.ToString();
                }

                int nextLineStart = SkipNewLine(text, lineEnd);
                builder.Append(text, lineEnd, nextLineStart - lineEnd);
                lineStart = nextLineStart;
            }
        }

        private static List<int> GetSelectedLineStarts(string text, int selectionStart, int selectionLength)
        {
            int start = Math.Clamp(selectionStart, 0, text.Length);
            int end = Math.Clamp(selectionStart + selectionLength, start, text.Length);

            // Uma seleção que termina no começo de uma linha não inclui essa linha.
            if (end > start && GetLineStart(text, end) == end)
            {
                end = PreviousLineEnd(text, end);
            }

            var lineStarts = new List<int>();
            int lineStart = GetLineStart(text, start);
            int lastLineStart = GetLineStart(text, end);

            while (true)
            {
                lineStarts.Add(lineStart);

                int lineEnd = FindLineEnd(text, lineStart);

                if (lineStart >= lastLineStart || lineEnd == text.Length)
                {
                    return lineStarts;
                }

                lineStart = SkipNewLine(text, lineEnd);
            }
        }

        private static bool IsBlankLine(string text, int lineStart)
        {
            // O marcador é feito de espaços: um item vazio não conta como em branco.
            int lineEnd = FindLineEnd(text, lineStart);

            return GetState(text, lineStart) == ChecklistState.None &&
                   string.IsNullOrWhiteSpace(text[lineStart..lineEnd]);
        }

        private static int FindLineEnd(string text, int lineStart)
        {
            int lineBreak = text.IndexOfAny(newLineCharacters, lineStart);

            return lineBreak < 0 ? text.Length : lineBreak;
        }

        private static int SkipNewLine(string text, int lineEnd)
        {
            bool isCrLf = text[lineEnd] == '\r' &&
                          lineEnd + 1 < text.Length &&
                          text[lineEnd + 1] == '\n';

            return lineEnd + (isCrLf ? 2 : 1);
        }

        private static int PreviousLineEnd(string text, int lineStart)
        {
            bool isCrLf = lineStart >= 2 &&
                          text[lineStart - 1] == '\n' &&
                          text[lineStart - 2] == '\r';

            return lineStart - (isCrLf ? 2 : 1);
        }
    }
}
