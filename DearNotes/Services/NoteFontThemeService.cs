using System;
using System.ComponentModel;
using System.Windows;
using DearNotes.Models;

namespace DearNotes.Services
{
    /// <summary>
    /// Aplica as fontes das Configurações aos recursos do aplicativo. As Views
    /// usam esses recursos com DynamicResource, então a troca aparece em todas
    /// as janelas abertas sem reiniciar. Os tamanhos de Theme.xaml são lidos
    /// uma única vez como base, já que depois passam a ser sobrescritos.
    /// </summary>
    public sealed class NoteFontThemeService : IDisposable
    {
        public const string TitleFontFamilyKey = "TitleFontFamily";
        public const string TitleFontWeightKey = "TitleFontWeight";
        public const string HandFontFamilyKey = "HandFontFamily";

        // Tamanhos e alturas de linha do texto das notas que a escala da fonte multiplica.
        private static readonly string[] scaledBodySizeKeys =
        [
            "NoteBodyFontSize",
            "NoteBodyLineHeight",
            "DeskNoteBodyFontSize",
            "DeskNoteBodyLineHeight",
            "NotePreviewFontSize"
        ];

        private readonly ResourceDictionary resources;

        private readonly AppSettings settings;

        private readonly double[] baseBodySizes;

        public NoteFontThemeService(ResourceDictionary resources, AppSettings settings)
        {
            ArgumentNullException.ThrowIfNull(resources);
            ArgumentNullException.ThrowIfNull(settings);

            this.resources = resources;
            this.settings = settings;

            baseBodySizes = Array.ConvertAll(scaledBodySizeKeys, ReadBaseSize);

            settings.PropertyChanged += OnSettingsChanged;
        }

        public void ApplyAll()
        {
            ApplyTitleFont();
            ApplyBodyFont();
        }

        public void Dispose()
        {
            settings.PropertyChanged -= OnSettingsChanged;
        }

        private void OnSettingsChanged(object? sender, PropertyChangedEventArgs e)
        {
            switch (e.PropertyName)
            {
                case nameof(AppSettings.TitleFont):
                    ApplyTitleFont();
                    break;

                case nameof(AppSettings.BodyFont):
                    ApplyBodyFont();
                    break;
            }
        }

        private void ApplyTitleFont()
        {
            NoteFontOption font = NoteFonts.GetTitleFont(settings.TitleFont);

            resources[TitleFontFamilyKey] = NoteFontResources.CreateFamily(font);
            resources[TitleFontWeightKey] = NoteFontResources.CreateWeight(font);
        }

        private void ApplyBodyFont()
        {
            NoteFontOption font = NoteFonts.GetBodyFont(settings.BodyFont);

            resources[HandFontFamilyKey] = NoteFontResources.CreateFamily(font);

            for (int index = 0; index < scaledBodySizeKeys.Length; index++)
            {
                resources[scaledBodySizeKeys[index]] = font.ScaleSize(baseBodySizes[index]);
            }
        }

        private double ReadBaseSize(string key)
        {
            return resources[key] is double size
                ? size
                : throw new InvalidOperationException($"O tema não define o tamanho {key}.");
        }
    }
}
