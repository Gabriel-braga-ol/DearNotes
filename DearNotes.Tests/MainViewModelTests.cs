using System.Linq;
using System.Threading.Tasks;
using DearNotes.Models;
using DearNotes.Services;
using DearNotes.ViewModels;

namespace DearNotes.Tests
{
    public sealed class MainViewModelTests
    {
        [Fact]
        public void ShowOnlyDesk_WhenAnotherNoteIsPinned_ShowsIt()
        {
            var repository = new FakeNotesRepository();
            repository.CreateNote().IsPinnedToDesk = true;
            Note other = repository.CreateNote();
            using var viewModel = new MainViewModel(repository, new RecordingDialogService());
            viewModel.ShowOnlyDesk = true;

            other.IsPinnedToDesk = true;

            Assert.Equal(2, viewModel.VisibleNoteCount);
        }

        [Fact]
        public void SearchText_WhenMatchesTitleOrContent_FiltersVisibleNotes()
        {
            var repository = new FakeNotesRepository();

            repository.Notes.Add(CreateNote("Lista de compras", "comprar leite e ovos"));
            repository.Notes.Add(CreateNote("Ideias", "COMPRAR pão"));

            using var viewModel = new MainViewModel(
                repository,
                new RecordingDialogService());

            viewModel.SearchText = "comprar";

            Assert.Equal(2, VisibleNotes(viewModel).Length);
            Assert.Equal(2, viewModel.VisibleNoteCount);

            viewModel.SearchText = "pão";

            Assert.Single(VisibleNotes(viewModel));
            Assert.Equal(1, viewModel.VisibleNoteCount);
        }

        [Fact]
        public void CreateNote_WhenFiltersAreActive_ClearsFiltersAndSelectsNewNote()
        {
            var repository = new FakeNotesRepository();
            Note pinned = CreateNote("Fixada", "pão", isPinned: true);

            repository.Notes.Add(pinned);

            using var viewModel = new MainViewModel(
                repository,
                new RecordingDialogService());

            viewModel.SearchText = "pão";
            viewModel.ShowOnlyDesk = true;

            Note? createdNote = null;
            viewModel.NoteCreated += note => createdNote = note;

            viewModel.CreateNoteCommand.Execute(null);

            Assert.NotNull(createdNote);
            Assert.False(viewModel.ShowOnlyDesk);
            Assert.Equal(string.Empty, viewModel.SearchText);
            Assert.Same(createdNote, viewModel.SelectedNote);
            Assert.Contains(createdNote, VisibleNotes(viewModel));
        }

        [Fact]
        public void ToggleDeskPin_WhenFanIsFull_PinsNoteWithoutWarning()
        {
            var repository = new FakeNotesRepository();
            var dialogs = new RecordingDialogService();

            for (int index = 0; index < DeskNoteWindow.MaxVisibleNotes; index++)
            {
                repository.Notes.Add(
                    CreateNote($"Fixada {index}", string.Empty, isPinned: true));
            }

            Note candidate = CreateNote("Candidata", string.Empty);
            repository.Notes.Add(candidate);

            using var viewModel = new MainViewModel(repository, dialogs);
            viewModel.SelectedNote = candidate;

            int savesBeforeToggle = repository.SavePendingChangesCalls;

            viewModel.ToggleDeskPinCommand.Execute(null);

            Assert.True(candidate.IsPinnedToDesk);
            Assert.Empty(dialogs.Information);
            Assert.Equal(savesBeforeToggle + 1, repository.SavePendingChangesCalls);
        }

        [Fact]
        public void ToggleDeskPin_WhenBelowLimit_PinsNoteAndSaves()
        {
            var repository = new FakeNotesRepository();
            Note note = CreateNote("Nota", string.Empty);

            repository.Notes.Add(note);

            using var viewModel = new MainViewModel(
                repository,
                new RecordingDialogService());

            viewModel.SelectedNote = note;

            int savesBeforeToggle = repository.SavePendingChangesCalls;

            viewModel.ToggleDeskPinCommand.Execute(null);

            Assert.True(note.IsPinnedToDesk);
            Assert.Equal(savesBeforeToggle + 1, repository.SavePendingChangesCalls);
        }

        [Fact]
        public void DeleteSelectedNote_RemovesNoteAndSelectsNextVisibleNote()
        {
            var repository = new FakeNotesRepository();
            var dialogs = new RecordingDialogService();

            Note first = CreateNote("Primeira", string.Empty);
            Note second = CreateNote("Segunda", string.Empty);

            repository.Notes.Add(first);
            repository.Notes.Add(second);

            using var viewModel = new MainViewModel(repository, dialogs);

            viewModel.SelectedNote = first;

            int savesBeforeDelete = repository.SavePendingChangesCalls;

            viewModel.DeleteSelectedNote();

            Assert.DoesNotContain(first, repository.Notes);
            Assert.Same(second, viewModel.SelectedNote);
            Assert.Single(dialogs.Confirmations);
            Assert.Equal(savesBeforeDelete + 1, repository.SavePendingChangesCalls);
        }

