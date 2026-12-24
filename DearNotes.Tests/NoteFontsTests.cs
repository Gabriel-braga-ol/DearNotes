using System.Linq;
using DearNotes.Models;

namespace DearNotes.Tests
{
    public sealed class NoteFontsTests
    {
        [Fact]
        public void Defaults_AreInterAndExcalifont()
        {
            Assert.Equal("Inter", NoteFonts.DefaultTitleFont.DisplayName);
            Assert.Equal("Excalifont", NoteFonts.DefaultBodyFont.DisplayName);
            Assert.Same(NoteFonts.TitleFonts[0], NoteFonts.DefaultTitleFont);
            Assert.Same(NoteFonts.BodyFonts[0], NoteFonts.DefaultBodyFont);
        }

        [Theory]
        [InlineData("Inter", NoteFonts.SemiBoldWeight)]
        [InlineData("Nunito", NoteFonts.SemiBoldWeight)]
        [InlineData("DM Sans", NoteFonts.SemiBoldWeight)]
        [InlineData("Lora", NoteFonts.SemiBoldWeight)]
        [InlineData("Excalifont", NoteFonts.RegularWeight)]
        public void TitleFonts_UseRegularWeightOnlyForHandwriting(string name, int weight)
        {
            Assert.Equal(weight, NoteFonts.GetTitleFont(name).Weight);
        }

        [Fact]
        public void BodyFonts_AreHandwrittenWithRegularWeight()
        {
            Assert.Equal(
                ["Excalifont", "Patrick Hand", "Kalam", "Gochi Hand", "Shantell Sans"],
                NoteFonts.BodyFonts.Select(font => font.DisplayName));
            Assert.All(NoteFonts.BodyFonts, font => Assert.Equal(NoteFonts.RegularWeight, font.Weight));
        }

        [Theory]
        [InlineData("Kalam", 0.95)]
        [InlineData("Gochi Hand", 0.95)]
        [InlineData("Excalifont", 1.0)]
        [InlineData("Patrick Hand", 1.0)]
        [InlineData("Shantell Sans", 1.0)]
        public void BodyFonts_HaveScaleForWiderHandwriting(string name, double scale)
        {
            Assert.Equal(scale, NoteFonts.GetBodyFont(name).SizeScale);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("Comic Sans")]
        [InlineData("inter")]
        public void GetFonts_WhenNameIsUnknown_ReturnDefaults(string? name)
        {
            Assert.Same(NoteFonts.DefaultTitleFont, NoteFonts.GetTitleFont(name));
            Assert.Same(NoteFonts.DefaultBodyFont, NoteFonts.GetBodyFont(name));
            Assert.False(NoteFonts.IsTitleFont(name));
            Assert.False(NoteFonts.IsBodyFont(name));
        }

        [Fact]
        public void IsFont_DistinguishesTitleAndBodyLists()
        {
            Assert.True(NoteFonts.IsTitleFont("Lora"));
            Assert.False(NoteFonts.IsBodyFont("Lora"));
            Assert.True(NoteFonts.IsBodyFont("Kalam"));
            Assert.False(NoteFonts.IsTitleFont("Kalam"));
        }

        [Fact]
        public void ScaleSize_RoundsToTwoDecimals()
        {
            NoteFontOption kalam = NoteFonts.GetBodyFont("Kalam");

            Assert.Equal(20.9, kalam.ScaleSize(22));
            Assert.Equal(14.25, kalam.ScaleSize(15));
            Assert.Equal(22, NoteFonts.DefaultBodyFont.ScaleSize(22));
        }
    }
}
