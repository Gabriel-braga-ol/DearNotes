using System;
using System.Windows;
using System.Windows.Media;
using DearNotes.Models;

namespace DearNotes.Services
{
    /// <summary>
    /// Converte uma opção de NoteFonts nos objetos de fonte do WPF. O caminho
    /// parte de Themes/Theme.xaml, como no tema, porque o URI pack contém
    /// vírgulas e quebraria a lista de famílias se fosse escrito no nome.
    /// </summary>
    public static class NoteFontResources
    {
        public static Uri ThemeUri { get; } =
            new("pack://application:,,,/DearNotes;component/Themes/Theme.xaml");

        public static FontFamily CreateFamily(NoteFontOption font)
        {
            ArgumentNullException.ThrowIfNull(font);

            return new FontFamily(ThemeUri, $"../Fonts/#{font.FamilyName}");
        }

        public static FontWeight CreateWeight(NoteFontOption font)
        {
            ArgumentNullException.ThrowIfNull(font);

            return FontWeight.FromOpenTypeWeight(font.Weight);
        }
    }
}
