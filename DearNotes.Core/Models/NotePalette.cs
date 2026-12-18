using System;
using System.Collections.Generic;
using System.Linq;

namespace DearNotes.Models
{
    /// <summary>
    /// Cores disponíveis para as notas, compartilhadas pela atribuição
    /// automática e pelo seletor de cor do editor.
    /// </summary>
    public static class NotePalette
    {
        public static IReadOnlyList<string> Colors { get; } =
        [
            "#A7E3CC",
            "#FDD768",
            "#FD9C7D",
            "#A7D4FD",
            "#D5C5FD",
            "#D2488A"
        ];

        // Frações removidas da luminosidade e da saturação da amostra para
        // obter o contorno de destaque do seletor; juntas reproduzem o par de
        // referência do design (#BFE8C8 → #7FB58C) sem deixar o tom mais vivo.
        public const double SwatchOutlineLightnessReduction = 0.27;

        public const double SwatchOutlineSaturationReduction = 0.43;

        public static string DefaultColor => Colors[0];

        public static bool Contains(string color)
        {
            return Colors.Contains(color, StringComparer.OrdinalIgnoreCase);
        }

        public static string ColorAt(int index)
        {
            return Colors[index % Colors.Count];
        }
    }
}
