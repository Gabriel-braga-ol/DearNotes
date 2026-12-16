using System;

namespace DearNotes.Services
{
    /// <summary>
    /// Janela de notas fixadas que o leque do Desk mostra de cada vez. O Desk
    /// não limita quantas notas podem ser fixadas; só quantas cabem no leque.
    /// </summary>
    public static class DeskNoteWindow
    {
        public const int MaxVisibleNotes = 8;

        /// <summary>
        /// Mantém a primeira nota visível dentro do intervalo em que a janela
        /// fica cheia, sem espaço vazio depois da última nota.
        /// </summary>
        public static int ClampFirstIndex(int firstIndex, int pinnedCount)
        {
            int lastFirstIndex = Math.Max(0, pinnedCount - MaxVisibleNotes);

            return Math.Clamp(firstIndex, 0, lastFirstIndex);
        }

        public static int CountNotesAfter(int firstIndex, int pinnedCount)
        {
            int clampedFirstIndex = ClampFirstIndex(firstIndex, pinnedCount);

            return Math.Max(0, pinnedCount - clampedFirstIndex - MaxVisibleNotes);
        }

        public static int CountHiddenNotes(int pinnedCount)
        {
            return Math.Max(0, pinnedCount - MaxVisibleNotes);
        }

        /// <summary>
        /// Avança uma janela inteira e, depois da última, volta ao início, para
        /// que o bloco de notas restantes alcance todas apenas com cliques.
        /// </summary>
        public static int ComputeNextPageFirstIndex(int firstIndex, int pinnedCount)
        {
            if (CountNotesAfter(firstIndex, pinnedCount) == 0) return 0;

            return ClampFirstIndex(firstIndex + MaxVisibleNotes, pinnedCount);
        }

        public static bool IsVisible(int pinnedIndex, int firstIndex, int pinnedCount)
        {
            int clampedFirstIndex = ClampFirstIndex(firstIndex, pinnedCount);

            return pinnedIndex >= clampedFirstIndex &&
                   pinnedIndex < clampedFirstIndex + MaxVisibleNotes &&
                   pinnedIndex < pinnedCount;
        }
    }
}
