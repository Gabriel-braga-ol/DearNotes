using DearNotes.Models;

namespace DearNotes.Tests
{
    public sealed class ColorShadingTests
    {
        [Fact]
        public void TryDarken_WithSwatchOutlineReduction_MatchesDesignReference()
        {
            Assert.True(ColorShading.TryDarken(
                "#BFE8C8",
                NotePalette.SwatchOutlineLightnessReduction,
                NotePalette.SwatchOutlineSaturationReduction,
                out string darker));

            Assert.Equal("#7FB58B", darker);
        }

        [Fact]
        public void TryDarken_WithZeroReduction_ReturnsSameColor()
        {
            Assert.True(ColorShading.TryDarken("#a7e3cc", 0, 0, out string darker));

            Assert.Equal("#A7E3CC", darker);
        }

        [Fact]
        public void TryDarken_WithGray_StaysGray()
        {
            Assert.True(ColorShading.TryDarken("#808080", 0.5, 0, out string darker));

            Assert.Equal("#404040", darker);
        }

        [Fact]
        public void TryDarken_WithFullReduction_ReturnsBlack()
        {
            Assert.True(ColorShading.TryDarken("#FD9C7D", 1, 0, out string darker));

            Assert.Equal("#000000", darker);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("BFE8C8")]
        [InlineData("#BFE8C")]
        [InlineData("#GGGGGG")]
        [InlineData("#BFE8C8FF")]
        public void TryDarken_WithInvalidColor_ReturnsFalse(string? color)
        {
            Assert.False(ColorShading.TryDarken(color, 0.27, 0.43, out string darker));

            Assert.Empty(darker);
        }

        [Fact]
        public void TryDarken_EveryPaletteColor_IsDarker()
        {
            foreach (string color in NotePalette.Colors)
            {
                Assert.True(ColorShading.TryDarken(
                    color,
                    NotePalette.SwatchOutlineLightnessReduction,
                    NotePalette.SwatchOutlineSaturationReduction,
                    out string darker));

                Assert.True(Luminance(darker) < Luminance(color));
            }
        }

        private static int Luminance(string color)
        {
            int value = Convert.ToInt32(color[1..], 16);
            return ((value >> 16) & 0xFF) + ((value >> 8) & 0xFF) + (value & 0xFF);
        }
    }
}
