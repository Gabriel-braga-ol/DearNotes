using System.Collections.Generic;
using DearNotes.Models;
using DearNotes.Services;

namespace DearNotes.Tests
{
    /// <summary>
    /// Store falso que guarda uma cópia de cada gravação, para conferir o que
    /// foi persistido em cada momento.
    /// </summary>
    public sealed class RecordingSettingsStore : ISettingsStore
    {
        public List<AppSettings> SavedSettings { get; } = new();

        public AppSettings Load()
        {
            return new AppSettings();
        }

        public void Save(AppSettings settings)
        {
            SavedSettings.Add(new AppSettings
            {
                DeskAlwaysOnTop = settings.DeskAlwaysOnTop,
                TitleFont = settings.TitleFont,
                BodyFont = settings.BodyFont
            });
        }
    }
}
