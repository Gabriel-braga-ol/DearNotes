using DearNotes.Models;

namespace DearNotes.Tests
{
    public sealed class ChecklistTextTests
    {
        private const string NewLine = "\r\n";

        private static readonly string uncheckedMarker = ChecklistText.UncheckedMarker;
        private static readonly string checkedMarker = ChecklistText.CheckedMarker;

        [Fact]
        public void ToEditorText_ConvertsMarkdownItemsAndKeepsOtherLines()
        {
            string markdown = "Compras\r\n- [ ] pão\n- [x] leite\r\n- [X] café\n  - [ ] recuado\n-[ ] sem espaço";

            string editorText = ChecklistText.ToEditorText(markdown);

            Assert.Equal(
                $"Compras\r\n{uncheckedMarker}pão\n{checkedMarker}leite\r\n{checkedMarker}café\n  - [ ] recuado\n-[ ] sem espaço",
                editorText);
        }

        [Fact]
        public void ToMarkdown_ConvertsMarkersBackToMarkdown()
        {
            string editorText = $"{uncheckedMarker}pão{NewLine}{checkedMarker}leite{NewLine}{uncheckedMarker}";

            Assert.Equal($"- [ ] pão{NewLine}- [x] leite{NewLine}- [ ] ", ChecklistText.ToMarkdown(editorText));
        }

        [Theory]
        [InlineData("")]
        [InlineData("texto sem itens")]
        [InlineData("- [ ] a\r\n- [x] b\n\nfim\r\n")]
        [InlineData("- [ ] ")]
        public void ToMarkdown_AfterToEditorText_RoundTrips(string markdown)
        {
            Assert.Equal(markdown, ChecklistText.ToMarkdown(ChecklistText.ToEditorText(markdown)));
        }

        [Fact]
        public void ToEditorText_WithNull_ReturnsEmpty()
        {
            Assert.Equal(string.Empty, ChecklistText.ToEditorText(null));
        }

        [Fact]
        public void ToMarkdown_KeepsMarkerCharactersOutsideLineStart()
        {
            string editorText = $"a{uncheckedMarker}b";

            Assert.Equal(editorText, ChecklistText.ToMarkdown(editorText));
        }

        [Fact]
        public void GetState_ReadsMarkerAtLineStart()
        {
            string text = $"x{NewLine}{uncheckedMarker}a{NewLine}{checkedMarker}b";

            Assert.Equal(ChecklistState.None, ChecklistText.GetState(text, 0));
            Assert.Equal(ChecklistState.Unchecked, ChecklistText.GetState(text, 3));
            Assert.Equal(ChecklistState.Checked, ChecklistText.GetState(text, 8));
        }

        [Fact]
        public void GetLineStartAndEnd_HandleCrLf()
        {
            string text = $"ab{NewLine}cd";

            Assert.Equal(4, ChecklistText.GetLineStart(text, 5));
            Assert.Equal(0, ChecklistText.GetLineStart(text, 2));
            Assert.Equal(2, ChecklistText.GetLineEnd(text, 1));
            Assert.Equal(6, ChecklistText.GetLineEnd(text, 6));
        }

        [Fact]
        public void GetItemLineStarts_ReturnsOnlyItemLines()
        {
            string text = $"{uncheckedMarker}a{NewLine}texto\n{checkedMarker}b{NewLine}{uncheckedMarker}";

            Assert.Equal([0, 11, 16], ChecklistText.GetItemLineStarts(text));
        }

        [Fact]
        public void GetItemContentEnd_IgnoresTrailingSpaces()
        {
            string text = $"{uncheckedMarker}pão  {NewLine}x";

            Assert.Equal(5, ChecklistText.GetItemContentEnd(text, 0));
        }

        [Fact]
        public void ToggleLines_OnTextLine_AddsUncheckedMarker()
        {
            string text = $"a{NewLine}pão";

            ChecklistEdit edit = Assert.IsType<ChecklistEdit>(ChecklistText.ToggleLines(text, 4, 0));

            Assert.Equal($"a{NewLine}{uncheckedMarker}pão", Apply(text, edit));
        }

        [Fact]
        public void ToggleLines_OnEmptyLine_AddsMarker()
        {
            ChecklistEdit edit = Assert.IsType<ChecklistEdit>(ChecklistText.ToggleLines(string.Empty, 0, 0));

            Assert.Equal(uncheckedMarker, Apply(string.Empty, edit));
        }

