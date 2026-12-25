using System.Linq;
using System.Windows;

namespace DearNotes.Services
{
    /// <summary>
    /// Escolhe a janela dona de um diálogo.
    /// </summary>
    internal static class DialogOwner
    {
        // Com uma janela modal aberta (Configurações), ela precisa ser a dona:
        // senão continuaria ativa e poderia cobrir o diálogo.
        public static Window? Resolve()
        {
            Window? owner = Application.Current?.MainWindow;

            if (owner is not { IsVisible: true }) return null;

            while (FindVisibleOwnedWindow(owner) is Window ownedWindow)
            {
                owner = ownedWindow;
            }

            return owner;
        }

        private static Window? FindVisibleOwnedWindow(Window owner)
        {
            return owner.OwnedWindows
                .Cast<Window>()
                .LastOrDefault(window => window.IsVisible);
        }
    }
}