        [Fact]
        public void DeleteSelectedNote_WhenConfirmationIsDeclined_KeepsNote()
        {
            var repository = new FakeNotesRepository();
            Note note = CreateNote("Nota", "conteúdo");

            repository.Notes.Add(note);

            var dialogs = new RecordingDialogService
            {
                ConfirmResult = false
            };

            using var viewModel = new MainViewModel(repository, dialogs);

            int savesBeforeDelete = repository.SavePendingChangesCalls;

            viewModel.DeleteNoteCommand.Execute(null);

            Assert.Contains(note, repository.Notes);
            Assert.Single(dialogs.Confirmations);
            Assert.Equal(savesBeforeDelete, repository.SavePendingChangesCalls);
        }

        [Fact]
        public void ShowOnlyDesk_WhenEnabled_ShowsOnlyPinnedNotesAndSelectsOne()
        {
            var repository = new FakeNotesRepository();

            Note pinned = CreateNote("Fixada", string.Empty, isPinned: true);
            Note loose = CreateNote("Solta", string.Empty);

            repository.Notes.Add(pinned);
            repository.Notes.Add(loose);

            using var viewModel = new MainViewModel(
                repository,
                new RecordingDialogService());

            viewModel.SelectedNote = loose;
            viewModel.ShowOnlyDesk = true;

            Assert.Same(pinned, Assert.Single(VisibleNotes(viewModel)));
            Assert.Same(pinned, viewModel.SelectedNote);
            Assert.Equal(1, viewModel.VisibleNoteCount);

            viewModel.ShowOnlyDesk = false;

            Assert.Equal(2, VisibleNotes(viewModel).Length);
        }

        [Fact]
        public void ToggleDeskPin_WhenDeskFilterIsActive_RemovesUnpinnedNote()
        {
            var repository = new FakeNotesRepository();
            Note pinned = CreateNote("Fixada", string.Empty, isPinned: true);

            repository.Notes.Add(pinned);

            using var viewModel = new MainViewModel(
                repository,
                new RecordingDialogService());

            viewModel.SelectedNote = pinned;
            viewModel.ShowOnlyDesk = true;

            viewModel.ToggleDeskPinCommand.Execute(null);

            Assert.False(pinned.IsPinnedToDesk);
            Assert.Empty(VisibleNotes(viewModel));
            Assert.Null(viewModel.SelectedNote);
        }

        [Fact]
        public void OpenSettingsCommand_RaisesSettingsRequested()
        {
            using var viewModel = new MainViewModel(
                new FakeNotesRepository(),
                new RecordingDialogService());

            int requests = 0;
            viewModel.SettingsRequested += () => requests++;

            viewModel.OpenSettingsCommand.Execute(null);

            Assert.Equal(1, requests);
        }

        [Fact]
        public void SearchText_WhenSelectedNoteDoesNotMatch_SelectsFirstMatch()
        {
            var repository = new FakeNotesRepository();
            Note groceries = CreateNote("Mercado", "leite");
            Note ideas = CreateNote("Ideias", "viagem");

            repository.Notes.Add(groceries);
            repository.Notes.Add(ideas);

            using var viewModel = new MainViewModel(
                repository,
                new RecordingDialogService());

            viewModel.SelectedNote = groceries;
            viewModel.SearchText = "viagem";

            Assert.Same(ideas, Assert.Single(VisibleNotes(viewModel)));
            Assert.Same(ideas, viewModel.SelectedNote);
        }

        [Fact]
        public void SearchText_WhenNothingMatches_ClearsSelection()
        {
            var repository = new FakeNotesRepository();
            repository.Notes.Add(CreateNote("Mercado", "leite"));

            using var viewModel = new MainViewModel(
                repository,
                new RecordingDialogService());

            viewModel.SearchText = "viagem";

            Assert.Empty(VisibleNotes(viewModel));
            Assert.Null(viewModel.SelectedNote);
        }

        [Fact]
        public void EditingSelectedNote_WhenItStopsMatching_KeepsItVisible()
        {
            var repository = new FakeNotesRepository();
            Note groceries = CreateNote("Mercado", "leite");

            repository.Notes.Add(groceries);

            using var viewModel = new MainViewModel(
                repository,
                new RecordingDialogService());

            viewModel.SearchText = "leite";
            groceries.Content = "pão";

            Assert.Same(groceries, Assert.Single(VisibleNotes(viewModel)));
            Assert.Same(groceries, viewModel.SelectedNote);
        }

        [Fact]
        public void SelectedNote_WhenEditedNoteNoLongerMatches_RemovesItFromList()
        {
            var repository = new FakeNotesRepository();
            Note groceries = CreateNote("Mercado", "leite");
            Note bakery = CreateNote("Padaria", "leite e pão");

            repository.Notes.Add(groceries);
            repository.Notes.Add(bakery);

            using var viewModel = new MainViewModel(
                repository,
                new RecordingDialogService());

            viewModel.SearchText = "leite";
            groceries.Content = "ovos";

            viewModel.SelectedNote = bakery;

            Assert.Same(bakery, Assert.Single(VisibleNotes(viewModel)));
            Assert.Equal(1, viewModel.VisibleNoteCount);
        }

