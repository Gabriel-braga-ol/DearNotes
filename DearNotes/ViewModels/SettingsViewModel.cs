using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using DearNotes.Models;
using DearNotes.Services;

namespace DearNotes.ViewModels
{
    /// <summary>
    /// Estado da janela de Configurações. Cada mudança vale na hora: altera
    /// a instância compartilhada de AppSettings, que o Desk e o tema
    /// acompanham, e grava settings.json, sem botão de salvar.
    /// </summary>
    public sealed class SettingsViewModel : INotifyPropertyChanged
    {
        private readonly AppSettings settings;

        private readonly ISettingsStore store;

        public SettingsViewModel(
            AppSettings settings,
            ISettingsStore store,
            BackupViewModel backup)
        {
            this.settings = settings;
            this.store = store;
            Backup = backup;
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        public BackupViewModel Backup { get; }

        public IReadOnlyList<NoteFontOption> TitleFonts { get; } = NoteFonts.TitleFonts;

        public IReadOnlyList<NoteFontOption> BodyFonts { get; } = NoteFonts.BodyFonts;

        public bool DeskAlwaysOnTop
        {
            get => settings.DeskAlwaysOnTop;
            set
            {
                if (settings.DeskAlwaysOnTop == value) return;

                settings.DeskAlwaysOnTop = value;
                store.Save(settings);
                Notify(nameof(DeskAlwaysOnTop));
            }
        }

        // O seletor pode devolver null ao trocar de itens; só opções da lista são aceitas.
        public NoteFontOption? SelectedTitleFont
        {
            get => NoteFonts.GetTitleFont(settings.TitleFont);
            set
            {
                if (value is null ||
                    !TitleFonts.Contains(value) ||
                    settings.TitleFont == value.DisplayName)
                {
                    return;
                }

                settings.TitleFont = value.DisplayName;
                store.Save(settings);
                Notify(nameof(SelectedTitleFont));
            }
        }

        public NoteFontOption? SelectedBodyFont
        {
            get => NoteFonts.GetBodyFont(settings.BodyFont);
            set
            {
                if (value is null ||
                    !BodyFonts.Contains(value) ||
                    settings.BodyFont == value.DisplayName)
                {
                    return;
                }

                settings.BodyFont = value.DisplayName;
                store.Save(settings);
                Notify(nameof(SelectedBodyFont));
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
