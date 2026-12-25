using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using DearNotes.Models;
using DearNotes.Services;

namespace DearNotes.Tests
{
    /// <summary>
    /// Backup em memória: guarda a última exportação e só abre com a mesma senha.
    /// </summary>
    public sealed class FakeNotesBackupStore : INotesBackupStore
    {
        public IReadOnlyList<Note> StoredNotes { get; set; } = [];

        public string StoredPassword { get; set; } = string.Empty;

        public string? ExportedPath { get; private set; }

        public Exception? Failure { get; set; }

        public void Export(string filePath, IReadOnlyList<Note> notes, string password)
        {
            if (Failure is not null) throw Failure;

            ExportedPath = filePath;
            StoredNotes = notes;
            StoredPassword = password;
        }

        public IReadOnlyList<Note> Read(string filePath, string password)
        {
            if (Failure is not null) throw Failure;

            return password == StoredPassword
                ? StoredNotes
                : throw new CryptographicException("Senha incorreta.");
        }
    }
}
