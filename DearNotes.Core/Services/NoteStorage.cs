using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using DearNotes.Models;

namespace DearNotes.Services
{
    public sealed class NoteStorage : INoteStore
    {
        private const int MaxInvalidBackups = 5;

        private static readonly JsonSerializerOptions serializerOptions = new()
        {
            WriteIndented = true
        };

        private readonly string folderPath;

        private readonly string filePath;

        private readonly INoteEncryption encryption;

        public NoteStorage(INoteEncryption encryption)
            : this(AppPaths.NotesFilePath, encryption)
        {
        }

        public NoteStorage(
            string filePath,
            INoteEncryption encryption)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
            ArgumentNullException.ThrowIfNull(encryption);

            this.filePath = Path.GetFullPath(filePath);
            this.encryption = encryption;

            folderPath = Path.GetDirectoryName(this.filePath)
                ?? throw new ArgumentException(
                    "O caminho do arquivo precisa conter uma pasta.",
                    nameof(filePath));
        }

        public void Save(IReadOnlyList<Note> notes)
        {
            Directory.CreateDirectory(folderPath);

            byte[] plaintext = NotesDocumentSerializer.Serialize(notes);

            EncryptedNotePayload payload;

            try
            {
                payload = encryption.Encrypt(plaintext);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(plaintext);
            }

            var protectedFile = new ProtectedNotesFile
            {
                Protection = ProtectedNotesFile.ProtectionName,
                FormatVersion = ProtectedNotesFile.CurrentFormatVersion,
                KeyId = payload.KeyId,
                Nonce = Convert.ToBase64String(payload.Nonce),
                Tag = Convert.ToBase64String(payload.Tag),
                Ciphertext = Convert.ToBase64String(payload.Ciphertext)
            };

            string json = JsonSerializer.Serialize(
                protectedFile,
                serializerOptions);

            string temporaryPath = filePath + ".tmp";

            File.WriteAllText(temporaryPath, json);

            if (File.Exists(filePath))
            {
                File.Replace(temporaryPath, filePath, null);
            }
            else
            {
                File.Move(temporaryPath, filePath);
            }
        }

        public IReadOnlyList<Note> Load(out string? warningMessage)
        {
            warningMessage = null;

            string json;

            try
            {
                json = File.ReadAllText(filePath);
            }
            catch (FileNotFoundException)
            {
                return new List<Note>();
            }
            catch (DirectoryNotFoundException)
            {
                return new List<Note>();
            }

            try
            {
                NotesDocument document = ReadDocument(json);

                return NotesDocumentSerializer.CreateNotes(document);
            }
            catch (JsonException)
            {
                return RecoverInvalidFile(out warningMessage);
            }
        }

        private NotesDocument ReadDocument(string json)
        {
            using JsonDocument parsed = JsonDocument.Parse(json);

            return parsed.RootElement.ValueKind switch
            {
                JsonValueKind.Array => ReadLegacyDocument(parsed.RootElement),
                JsonValueKind.Object => ReadDocumentObject(parsed.RootElement),
                _ => throw new JsonException(
                    "O arquivo não contém um documento de notas.")
            };
        }

        private NotesDocument ReadDocumentObject(JsonElement root)
        {
            if (root.TryGetProperty("Protection", out _))
            {
                return ReadProtectedDocument(root);
            }

            return NotesDocumentSerializer.ReadCurrentDocument(root);
        }

        private NotesDocument ReadProtectedDocument(JsonElement root)
        {
            ProtectedNotesFile? file =
                root.Deserialize<ProtectedNotesFile>();

            if (file is null ||
                file.Protection != ProtectedNotesFile.ProtectionName ||
                file.FormatVersion != ProtectedNotesFile.CurrentFormatVersion)
            {
                throw new JsonException(
                    "O envelope de criptografia não é suportado.");
            }

            EncryptedNotePayload payload = CreatePayload(file);

            byte[] plaintext = encryption.Decrypt(payload);

            try
            {
                using JsonDocument inner = JsonDocument.Parse(plaintext);

                return NotesDocumentSerializer.ReadCurrentDocument(inner.RootElement);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(plaintext);
            }
        }

        private static EncryptedNotePayload CreatePayload(
            ProtectedNotesFile file)
        {
            if (string.IsNullOrWhiteSpace(file.KeyId) ||
                file.Nonce is null ||
                file.Tag is null ||
                file.Ciphertext is null)
            {
                throw new JsonException(
                    "O envelope de criptografia está incompleto.");
            }

            try
            {
                return new EncryptedNotePayload(
                    file.KeyId,
                    Convert.FromBase64String(file.Nonce),
                    Convert.FromBase64String(file.Tag),
                    Convert.FromBase64String(file.Ciphertext));
            }
            catch (FormatException)
            {
                throw new JsonException(
                    "O envelope de criptografia está inválido.");
            }
        }

        // Versões anteriores gravavam apenas a lista de notas, sem metadados.
        private static NotesDocument ReadLegacyDocument(JsonElement root)
        {
            List<NoteDocument>? notes =
                root.Deserialize<List<NoteDocument>>();

            if (notes is null)
            {
                throw new JsonException(
                    "O arquivo não contém uma lista de notas.");
            }

            return new NotesDocument
            {
                SchemaVersion = 0,
                Notes = notes
            };
        }

        private List<Note> RecoverInvalidFile(out string? warningMessage)
        {
            string backupPath = Path.Combine(
                folderPath,
                $"notes-invalid-{Guid.NewGuid():N}.json");

            File.Copy(filePath, backupPath);

            PruneInvalidBackups();

            warningMessage =
                "Não foi possível carregar as notas porque o arquivo " +
                "contém dados inválidos.\n\n" +
                "Uma cópia do arquivo foi preservada em: \n" +
                backupPath;

            return new List<Note>();
        }

        private void PruneInvalidBackups()
        {
            try
            {
                FileInfo[] expiredBackups = new DirectoryInfo(folderPath)
                    .GetFiles("notes-invalid-*.json")
                    .OrderByDescending(file => file.LastWriteTimeUtc)
                    .Skip(MaxInvalidBackups)
                    .ToArray();

                foreach (FileInfo backup in expiredBackups)
                {
                    backup.Delete();
                }
            }
            catch (Exception ex) when (
                ex is IOException ||
                ex is UnauthorizedAccessException)
            {
                Debug.WriteLine(
                    $"Não foi possível remover backups antigos: {ex.Message}");
            }
        }
    }
}
