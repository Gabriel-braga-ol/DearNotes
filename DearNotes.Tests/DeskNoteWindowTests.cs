using DearNotes.Services;

namespace DearNotes.Tests
{
    public sealed class DeskNoteWindowTests
    {
        [Fact]
        public void MaxVisibleNotes_ShowsEightNotes()
        {
            Assert.Equal(8, DeskNoteWindow.MaxVisibleNotes);
        }

        [Theory]
        [InlineData(-3, 20, 0)]
        [InlineData(5, 20, 5)]
        [InlineData(15, 20, 12)]
        [InlineData(4, 8, 0)]
        [InlineData(4, 0, 0)]
        public void ClampFirstIndex_KeepsWindowFull(int firstIndex, int pinnedCount, int expected)
        {
            Assert.Equal(expected, DeskNoteWindow.ClampFirstIndex(firstIndex, pinnedCount));
        }

        [Theory]
        [InlineData(0, 20, 12)]
        [InlineData(10, 20, 2)]
        [InlineData(12, 20, 0)]
        [InlineData(0, 5, 0)]
        public void CountNotesAfter_CountsNotesBelowLastVisibleCard(
            int firstIndex,
            int pinnedCount,
            int expected)
        {
            Assert.Equal(expected, DeskNoteWindow.CountNotesAfter(firstIndex, pinnedCount));
        }

        [Theory]
        [InlineData(0, 0)]
        [InlineData(8, 0)]
        [InlineData(9, 1)]
        [InlineData(30, 22)]
        public void CountHiddenNotes_CountsNotesBeyondTheFan(int pinnedCount, int expected)
        {
            Assert.Equal(expected, DeskNoteWindow.CountHiddenNotes(pinnedCount));
        }

        [Theory]
        [InlineData(0, 20, 8)]
        [InlineData(8, 20, 12)]
        [InlineData(12, 20, 0)]
        [InlineData(0, 8, 0)]
        public void ComputeNextPageFirstIndex_AdvancesByPageAndWraps(
            int firstIndex,
            int pinnedCount,
            int expected)
        {
            Assert.Equal(
                expected,
                DeskNoteWindow.ComputeNextPageFirstIndex(firstIndex, pinnedCount));
        }

        [Theory]
        [InlineData(0, 0, 20, true)]
        [InlineData(7, 0, 20, true)]
        [InlineData(8, 0, 20, false)]
        [InlineData(3, 4, 20, false)]
        [InlineData(19, 15, 20, true)]
        [InlineData(5, 0, 5, false)]
        public void IsVisible_ChecksIndexInsideWindow(
            int pinnedIndex,
            int firstIndex,
            int pinnedCount,
            bool expected)
        {
            Assert.Equal(
                expected,
                DeskNoteWindow.IsVisible(pinnedIndex, firstIndex, pinnedCount));
        }
    }
}
