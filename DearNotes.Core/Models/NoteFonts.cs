using System;
using System.Collections.Generic;
using System.Linq;

namespace DearNotes.Models
{
    /// <summary>
    /// Lista única das fontes que o usuário pode escolher. Os seletores das
    /// Configurações, a validação de settings.json e a aplicação do tema usam
    /// estas mesmas opções.
    /// </summary>
    public static class NoteFonts
    {
        public const int RegularWeight = 400;

        public const int SemiBoldWeight = 600;

        public const string DefaultTitleFontName = "Inter";

        public const string DefaultBodyFontName = "Excalifont";

        private const double StandardScale = 1.0;

        // Kalam e Gochi Hand desenham letras mais largas que a Excalifont no mesmo tamanho.
        private const double WideHandwritingScale = 0.95;

        // As fontes manuscritas só têm o peso regular; um negrito seria sintetizado.
        public static IReadOnlyList<NoteFontOption> TitleFonts { get; } =
        [
            new("Inter", "Inter", SemiBoldWeight, StandardScale),
            new("Nunito", "Nunito", SemiBoldWeight, StandardScale),
            new("DM Sans", "DM Sans", SemiBoldWeight, StandardScale),
            new("Lora", "Lora", SemiBoldWeight, StandardScale),
            new("Excalifont", "Excalifont", RegularWeight, StandardScale)
        ];

        public static IReadOnlyList<NoteFontOption> BodyFonts { get; } =
        [
            new("Excalifont", "Excalifont", RegularWeight, StandardScale),
            new("Patrick Hand", "Patrick Hand", RegularWeight, StandardScale),
            new("Kalam", "Kalam", RegularWeight, WideHandwritingScale),
            new("Gochi Hand", "Gochi Hand", RegularWeight, WideHandwritingScale),
            new("Shantell Sans", "Shantell Sans", RegularWeight, StandardScale)
        ];

        public static NoteFontOption DefaultTitleFont { get; } =
            FindIn(TitleFonts, DefaultTitleFontName)
            ?? throw new InvalidOperationException("A fonte padrão dos títulos não está na lista.");

        public static NoteFontOption DefaultBodyFont { get; } =
            FindIn(BodyFonts, DefaultBodyFontName)
            ?? throw new InvalidOperationException("A fonte padrão do texto não está na lista.");

        public static bool IsTitleFont(string? displayName)
        {
            return FindIn(TitleFonts, displayName) is not null;
        }

        public static bool IsBodyFont(string? displayName)
        {
            return FindIn(BodyFonts, displayName) is not null;
        }

        public static NoteFontOption GetTitleFont(string? displayName)
        {
            return FindIn(TitleFonts, displayName) ?? DefaultTitleFont;
        }

        public static NoteFontOption GetBodyFont(string? displayName)
        {
            return FindIn(BodyFonts, displayName) ?? DefaultBodyFont;
        }

        private static NoteFontOption? FindIn(
            IReadOnlyList<NoteFontOption> fonts,
            string? displayName)
        {
            return fonts.FirstOrDefault(font =>
                string.Equals(font.DisplayName, displayName, StringComparison.Ordinal));
        }
    }
}
