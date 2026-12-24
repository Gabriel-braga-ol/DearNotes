using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using DearNotes.Models;
using DearNotes.Services;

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

        [Fact]
        public void TitleFontFamily_ResolvesToEmbeddedInterSemiBold()
        {
            GlyphTypeface glyphs = ResolveGlyphs("TitleFontFamily", FontWeights.SemiBold);

            Assert.Equal("Inter", FamilyName(glyphs));
            Assert.Equal(600, glyphs.Weight.ToOpenTypeWeight());
            Assert.Equal(StyleSimulations.None, glyphs.StyleSimulations);
        }

        public static TheoryData<string, int> SelectableFonts()
        {
            var fonts = new TheoryData<string, int>();

            foreach (NoteFontOption font in NoteFonts.TitleFonts.Concat(NoteFonts.BodyFonts))
            {
                fonts.Add(font.FamilyName, font.Weight);
            }

            return fonts;
        }

        // Cada opção das Configurações precisa sair do arquivo embutido, no
        // peso real, sem negrito sintetizado.
        [Theory]
        [MemberData(nameof(SelectableFonts))]
        public void SelectableFonts_ResolveToEmbeddedFileWithRealWeight(string familyName, int weight)
        {
            NoteFontOption font = new(familyName, familyName, weight, 1);

            GlyphTypeface glyphs = Resolve(
                NoteFontResources.CreateFamily(font),
                NoteFontResources.CreateWeight(font));

            Assert.Equal(familyName, FamilyName(glyphs));
            Assert.Equal(weight, glyphs.Weight.ToOpenTypeWeight());
            Assert.Equal(StyleSimulations.None, glyphs.StyleSimulations);
        }

        public static TheoryData<string> EmbeddedFamilies()
        {
            return new TheoryData<string>(
                NoteFonts.TitleFonts
                    .Concat(NoteFonts.BodyFonts)
                    .Select(font => font.FamilyName)
                    .Distinct());
        }

        [Theory]
        [MemberData(nameof(EmbeddedFamilies))]
        public void EmbeddedFonts_ShipWithOflLicense(string familyName)
        {
            string licenseFile = familyName.Replace(" ", string.Empty, StringComparison.Ordinal) + "-OFL.txt";
            var licenseUri = new Uri($"pack://application:,,,/DearNotes;component/Fonts/{licenseFile}");

            var resource = Application.GetResourceStream(licenseUri);

            Assert.NotNull(resource);

            using var reader = new StreamReader(resource.Stream);
            Assert.Contains("SIL Open Font License", reader.ReadToEnd(), StringComparison.Ordinal);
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
