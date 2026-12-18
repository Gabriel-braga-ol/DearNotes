using DearNotes.Models;

namespace DearNotes.Tests
{
    public sealed class ChecklistPaletteTests
    {
        [Fact]
        public void BorderColor_MatchesDesignReference()
        {
            Assert.Equal("#CAB57A", ChecklistPalette.BorderColor("#F5DFA0"));
        }

        [Fact]
        public void Colors_GetDarkerFromFillToHoverBorder()
        {
            foreach (string color in NotePalette.Colors)
            {
                int note = Sum(color);
                int fill = Sum(ChecklistPalette.CheckedFillColor(color));
                int border = Sum(ChecklistPalette.BorderColor(color));
                int hover = Sum(ChecklistPalette.HoverBorderColor(color));

                Assert.True(note > fill && fill > border && border > hover, color);
            }
        }

        [Fact]
        public void Colors_WithInvalidNoteColor_AreNull()
        {
            Assert.Null(ChecklistPalette.BorderColor("verde"));
            Assert.Null(ChecklistPalette.HoverBorderColor(null));
            Assert.Null(ChecklistPalette.CheckedFillColor("#12345"));
        }

        private static int Sum(string? color)
        {
            Assert.NotNull(color);

            int value = Convert.ToInt32(color[1..], 16);
            return ((value >> 16) & 0xFF) + ((value >> 8) & 0xFF) + (value & 0xFF);
        }
    }
}
