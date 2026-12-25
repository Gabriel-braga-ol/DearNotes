using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using DearNotes.Models;
using DearNotes.Services;

namespace DearNotes.Tests
{
    public sealed class NotesBackupStoreTests
    {
        private const string Password = "senha-de-teste";

        private readonly NotesBackupStore store = new();

        [Fact]
        public void Export_ThenRead_RestoresAllFields()
        {
            using var directory = new TemporaryDirectory();
            string filePath = directory.Combine("copia.dearnotes");
            Note note = CreateNote();

            store.Export(filePath, [note], Password);
            Note restored = Assert.Single(store.Read(filePath, Password));

            Assert.Equal(note.Id, restored.Id);
            Assert.Equal(note.Title, restored.Title);
            Assert.Equal(note.Content, restored.Content);
            Assert.Equal(note.Color, restored.Color);
            Assert.True(restored.IsPinnedToDesk);
            Assert.Equal(note.CreatedAt, restored.CreatedAt);
            Assert.Equal(note.UpdatedAt, restored.UpdatedAt);
        }

        [Fact]
        public void Export_DoesNotWritePlaintextOrPassword()
        {
            using var directory = new TemporaryDirectory();
            string filePath = directory.Combine("copia.dearnotes");

            store.Export(filePath, [CreateNote()], Password);
            string content = File.ReadAllText(filePath);

            Assert.DoesNotContain("Compras", content, StringComparison.Ordinal);
            Assert.DoesNotContain("Leite", content, StringComparison.Ordinal);
            Assert.DoesNotContain(Password, content, StringComparison.Ordinal);
        }

        [Fact]
        public void Export_Twice_ReplacesFileWithNewSaltAndNonce()
        {
            using var directory = new TemporaryDirectory();
            string filePath = directory.Combine("copia.dearnotes");

            store.Export(filePath, [CreateNote()], Password);
            JsonObject first = ReadEnvelope(filePath);
            store.Export(filePath, [CreateNote()], Password);
            JsonObject second = ReadEnvelope(filePath);

            Assert.NotEqual((string?)first["Salt"], (string?)second["Salt"]);
            Assert.NotEqual((string?)first["Nonce"], (string?)second["Nonce"]);
            Assert.Single(Directory.GetFiles(directory.Path));
        }

        [Fact]
        public void Read_WithWrongPassword_Throws()
        {
            using var directory = new TemporaryDirectory();
            string filePath = directory.Combine("copia.dearnotes");
            store.Export(filePath, [CreateNote()], Password);

            Assert.ThrowsAny<CryptographicException>(
                () => store.Read(filePath, "outra-senha"));
        }

        [Fact]
        public void Read_WithTamperedCiphertext_Throws()
        {
            using var directory = new TemporaryDirectory();
            string filePath = directory.Combine("copia.dearnotes");
            store.Export(filePath, [CreateNote()], Password);
            JsonObject envelope = ReadEnvelope(filePath);
            byte[] ciphertext = Convert.FromBase64String((string)envelope["Ciphertext"]!);
            ciphertext[0] ^= 1;
            envelope["Ciphertext"] = Convert.ToBase64String(ciphertext);
            File.WriteAllText(filePath, envelope.ToJsonString());

            Assert.ThrowsAny<CryptographicException>(
                () => store.Read(filePath, Password));
        }

        [Theory]
        [InlineData("FormatVersion", 2)]
        [InlineData("Iterations", 0)]
        [InlineData("Iterations", int.MaxValue)]
        [InlineData("Salt", null)]
        [InlineData("Salt", "não é base64")]
        [InlineData("Protection", "dpapi-aes-gcm")]
        public void Read_WithUnsupportedEnvelope_ThrowsInvalidData(
            string property,
            object? value)
        {
            using var directory = new TemporaryDirectory();
            string filePath = directory.Combine("copia.dearnotes");
            store.Export(filePath, [CreateNote()], Password);
            JsonObject envelope = ReadEnvelope(filePath);
            envelope[property] = JsonValue.Create(value);
            File.WriteAllText(filePath, envelope.ToJsonString());

            Assert.Throws<InvalidDataException>(() => store.Read(filePath, Password));
        }

        [Theory]
        [InlineData("")]
        [InlineData("texto qualquer")]
        [InlineData("[]")]
        [InlineData("{}")]
        public void Read_WithOtherFile_ThrowsInvalidData(string content)
        {
            using var directory = new TemporaryDirectory();
            string filePath = directory.Combine("copia.dearnotes");
            File.WriteAllText(filePath, content);

            Assert.Throws<InvalidDataException>(() => store.Read(filePath, Password));
        }

        private static JsonObject ReadEnvelope(string filePath)
        {
            return JsonNode.Parse(File.ReadAllText(filePath))!.AsObject();
        }

        private static Note CreateNote()
        {
            return new Note
            {
                Title = "Compras",
                Content = "Leite",
                Color = "#112233",
                IsPinnedToDesk = true
            };
        }
    }
}
