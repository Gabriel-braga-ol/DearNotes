using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using DearNotes.Models;

namespace DearNotes.Services
{
    /// <summary>
    /// Grava e lê backups protegidos por senha. A derivação da chave é lenta de
    /// propósito: chame fora da thread da interface.
    /// </summary>
    public sealed class NotesBackupStore : INotesBackupStore
    {
        public const string FileExtension = ".dearnotes";

        // Recomendação da OWASP para PBKDF2 com SHA-256; encarece cada tentativa de senha.
        private const int DefaultIterations = 600_000;

        // Um arquivo adulterado não pode prender o aplicativo em uma derivação sem fim.
        private const int MaxIterations = 10_000_000;

        private const int SaltSize = 16;

        private static readonly JsonSerializerOptions serializerOptions = new()
        {
            WriteIndented = true
        };

        public void Export(
            string filePath,
            IReadOnlyList<Note> notes,
            string password)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
            ArgumentNullException.ThrowIfNull(notes);
            ArgumentException.ThrowIfNullOrEmpty(password);

            BackupFile backup = Protect(notes, password);

            WriteReplacing(
                filePath,
                JsonSerializer.Serialize(backup, serializerOptions));
        }

        public IReadOnlyList<Note> Read(string filePath, string password)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
            ArgumentException.ThrowIfNullOrEmpty(password);

            string json = File.ReadAllText(filePath);

            try
            {
                return Unprotect(ParseEnvelope(json), password);
            }
            catch (Exception ex) when (
                ex is JsonException ||
                ex is FormatException)
            {
                throw new InvalidDataException(
                    "O arquivo não é um backup válido do DearNotes.",
                    ex);
            }
        }

        private static BackupFile Protect(
            IReadOnlyList<Note> notes,
            string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);

            var encryption = new AesGcmNoteEncryption(
                new PasswordKeyProvider(password, salt, DefaultIterations));

            byte[] plaintext = NotesDocumentSerializer.Serialize(notes);

            try
            {
                EncryptedNotePayload payload = encryption.Encrypt(plaintext);

                return new BackupFile
                {
                    Protection = BackupFile.ProtectionName,
                    FormatVersion = BackupFile.CurrentFormatVersion,
                    KeyDerivation = BackupFile.KeyDerivationName,
                    Iterations = DefaultIterations,
                    Salt = Convert.ToBase64String(salt),
                    KeyId = payload.KeyId,
                    Nonce = Convert.ToBase64String(payload.Nonce),
                    Tag = Convert.ToBase64String(payload.Tag),
                    Ciphertext = Convert.ToBase64String(payload.Ciphertext)
                };
            }
            finally
            {
                CryptographicOperations.ZeroMemory(plaintext);
            }
        }

        private static BackupFile ParseEnvelope(string json)
        {
            BackupFile? backup = JsonSerializer.Deserialize<BackupFile>(json);

            if (backup is null ||
                backup.Protection != BackupFile.ProtectionName)
            {
                throw new InvalidDataException(
                    "O arquivo não é um backup do DearNotes.");
            }

            if (backup.FormatVersion != BackupFile.CurrentFormatVersion ||
                backup.KeyDerivation != BackupFile.KeyDerivationName)
            {
                throw new InvalidDataException(
                    "O backup foi criado por uma versão do DearNotes que esta não reconhece.");
            }

            return backup;
        }

        private static List<Note> Unprotect(BackupFile backup, string password)
        {
            if (backup.Iterations is < 1 or > MaxIterations ||
                string.IsNullOrWhiteSpace(backup.KeyId) ||
                backup.Salt is null ||
                backup.Nonce is null ||
                backup.Tag is null ||
                backup.Ciphertext is null)
            {
                throw new InvalidDataException(
                    "O backup está incompleto ou foi alterado.");
            }

            var payload = new EncryptedNotePayload(
                backup.KeyId,
                Convert.FromBase64String(backup.Nonce),
                Convert.FromBase64String(backup.Tag),
                Convert.FromBase64String(backup.Ciphertext));

            var encryption = new AesGcmNoteEncryption(
                new PasswordKeyProvider(
                    password,
                    Convert.FromBase64String(backup.Salt),
                    backup.Iterations));

            byte[] plaintext = encryption.Decrypt(payload);

            try
            {
                using JsonDocument document = JsonDocument.Parse(plaintext);

                return NotesDocumentSerializer.CreateNotes(
                    NotesDocumentSerializer.ReadCurrentDocument(
                        document.RootElement));
            }
            finally
            {
                CryptographicOperations.ZeroMemory(plaintext);
            }
        }

        // Gravar ao lado e trocar preserva um backup anterior se a gravação falhar.
        private static void WriteReplacing(string filePath, string content)
        {
            string temporaryPath = filePath + ".tmp";

            try
            {
                File.WriteAllText(temporaryPath, content);
                File.Move(temporaryPath, filePath, overwrite: true);
            }
            catch (Exception ex) when (
                ex is IOException ||
                ex is UnauthorizedAccessException)
            {
                File.Delete(temporaryPath);
                throw;
            }
        }
    }
}