        [Fact]
        public void SearchText_WhenChangedWhileEditing_AppliesToEditedNote()
        {
            var repository = new FakeNotesRepository();
            Note groceries = CreateNote("Mercado", "leite");

            repository.Notes.Add(groceries);

            using var viewModel = new MainViewModel(
                repository,
                new RecordingDialogService());

            viewModel.SearchText = "leite";
            groceries.Content = "ovos";
            viewModel.SearchText = "lei";

            Assert.Empty(VisibleNotes(viewModel));
            Assert.Null(viewModel.SelectedNote);
        }

        [Fact]
        public void EditingOtherNote_WhenItStartsOrStopsMatching_UpdatesList()
        {
            var repository = new FakeNotesRepository();
            Note groceries = CreateNote("Mercado", "leite");
            Note deskNote = CreateNote("Desk", "ovos");

            repository.Notes.Add(groceries);
            repository.Notes.Add(deskNote);

            using var viewModel = new MainViewModel(
                repository,
                new RecordingDialogService());

            viewModel.SearchText = "leite";

            deskNote.Content = "leite condensado";

            Assert.Equal(
                new[] { groceries, deskNote },
                VisibleNotes(viewModel));
            Assert.Equal(2, viewModel.VisibleNoteCount);

            deskNote.Title = "Desk";
            deskNote.Content = "açúcar";

            Assert.Same(groceries, Assert.Single(VisibleNotes(viewModel)));
            Assert.Equal(1, viewModel.VisibleNoteCount);
        }

        [Fact]
        public void EditingRemovedNote_DoesNotAffectList()
        {
            var repository = new FakeNotesRepository();
            Note groceries = CreateNote("Mercado", "leite");
            Note removed = CreateNote("Removida", "ovos");

            repository.Notes.Add(groceries);
            repository.Notes.Add(removed);

            using var viewModel = new MainViewModel(
                repository,
                new RecordingDialogService());

            viewModel.SearchText = "leite";
            repository.RemoveNote(removed);

            removed.Content = "leite";

            Assert.Same(groceries, Assert.Single(VisibleNotes(viewModel)));
        }

        [Fact]
        public async Task ConfirmCloseAsync_WhenFlushFails_AsksConfirmation()
        {
            var repository = new FakeNotesRepository
            {
                FlushResult = false
            };

            var dialogs = new RecordingDialogService
            {
                ConfirmResult = false
            };

            using var viewModel = new MainViewModel(repository, dialogs);

            bool canClose = await viewModel.ConfirmCloseAsync();

            Assert.False(canClose);
            Assert.Single(dialogs.Confirmations);
        }

        [Fact]
        public async Task ConfirmCloseAsync_WhenFlushSucceeds_ClosesWithoutAsking()
        {
            var repository = new FakeNotesRepository();
            var dialogs = new RecordingDialogService();

            using var viewModel = new MainViewModel(repository, dialogs);

            bool canClose = await viewModel.ConfirmCloseAsync();

            Assert.True(canClose);
            Assert.Empty(dialogs.Confirmations);
        }

        [Fact]
        public void ShowLoadWarningIfAny_WhenWarningExists_ShowsWarning()
        {
            var repository = new FakeNotesRepository
            {
                LoadWarningMessage = "arquivo inválido"
            };

            var dialogs = new RecordingDialogService();

            using var viewModel = new MainViewModel(repository, dialogs);

            viewModel.ShowLoadWarningIfAny();

            Assert.Single(dialogs.Warnings);
            Assert.Equal("arquivo inválido", dialogs.Warnings[0].Message);
        }

        [Fact]
        public void ChangeNoteColorCommand_WhenColorIsInPalette_ChangesSelectedNoteColor()
        {
            var repository = new FakeNotesRepository();
            Note note = CreateNote("Nota", "texto");

            repository.Notes.Add(note);

            using var viewModel = new MainViewModel(
                repository,
                new RecordingDialogService());

            string color = NotePalette.Colors[2];

            viewModel.ChangeNoteColorCommand.Execute(color);

            Assert.Equal(color, note.Color);
        }

        [Fact]
        public void ChangeNoteColorCommand_WhenColorIsOutsidePalette_KeepsNoteColor()
        {
            var repository = new FakeNotesRepository();
            Note note = CreateNote("Nota", "texto");

            repository.Notes.Add(note);

            using var viewModel = new MainViewModel(
                repository,
                new RecordingDialogService());

            string originalColor = note.Color;

            viewModel.ChangeNoteColorCommand.Execute("#000000");
            viewModel.ChangeNoteColorCommand.Execute(null);

            Assert.Equal(originalColor, note.Color);
        }

        private static Note[] VisibleNotes(MainViewModel viewModel)
        {
            return viewModel.FilteredNotes
                .Cast<Note>()
                .ToArray();
        }

        private static Note CreateNote(
            string title,
            string content,
            bool isPinned = false)
        {
            return new Note
            {
                Title = title,
                Content = content,
                IsPinnedToDesk = isPinned
            };
        }
    }
}
