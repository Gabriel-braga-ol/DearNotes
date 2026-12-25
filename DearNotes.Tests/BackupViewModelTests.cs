using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using DearNotes.Models;
using DearNotes.ViewModels;

namespace DearNotes.Tests
{
    public sealed class BackupViewModelTests
    {
        private const string Password = "senha-de-teste";

        private const string BackupPath = "copia.dearnotes";

        private readonly FakeNotesRepository repository = new();

        private readonly FakeNotesBackupStore store = new();

        private readonly FakeBackupDialogService backupDialogs = new();

        private readonly RecordingDialogService dialogs = new();

        private readonly List<Exception> loggedErrors = new();

        private readonly BackupViewModel viewModel;

        public BackupViewModelTests()
        {
            viewModel = new BackupViewModel(
                repository,
                store,
                backupDialogs,
                dialogs,
                (_, exception) => loggedErrors.Add(exception));
        }

        [Fact]
        public async Task ExportAsync_WithPathAndPassword_ExportsSnapshot()
        {
            Note note = repository.CreateNote();
            backupDialogs.ExportPath = BackupPath;
            backupDialogs.NewPassword = Password;

            await viewModel.ExportAsync();

            Assert.Equal(BackupPath, store.ExportedPath);
            Assert.Equal(Password, store.StoredPassword);
            Note exported = Assert.Single(store.StoredNotes);
            Assert.Equal(note.Id, exported.Id);
            Assert.NotSame(note, exported);
            Assert.Single(dialogs.Information);
            Assert.False(viewModel.IsBusy);
        }

        [Fact]
        public async Task ExportAsync_WithoutNotes_OnlyInforms()
        {
            backupDialogs.ExportPath = BackupPath;
            backupDialogs.NewPassword = Password;

            await viewModel.ExportAsync();

            Assert.Null(store.ExportedPath);
            Assert.Single(dialogs.Information);
        }

        [Fact]
        public async Task ExportAsync_WithOtherExtension_DoesNotOverwriteFile()
        {
            repository.CreateNote();
            backupDialogs.ExportPath = "notes.json";
            backupDialogs.NewPassword = Password;

            await viewModel.ExportAsync();

            Assert.Null(store.ExportedPath);
            Assert.Single(dialogs.Warnings);
        }

        [Fact]
        public async Task ExportAsync_WhenPasswordIsCanceled_DoesNotExport()
        {
            repository.CreateNote();
            backupDialogs.ExportPath = BackupPath;

            await viewModel.ExportAsync();

            Assert.Null(store.ExportedPath);
            Assert.Empty(dialogs.Information);
        }

        [Fact]
        public async Task ExportAsync_WhenWriteFails_LogsAndShowsError()
        {
            repository.CreateNote();
            backupDialogs.ExportPath = BackupPath;
            backupDialogs.NewPassword = Password;
            store.Failure = new IOException("Disco cheio.");

            await viewModel.ExportAsync();

            Assert.Single(loggedErrors);
            Assert.Single(dialogs.Errors);
            Assert.Empty(dialogs.Information);
            Assert.True(viewModel.ExportCommand.CanExecute(null));
        }

        [Fact]
        public async Task RestoreAsync_AfterWrongPassword_AsksAgainAndMerges()
        {
            Note existing = repository.CreateNote();
            PrepareRestore("errada", Password);

            await viewModel.RestoreAsync();

            Assert.Single(dialogs.Warnings);
            Assert.Single(dialogs.Confirmations);
            Assert.Equal([existing, store.StoredNotes[0]], repository.Notes);
            Assert.Equal(1, repository.SavePendingChangesCalls);
        }

        [Fact]
        public async Task RestoreAsync_WhenNotConfirmed_KeepsNotes()
        {
            PrepareRestore(Password);
            dialogs.ConfirmResult = false;

            await viewModel.RestoreAsync();

            Assert.Empty(repository.Notes);
            Assert.Equal(0, repository.SavePendingChangesCalls);
        }

        [Fact]
        public async Task RestoreAsync_WhenNothingChanges_DoesNotAskConfirmation()
        {
            Note note = repository.CreateNote();
            PrepareRestore(Password);
            store.StoredNotes = [note.CreateSnapshot()];

            await viewModel.RestoreAsync();

            Assert.Empty(dialogs.Confirmations);
            Assert.Single(dialogs.Information);
        }

        [Fact]
        public async Task RestoreAsync_WhenFileIsInvalid_ShowsErrorAndKeepsNotes()
        {
            PrepareRestore(Password);
            store.Failure = new InvalidDataException("Arquivo inválido.");

            await viewModel.RestoreAsync();

            Assert.Single(dialogs.Errors);
            Assert.Single(loggedErrors);
            Assert.Empty(repository.Notes);
        }

        private void PrepareRestore(params string[] typedPasswords)
        {
            store.StoredPassword = Password;
            store.StoredNotes = [new Note { Title = "Do backup" }];
            backupDialogs.RestorePath = BackupPath;

            foreach (string password in typedPasswords)
            {
                backupDialogs.ExistingPasswords.Enqueue(password);
            }
        }
    }
}
