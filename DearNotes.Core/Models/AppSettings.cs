using System.ComponentModel;

namespace DearNotes.Models
{
    /// <summary>
    /// Preferências do aplicativo gravadas em settings.json. A mesma instância
    /// é compartilhada pela janela de Configurações, pelo Desk e pelo tema,
    /// que reagem às mudanças por PropertyChanged.
    /// </summary>
    public sealed class AppSettings : INotifyPropertyChanged
    {
        private bool deskAlwaysOnTop;
        private string titleFont = NoteFonts.DefaultTitleFontName;
        private string bodyFont = NoteFonts.DefaultBodyFontName;

        public event PropertyChangedEventHandler? PropertyChanged;

        public bool DeskAlwaysOnTop
        {
            get => deskAlwaysOnTop;
            set
            {
                if (deskAlwaysOnTop == value) return;

                deskAlwaysOnTop = value;
                Notify(nameof(DeskAlwaysOnTop));
            }
        }

        public string TitleFont
        {
            get => titleFont;
            set
            {
                if (titleFont == value) return;

                titleFont = value;
                Notify(nameof(TitleFont));
            }
        }

        public string BodyFont
        {
            get => bodyFont;
            set
            {
                if (bodyFont == value) return;

                bodyFont = value;
                Notify(nameof(BodyFont));
            }
        }

        private void Notify(string propertyName)
        {
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(propertyName));
        }
    }
}
