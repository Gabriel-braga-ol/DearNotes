using System.Windows;
using System.Windows.Media;
using DearNotes.Models;
using DearNotes.Services;

namespace DearNotes.Tests
{
    public sealed class NoteFontThemeServiceTests
    {
        [Fact]
        public void ApplyAll_WithDefaults_KeepsThemeSizes()
        {
            ResourceDictionary resources = CreateThemeSizes();
            using var service = new NoteFontThemeService(resources, new AppSettings());

            service.ApplyAll();

            Assert.Equal(22.0, resources["NoteBodyFontSize"]);
            Assert.Equal(34.1, resources["NoteBodyLineHeight"]);
            Assert.Equal(19.0, resources["DeskNoteBodyFontSize"]);
            Assert.Equal(29.45, resources["DeskNoteBodyLineHeight"]);
            Assert.Equal(15.0, resources["NotePreviewFontSize"]);
            Assert.Equal(FontWeights.SemiBold, resources[NoteFontThemeService.TitleFontWeightKey]);
            AssertFamily("Inter", resources[NoteFontThemeService.TitleFontFamilyKey]);
            AssertFamily("Excalifont", resources[NoteFontThemeService.HandFontFamilyKey]);
        }

        [Fact]
        public void BodyFontChange_ReplacesFamilyAndScalesSizes()
        {
            ResourceDictionary resources = CreateThemeSizes();
            var settings = new AppSettings();
            using var service = new NoteFontThemeService(resources, settings);
            service.ApplyAll();

            settings.BodyFont = "Kalam";

            AssertFamily("Kalam", resources[NoteFontThemeService.HandFontFamilyKey]);
            Assert.Equal(20.9, resources["NoteBodyFontSize"]);
            Assert.Equal(14.25, resources["NotePreviewFontSize"]);

            // A escala sempre parte do tamanho do tema, não do último valor aplicado.
            settings.BodyFont = "Excalifont";

            Assert.Equal(22.0, resources["NoteBodyFontSize"]);
        }

        [Fact]
        public void TitleFontChange_ReplacesFamilyAndWeight()
        {
            ResourceDictionary resources = CreateThemeSizes();
            var settings = new AppSettings();
            using var service = new NoteFontThemeService(resources, settings);
            service.ApplyAll();

            settings.TitleFont = "Excalifont";

            AssertFamily("Excalifont", resources[NoteFontThemeService.TitleFontFamilyKey]);
            Assert.Equal(FontWeights.Normal, resources[NoteFontThemeService.TitleFontWeightKey]);
        }

        [Fact]
        public void Dispose_StopsFollowingSettings()
        {
            ResourceDictionary resources = CreateThemeSizes();
            var settings = new AppSettings();
            var service = new NoteFontThemeService(resources, settings);
            service.ApplyAll();

            service.Dispose();
            settings.BodyFont = "Kalam";

            AssertFamily("Excalifont", resources[NoteFontThemeService.HandFontFamilyKey]);
        }

        private static ResourceDictionary CreateThemeSizes()
        {
            return new ResourceDictionary
            {
                ["NoteBodyFontSize"] = 22.0,
                ["NoteBodyLineHeight"] = 34.1,
                ["DeskNoteBodyFontSize"] = 19.0,
                ["DeskNoteBodyLineHeight"] = 29.45,
                ["NotePreviewFontSize"] = 15.0
            };
        }

        private static void AssertFamily(string familyName, object resource)
        {
            var family = Assert.IsType<FontFamily>(resource);

            Assert.Equal($"../Fonts/#{familyName}", family.Source);
        }
    }
}
