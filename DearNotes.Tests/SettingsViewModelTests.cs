using System.Collections.Generic;
using DearNotes.Models;
using DearNotes.ViewModels;

namespace DearNotes.Tests
{
    public sealed class SettingsViewModelTests
    {
        [Fact]
        public void DeskAlwaysOnTop_WhenChanged_UpdatesAndSavesSettings()
        {
            var settings = new AppSettings();
            var store = new RecordingSettingsStore();
            var viewModel = CreateViewModel(settings, store);
            var changes = RecordChanges(viewModel);

            viewModel.DeskAlwaysOnTop = true;

            Assert.True(settings.DeskAlwaysOnTop);
            Assert.True(Assert.Single(store.SavedSettings).DeskAlwaysOnTop);
            Assert.Equal([nameof(SettingsViewModel.DeskAlwaysOnTop)], changes);
        }

        [Fact]
        public void DeskAlwaysOnTop_WhenUnchanged_DoesNotSave()
        {
            var store = new RecordingSettingsStore();
            var viewModel = CreateViewModel(new AppSettings(), store);

            viewModel.DeskAlwaysOnTop = false;

            Assert.Empty(store.SavedSettings);
        }

        [Fact]
        public void SelectedTitleFont_WhenChanged_UpdatesAndSavesSettings()
        {
            var settings = new AppSettings();
            var store = new RecordingSettingsStore();
            var viewModel = CreateViewModel(settings, store);
            NoteFontOption nunito = FindFont(viewModel.TitleFonts, "Nunito");

            viewModel.SelectedTitleFont = nunito;

            Assert.Equal("Nunito", settings.TitleFont);
            Assert.Same(nunito, viewModel.SelectedTitleFont);
            Assert.Equal("Nunito", Assert.Single(store.SavedSettings).TitleFont);
        }

        [Fact]
        public void SelectedBodyFont_WhenChanged_UpdatesAndSavesSettings()
        {
            var settings = new AppSettings();
            var store = new RecordingSettingsStore();
            var viewModel = CreateViewModel(settings, store);
            NoteFontOption kalam = FindFont(viewModel.BodyFonts, "Kalam");

            viewModel.SelectedBodyFont = kalam;

            Assert.Equal("Kalam", settings.BodyFont);
            Assert.Same(kalam, viewModel.SelectedBodyFont);
            Assert.Equal("Kalam", Assert.Single(store.SavedSettings).BodyFont);
        }

        [Fact]
        public void SelectedFonts_WhenNullOrOutsideList_KeepSettings()
        {
            var settings = new AppSettings();
            var store = new RecordingSettingsStore();
            var viewModel = CreateViewModel(settings, store);

            viewModel.SelectedTitleFont = null;
            viewModel.SelectedBodyFont = new NoteFontOption("Arial", "Arial", NoteFonts.RegularWeight, 1);
            // Uma fonte de título não é aceita como fonte do texto.
            viewModel.SelectedBodyFont = FindFont(viewModel.TitleFonts, "Lora");

            Assert.Equal(NoteFonts.DefaultTitleFontName, settings.TitleFont);
            Assert.Equal(NoteFonts.DefaultBodyFontName, settings.BodyFont);
            Assert.Empty(store.SavedSettings);
        }

        [Fact]
        public void SelectedFonts_ReflectCurrentSettings()
        {
            var settings = new AppSettings { TitleFont = "DM Sans", BodyFont = "Gochi Hand" };
            var viewModel = CreateViewModel(settings, new RecordingSettingsStore());

            Assert.Equal("DM Sans", viewModel.SelectedTitleFont?.DisplayName);
            Assert.Equal("Gochi Hand", viewModel.SelectedBodyFont?.DisplayName);
        }

        private static SettingsViewModel CreateViewModel(
            AppSettings settings,
            RecordingSettingsStore store)
        {
            var backup = new BackupViewModel(
                new FakeNotesRepository(),
                new FakeNotesBackupStore(),
                new FakeBackupDialogService(),
                new RecordingDialogService(),
                (_, _) => { });

            return new SettingsViewModel(settings, store, backup);
        }

        private static NoteFontOption FindFont(IReadOnlyList<NoteFontOption> fonts, string name)
        {
            return Assert.Single(fonts, font => font.DisplayName == name);
        }

        private static List<string?> RecordChanges(SettingsViewModel viewModel)
        {
            var changes = new List<string?>();
            viewModel.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

            return changes;
        }
    }
}
