using System.Collections.Generic;
using System.IO;
using DearNotes.Models;
using DearNotes.Services;

namespace DearNotes.Tests
{
    public sealed class SettingsStoreTests
    {
        [Fact]
        public void Save_ThenLoad_RestoresSettings()
        {
            using var directory = new TemporaryDirectory();
            var warnings = new List<string>();
            var store = new SettingsStore(directory.Combine("settings.json"), warnings.Add);

            store.Save(new AppSettings
            {
                DeskAlwaysOnTop = true,
                TitleFont = "Lora",
                BodyFont = "Shantell Sans"
            });

            AppSettings settings = store.Load();

            Assert.True(settings.DeskAlwaysOnTop);
            Assert.Equal("Lora", settings.TitleFont);
            Assert.Equal("Shantell Sans", settings.BodyFont);
            Assert.Empty(warnings);
        }

        [Fact]
        public void Save_DoesNotLeaveTemporaryFile()
        {
            using var directory = new TemporaryDirectory();
            string filePath = directory.Combine("settings.json");
            var store = new SettingsStore(filePath, _ => { });

            store.Save(new AppSettings());

            Assert.True(File.Exists(filePath));
            Assert.False(File.Exists(filePath + ".tmp"));
        }

        [Fact]
        public void Load_WhenFileDoesNotExist_ReturnsDefaultsAndLogs()
        {
            using var directory = new TemporaryDirectory();
            var warnings = new List<string>();
            var store = new SettingsStore(directory.Combine("settings.json"), warnings.Add);

            AppSettings settings = store.Load();

            AssertDefaults(settings);
            Assert.Single(warnings);
        }

        [Theory]
        [InlineData("{ isto não é JSON")]
        [InlineData("null")]
        [InlineData("{ \"DeskAlwaysOnTop\": \"sim\" }")]
        public void Load_WhenFileIsInvalid_ReturnsDefaultsAndLogs(string json)
        {
            using var directory = new TemporaryDirectory();
            string filePath = directory.Combine("settings.json");
            File.WriteAllText(filePath, json);

            var warnings = new List<string>();
            var store = new SettingsStore(filePath, warnings.Add);

            AppSettings settings = store.Load();

            AssertDefaults(settings);
            Assert.Single(warnings);
        }

        [Fact]
        public void Load_WhenFontsAreUnknown_UsesDefaultFontsAndKeepsOtherValues()
        {
            using var directory = new TemporaryDirectory();
            string filePath = directory.Combine("settings.json");
            File.WriteAllText(
                filePath,
                "{ \"DeskAlwaysOnTop\": true, \"TitleFont\": \"Comic Sans\", \"BodyFont\": null }");

            var warnings = new List<string>();
            var store = new SettingsStore(filePath, warnings.Add);

            AppSettings settings = store.Load();

            Assert.True(settings.DeskAlwaysOnTop);
            Assert.Equal(NoteFonts.DefaultTitleFontName, settings.TitleFont);
            Assert.Equal(NoteFonts.DefaultBodyFontName, settings.BodyFont);
            Assert.Equal(2, warnings.Count);
        }

        [Fact]
        public void Load_WhenOnlySomeValuesArePresent_UsesDefaultsForTheRest()
        {
            using var directory = new TemporaryDirectory();
            string filePath = directory.Combine("settings.json");
            File.WriteAllText(filePath, "{ \"BodyFont\": \"Kalam\" }");

            var store = new SettingsStore(filePath, _ => { });

            AppSettings settings = store.Load();

            Assert.False(settings.DeskAlwaysOnTop);
            Assert.Equal(NoteFonts.DefaultTitleFontName, settings.TitleFont);
            Assert.Equal("Kalam", settings.BodyFont);
        }

        [Fact]
        public void Save_WhenFolderCannotBeCreated_LogsWithoutThrowing()
        {
            using var directory = new TemporaryDirectory();
            string blockingFile = directory.Combine("bloqueio");
            File.WriteAllText(blockingFile, string.Empty);

            var warnings = new List<string>();
            var store = new SettingsStore(
                Path.Combine(blockingFile, "settings.json"),
                warnings.Add);

            store.Save(new AppSettings());

            Assert.Single(warnings);
        }

        private static void AssertDefaults(AppSettings settings)
        {
            Assert.False(settings.DeskAlwaysOnTop);
            Assert.Equal(NoteFonts.DefaultTitleFontName, settings.TitleFont);
            Assert.Equal(NoteFonts.DefaultBodyFontName, settings.BodyFont);
        }
    }
}