        [Fact]
        public void ToggleLines_WithMixedSelection_ConvertsOnlyPlainLinesAndSkipsBlankOnes()
        {
            string text = $"a{NewLine}{NewLine}{checkedMarker}b{NewLine}c";

            ChecklistEdit edit = Assert.IsType<ChecklistEdit>(ChecklistText.ToggleLines(text, 0, text.Length));

            Assert.Equal($"{uncheckedMarker}a{NewLine}{NewLine}{checkedMarker}b{NewLine}{uncheckedMarker}c", Apply(text, edit));
        }

        [Fact]
        public void ToggleLines_WhenAllSelectedLinesAreItems_RemovesMarkersKeepingText()
        {
            string text = $"{uncheckedMarker}a{NewLine}{checkedMarker}b";

            ChecklistEdit edit = Assert.IsType<ChecklistEdit>(ChecklistText.ToggleLines(text, 1, text.Length - 1));

            Assert.Equal($"a{NewLine}b", Apply(text, edit));
        }

        [Fact]
        public void ToggleLines_SelectionEndingAtLineStart_IgnoresThatLine()
        {
            string text = $"a{NewLine}b";

            ChecklistEdit edit = Assert.IsType<ChecklistEdit>(ChecklistText.ToggleLines(text, 0, 3));

            Assert.Equal($"{uncheckedMarker}a{NewLine}b", Apply(text, edit));
        }

        [Fact]
        public void ToggleLines_OnlyBlankLinesSelected_ReturnsNull()
        {
            Assert.Null(ChecklistText.ToggleLines($"{NewLine}  {NewLine}", 0, 4));
        }

        [Fact]
        public void ToggleCheck_SwapsStateWithoutChangingLength()
        {
            string text = $"x{NewLine}{uncheckedMarker}pão";

            ChecklistEdit edit = Assert.IsType<ChecklistEdit>(ChecklistText.ToggleCheck(text, 6));
            string checkedText = Apply(text, edit);
            ChecklistEdit undo = Assert.IsType<ChecklistEdit>(ChecklistText.ToggleCheck(checkedText, 6));

            Assert.Equal($"x{NewLine}{checkedMarker}pão", checkedText);
            Assert.Equal(text, Apply(checkedText, undo));
            Assert.Null(edit.CaretIndex);
        }

        [Fact]
        public void ToggleCheck_OnTextLine_ReturnsNull()
        {
            Assert.Null(ChecklistText.ToggleCheck("texto", 2));
        }

        [Theory]
        [InlineData("[]", false)]
        [InlineData("[ ]", false)]
        [InlineData("- [ ]", false)]
        [InlineData("[x]", true)]
        [InlineData("- [X]", true)]
        public void ConvertTypedPrefix_AtLineStart_CreatesItem(string typed, bool isChecked)
        {
            string text = $"a{NewLine}{typed}";

            ChecklistEdit edit = Assert.IsType<ChecklistEdit>(ChecklistText.ConvertTypedPrefix(text, text.Length));
            string marker = isChecked ? checkedMarker : uncheckedMarker;

            Assert.Equal($"a{NewLine}{marker}", Apply(text, edit));
            Assert.Equal(3 + ChecklistText.MarkerLength, edit.CaretIndex);
        }

        [Theory]
        [InlineData("a[]")]
        [InlineData(" []")]
        [InlineData("[ ]x")]
        public void ConvertTypedPrefix_ElsewhereOrWithOtherText_ReturnsNull(string text)
        {
            Assert.Null(ChecklistText.ConvertTypedPrefix(text, text.Length));
        }

        [Fact]
        public void ConvertTypedPrefix_WithTextAfterCaret_KeepsIt()
        {
            string text = "[]pão";

            ChecklistEdit edit = Assert.IsType<ChecklistEdit>(ChecklistText.ConvertTypedPrefix(text, 2));

            Assert.Equal($"{uncheckedMarker}pão", Apply(text, edit));
        }

        [Fact]
        public void BreakLine_AtEndOfItem_CreatesNewUncheckedItem()
        {
            string text = $"{checkedMarker}pão";

            ChecklistEdit edit = Assert.IsType<ChecklistEdit>(ChecklistText.BreakLine(text, text.Length, NewLine));
            string result = Apply(text, edit);

            Assert.Equal($"{checkedMarker}pão{NewLine}{uncheckedMarker}", result);
            Assert.Equal(result.Length, edit.CaretIndex);
        }

