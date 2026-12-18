namespace DearNotes.Models
{
    /// <summary>
    /// Cores da caixa de seleção dos itens de checklist, derivadas da cor
    /// da nota para que a caixa combine com qualquer cor da paleta.
    /// </summary>
    public static class ChecklistPalette
    {
        // As frações reproduzem o par de referência do design para a borda
        // (#F5DFA0 → #C9B47A, cerca de 25% mais escura) sem deixar o tom
        // mais vivo que a nota.
        private const double BorderLightnessReduction = 0.20;
        private const double BorderSaturationReduction = 0.47;

        private const double HoverBorderLightnessReduction = 0.30;
        private const double HoverBorderSaturationReduction = 0.47;

        private const double CheckedFillLightnessReduction = 0.08;
        private const double CheckedFillSaturationReduction = 0.10;

        public static string? BorderColor(string? noteColor)
        {
            return Darken(noteColor, BorderLightnessReduction, BorderSaturationReduction);
        }

        public static string? HoverBorderColor(string? noteColor)
        {
            return Darken(noteColor, HoverBorderLightnessReduction, HoverBorderSaturationReduction);
        }

        public static string? CheckedFillColor(string? noteColor)
        {
            return Darken(noteColor, CheckedFillLightnessReduction, CheckedFillSaturationReduction);
        }

        private static string? Darken(string? noteColor, double lightnessReduction, double saturationReduction)
        {
            return ColorShading.TryDarken(noteColor, lightnessReduction, saturationReduction, out string darker)
                ? darker
                : null;
        }
    }
}
