using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using DearNotes.Models;

namespace DearNotes.Services
{
    /// <summary>
    /// Converte notas no documento versionado e de volta. É o mesmo documento
    /// em notes.json e no backup, para que os dois sigam as mesmas validações.
    /// </summary>
    internal static class NotesDocumentSerializer
    {
        private const string ColorPattern = @"\A#[0-9a-fA-F]{6}\z";

        private static readonly JsonSerializerOptions serializerOptions = new()
        {
            WriteIndented = true
        };

        // O resultado é texto puro: quem chama deve cifrá-lo e zerá-lo.
        public static byte[] Serialize(IReadOnlyList<Note> notes)
        {
            var document = new NotesDocument
            {
                SchemaVersion = NotesDocument.CurrentSchemaVersion,
                Notes = notes
                    .Select(ToDocument)
                    .ToList()
            };

            return JsonSerializer.SerializeToUtf8Bytes(
                document,
                serializerOptions);
        }

        public static NotesDocument ReadCurrentDocument(JsonElement root)
        {
            if (!root.TryGetProperty("SchemaVersion", out _) ||
                !root.TryGetProperty("Notes", out _))
            {
                throw new JsonException(
                    "O arquivo não contém um documento de notas.");
            }

            NotesDocument? document =
                root.Deserialize<NotesDocument>();

            if (document is null || document.Notes is null)
            {
                throw new JsonException(
                    "O arquivo não contém um documento de notas.");
            }

            if (document.SchemaVersion !=
                NotesDocument.CurrentSchemaVersion)
            {
                throw new JsonException(
                    "A versão do formato de notas não é suportada.");
            }

            return document;
        }

        public static List<Note> CreateNotes(NotesDocument document)
        {
            var notes = new List<Note>(document.Notes.Count);

            foreach (NoteDocument? note in document.Notes)
            {
                if (note is null)
                {
                    throw new JsonException(
                        "O arquivo contém uma nota nula.");
                }

                notes.Add(CreateNote(note));
            }

            return notes;
        }

        private static Note CreateNote(NoteDocument document)
        {
            if (document.Title is null || document.Content is null)
            {
                throw new JsonException(
                    "O arquivo contém uma nota com título ou conteúdo nulo.");
            }

            DateTimeOffset now = DateTimeOffset.UtcNow;

            DateTimeOffset createdAt = document.CreatedAt == default
                ? now
                : document.CreatedAt;

            DateTimeOffset updatedAt = document.UpdatedAt == default
                ? createdAt
                : document.UpdatedAt;

            if (updatedAt < createdAt)
            {
                updatedAt = createdAt;
            }

            Guid id = document.Id == Guid.Empty
                ? Guid.NewGuid()
                : document.Id;

            return new Note(
                id,
                document.Title,
                document.Content,
                ResolveColor(document.Color),
                document.IsPinnedToDesk,
                createdAt,
                updatedAt);
        }

        // A cor é apenas visual: uma cor inválida não justifica descartar o
        // arquivo inteiro, então a nota volta à cor padrão e é regravada
        // corrigida no próximo salvamento.
        private static string ResolveColor(string? color)
        {
            if (color is not null && Regex.IsMatch(color, ColorPattern))
            {
                return color;
            }

            Debug.WriteLine(
                "Uma nota com cor inválida recebeu a cor padrão.");

            return NotePalette.DefaultColor;
        }

        private static NoteDocument ToDocument(Note note)
        {
            return new NoteDocument
            {
                Id = note.Id,
                Title = note.Title,
                Content = note.Content,
                Color = note.Color,
                IsPinnedToDesk = note.IsPinnedToDesk,
                CreatedAt = note.CreatedAt,
                UpdatedAt = note.UpdatedAt
            };
        }
    }
}
