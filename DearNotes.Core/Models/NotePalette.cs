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
