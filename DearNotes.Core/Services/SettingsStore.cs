using System;
using System.IO;
using System.Text.Json;
using DearNotes.Models;

namespace DearNotes.Services
{
    /// <summary>
    /// Lê e grava settings.json em texto puro: as preferências não contêm
    /// dados das notas. Qualquer problema na leitura volta aos padrões e é
    /// registrado pela ação de log recebida, para não travar o aplicativo.
    /// </summary>
    public sealed class SettingsStore : ISettingsStore
    {
        private static readonly JsonSerializerOptions serializerOptions = new()
        {
            WriteIndented = true
        };

        private readonly string filePath;

        private readonly Action<string> logWarning;

        public SettingsStore(string filePath, Action<string> logWarning)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
            ArgumentNullException.ThrowIfNull(logWarning);

            this.filePath = Path.GetFullPath(filePath);
            this.logWarning = logWarning;
        }

        public AppSettings Load()
        {
            if (!File.Exists(filePath))
            {
                logWarning("settings.json não encontrado; usando as configurações padrão.");

                return new AppSettings();
            }

            AppSettings? settings = TryRead();

            if (settings is null) return new AppSettings();

            ReplaceUnknownFonts(settings);

            return settings;
        }

        public void Save(AppSettings settings)
        {
            ArgumentNullException.ThrowIfNull(settings);

            string temporaryPath = filePath + ".tmp";

            try
            {
                string folder = Path.GetDirectoryName(filePath)
                    ?? throw new IOException("O caminho do arquivo não contém uma pasta.");

                Directory.CreateDirectory(folder);

                string json = JsonSerializer.Serialize(settings, serializerOptions);

                // Gravar ao lado e trocar evita um settings.json pela metade se o app fechar no meio.
                File.WriteAllText(temporaryPath, json);
                File.Move(temporaryPath, filePath, overwrite: true);
            }
            catch (Exception ex) when (
                ex is IOException ||
                ex is UnauthorizedAccessException)
            {
                logWarning($"Não foi possível salvar as configurações: {ex.Message}");
            }
        }

        private AppSettings? TryRead()
        {
            try
            {
                string json = File.ReadAllText(filePath);

                AppSettings? settings = JsonSerializer.Deserialize<AppSettings>(json);

                if (settings is null)
                {
                    logWarning("settings.json está vazio; usando as configurações padrão.");
                }

                return settings;
            }
            catch (Exception ex) when (
                ex is IOException ||
                ex is UnauthorizedAccessException ||
                ex is JsonException)
            {
                logWarning($"settings.json é inválido; usando as configurações padrão: {ex.Message}");

                return null;
            }
        }

        private void ReplaceUnknownFonts(AppSettings settings)
        {
            if (!NoteFonts.IsTitleFont(settings.TitleFont))
            {
                logWarning("Fonte dos títulos desconhecida em settings.json; usando a padrão.");
                settings.TitleFont = NoteFonts.DefaultTitleFontName;
            }

            if (!NoteFonts.IsBodyFont(settings.BodyFont))
            {
                logWarning("Fonte do texto desconhecida em settings.json; usando a padrão.");
                settings.BodyFont = NoteFonts.DefaultBodyFontName;
            }
        }
    }
}
