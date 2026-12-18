using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace DearNotes.Tests
{
    /// <summary>
    /// Garante que as fontes do tema saem dos arquivos embutidos. O WPF não
    /// acusa erro quando uma fonte não carrega: ele cai em silêncio na
    /// próxima família da lista, por isso a família resolvida é conferida.
    /// </summary>
    public sealed class ThemeFontsTests
    {
        private static readonly Uri themeUri;

        private static readonly CultureInfo englishCulture = CultureInfo.GetCultureInfo("en-us");

        static ThemeFontsTests()
        {
            // O construtor estático de Application registra o pacote
            // pack://application, que o tema usa para localizar as fontes.
            System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(
                typeof(Application).TypeHandle);

            themeUri = new Uri("pack://application:,,,/DearNotes;component/Themes/Theme.xaml");
        }

        [Theory]
        [InlineData(400)]
        [InlineData(500)]
        [InlineData(600)]
        [InlineData(700)]
        public void UiFontFamily_ResolvesToEmbeddedInterWithRealWeight(int weight)
        {
            GlyphTypeface glyphs = ResolveGlyphs(
                "UiFontFamily",
                FontWeight.FromOpenTypeWeight(weight));

            Assert.Equal("Inter", FamilyName(glyphs));
            Assert.Equal(weight, glyphs.Weight.ToOpenTypeWeight());
            Assert.Equal(StyleSimulations.None, glyphs.StyleSimulations);
        }

        [Fact]
        public void HandFontFamily_ResolvesToEmbeddedExcalifont()
        {
            GlyphTypeface glyphs = ResolveGlyphs("HandFontFamily", FontWeights.Normal);

            Assert.Equal("Excalifont", FamilyName(glyphs));
            Assert.Equal(StyleSimulations.None, glyphs.StyleSimulations);
        }

        [Theory]
        [InlineData("Patrick Hand")]
        [InlineData("Gochi Hand")]
        [InlineData("Kalam")]
        public void AlternativeHandFonts_AreEmbedded(string familyName)
        {
            var family = new FontFamily(themeUri, $"../Fonts/#{familyName}");

            GlyphTypeface glyphs = Resolve(family, FontWeights.Normal);

            Assert.Equal(familyName, FamilyName(glyphs));
        }

        private static GlyphTypeface ResolveGlyphs(string resourceKey, FontWeight weight)
        {
            var theme = new ResourceDictionary { Source = themeUri };
            var family = Assert.IsType<FontFamily>(theme[resourceKey]);

            return Resolve(family, weight);
        }

        private static GlyphTypeface Resolve(FontFamily family, FontWeight weight)
        {
            var typeface = new Typeface(family, FontStyles.Normal, weight, FontStretches.Normal);

            Assert.True(typeface.TryGetGlyphTypeface(out GlyphTypeface? glyphs));
            Assert.NotNull(glyphs);

            return glyphs;
        }

        private static string FamilyName(GlyphTypeface glyphs)
        {
            return glyphs.FamilyNames[englishCulture];
        }
    }
}