        [Fact]
        public void BreakLine_InMiddleOfItem_MovesRestToNewItem()
        {
            string text = $"{uncheckedMarker}pãoleite";

            ChecklistEdit edit = Assert.IsType<ChecklistEdit>(ChecklistText.BreakLine(text, 5, NewLine));

            Assert.Equal($"{uncheckedMarker}pão{NewLine}{uncheckedMarker}leite", Apply(text, edit));
        }

        [Fact]
        public void BreakLine_OnEmptyItem_RemovesMarker()
        {
            string text = $"{uncheckedMarker}a{NewLine}{uncheckedMarker}";

            ChecklistEdit edit = Assert.IsType<ChecklistEdit>(ChecklistText.BreakLine(text, text.Length, NewLine));

            Assert.Equal($"{uncheckedMarker}a{NewLine}", Apply(text, edit));
            Assert.Equal(5, edit.CaretIndex);
        }

        [Fact]
        public void BreakLine_OnTextLine_ReturnsNull()
        {
            Assert.Null(ChecklistText.BreakLine("texto", 5, NewLine));
        }

        [Fact]
        public void RemoveMarkerBeforeCaret_RightAfterBox_KeepsText()
        {
            string text = $"a{NewLine}{checkedMarker}pão";

            ChecklistEdit edit = Assert.IsType<ChecklistEdit>(ChecklistText.RemoveMarkerBeforeCaret(text, 5));

            Assert.Equal($"a{NewLine}pão", Apply(text, edit));
            Assert.Equal(3, edit.CaretIndex);
        }

        [Fact]
        public void RemoveMarkerBeforeCaret_InsideText_ReturnsNull()
        {
            Assert.Null(ChecklistText.RemoveMarkerBeforeCaret($"{uncheckedMarker}pão", 3));
        }

        [Fact]
        public void JoinNextItem_AtLineEndBeforeItem_RemovesBreakAndMarker()
        {
            string text = $"a{NewLine}{uncheckedMarker}b";

            ChecklistEdit edit = Assert.IsType<ChecklistEdit>(ChecklistText.JoinNextItem(text, 1));

            Assert.Equal("ab", Apply(text, edit));
        }

        [Fact]
        public void JoinNextItem_BeforeTextLine_ReturnsNull()
        {
            Assert.Null(ChecklistText.JoinNextItem($"a{NewLine}b", 1));
        }

        [Fact]
        public void SnapCaret_InsideMarker_MovesAfterIt()
        {
            string text = $"a{NewLine}{uncheckedMarker}b";

            Assert.Equal(5, ChecklistText.SnapCaret(text, 3));
            Assert.Equal(5, ChecklistText.SnapCaret(text, 4));
            Assert.Equal(1, ChecklistText.SnapCaret(text, 1));
        }

        [Fact]
        public void MoveCaretLeft_AtItemTextStart_JumpsToPreviousLineEnd()
        {
            string text = $"ab{NewLine}{uncheckedMarker}c";

            Assert.Equal(2, ChecklistText.MoveCaretLeft(text, 6));
            Assert.Null(ChecklistText.MoveCaretLeft(text, 7));
        }

        [Fact]
        public void MoveCaretLeft_OnFirstLineItem_StaysPut()
        {
            Assert.Equal(2, ChecklistText.MoveCaretLeft($"{uncheckedMarker}a", 2));
        }

        [Fact]
        public void MapIndex_ShiftsByEditsBeforeIndex()
        {
            TextEdit[] edits =
            [
                new TextEdit(0, 0, uncheckedMarker),
                new TextEdit(5, 2, string.Empty)
            ];

            Assert.Equal(0 + 2, ChecklistText.MapIndex(0, edits));
            Assert.Equal(3 + 2, ChecklistText.MapIndex(3, edits));
            Assert.Equal(5 + 2, ChecklistText.MapIndex(6, edits));
            Assert.Equal(10, ChecklistText.MapIndex(10, edits));
        }

        private static string Apply(string text, ChecklistEdit edit)
        {
            foreach (TextEdit textEdit in edit.Edits.Reverse())
            {
                text = text.Remove(textEdit.Start, textEdit.Length).Insert(textEdit.Start, textEdit.Replacement);
            }

            return text;
        }
    }
}
