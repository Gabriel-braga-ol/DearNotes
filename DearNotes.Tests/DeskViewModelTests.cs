using System.Collections.Generic;
using System.Linq;
using DearNotes.Models;
using DearNotes.Services;
using DearNotes.ViewModels;

namespace DearNotes.Tests
{
    public sealed class DeskViewModelTests
    {
        [Fact]
        public void OpenNote_WhenNoteIsPinned_ExpandsAndOpensNote()
        {
            var repository = new FakeNotesRepository();
            Note note = CreateNote("Fixada", isPinned: true);

            repository.Notes.Add(note);

            using var viewModel = CreateViewModel(repository);

            viewModel.OpenNote(note);

            Assert.Same(note, viewModel.OpenedNote);
            Assert.True(viewModel.IsExpanded);
        }

        [Fact]
        public void OpenNote_WhenNoteIsNotPinned_IgnoresNote()
        {
            var repository = new FakeNotesRepository();
            Note note = CreateNote("Solta", isPinned: false);

            repository.Notes.Add(note);

            using var viewModel = CreateViewModel(repository);

            viewModel.OpenNote(note);

            Assert.Null(viewModel.OpenedNote);
        }

        [Fact]
        public void NoteChanged_WhenOpenedNoteIsUnpinned_ClosesNoteAndCollapsesDesk()
        {
            var repository = new FakeNotesRepository();
            Note note = CreateNote("Fixada", isPinned: true);

            repository.Notes.Add(note);

            using var viewModel = CreateViewModel(repository);

            viewModel.OpenNote(note);

            note.IsPinnedToDesk = false;

            repository.ReportNoteChanged(
                note,
                nameof(Note.IsPinnedToDesk));

            Assert.Null(viewModel.OpenedNote);
            Assert.False(viewModel.IsExpanded);
        }

        [Fact]
        public void SetExpanded_WhenDeskIsEmpty_StaysCollapsed()
        {
            var repository = new FakeNotesRepository();

            using var viewModel = CreateViewModel(repository);

            viewModel.SetExpanded(true);

            Assert.False(viewModel.IsExpanded);
        }

        [Fact]
        public void CloseNote_WhenNoteIsOpen_ClearsOpenedNote()
        {
            var repository = new FakeNotesRepository();
            Note note = CreateNote("Fixada", isPinned: true);

            repository.Notes.Add(note);

            using var viewModel = CreateViewModel(repository);

            viewModel.OpenNote(note);
            viewModel.CloseNote();

            Assert.Null(viewModel.OpenedNote);
        }

        [Fact]
        public void CreateNote_WhenDeskIsEmpty_AddsPinnedNoteAndOpensIt()
        {
            var repository = new FakeNotesRepository();
            var dialogs = new RecordingDialogService();

            using var viewModel = CreateViewModel(repository, dialogs);

            viewModel.CreateNoteCommand.Execute(null);

            Note note = Assert.Single(repository.Notes);

            Assert.True(note.IsPinnedToDesk);
            Assert.Same(note, viewModel.OpenedNote);
            Assert.True(viewModel.IsExpanded);
            Assert.Empty(dialogs.Information);
            Assert.Equal(1, repository.SavePendingChangesCalls);
        }

        [Fact]
        public void CreateNote_WhenFanIsFull_AddsPinnedNoteAndScrollsToIt()
        {
            var repository = new FakeNotesRepository();
            var dialogs = new RecordingDialogService();

            AddPinnedNotes(repository, DeskNoteWindow.MaxVisibleNotes);

            using var viewModel = CreateViewModel(repository, dialogs);

            viewModel.CreateNoteCommand.Execute(null);

            Note created = repository.Notes[^1];

            Assert.Equal(DeskNoteWindow.MaxVisibleNotes + 1, repository.Notes.Count);
            Assert.True(created.IsPinnedToDesk);
            Assert.Contains(created, VisibleNotes(viewModel));
            Assert.Equal(1, viewModel.FirstVisibleDeskNoteIndex);
            Assert.Same(created, viewModel.OpenedNote);
            Assert.Empty(dialogs.Information);
        }

        [Fact]
        public void VisibleDeskNotes_WithMoreThanEightPinned_ShowsFirstEightAndCountsTheRest()
        {
            var repository = new FakeNotesRepository();

            AddPinnedNotes(repository, 11);

            using var viewModel = CreateViewModel(repository);

            Assert.Equal(
                repository.Notes.Take(DeskNoteWindow.MaxVisibleNotes),
                VisibleNotes(viewModel));
            Assert.Equal(3, viewModel.HiddenDeskNotesCount);
            Assert.Equal(3, viewModel.DeskNotesAfterWindowCount);
            Assert.True(viewModel.HasHiddenDeskNotes);
        }

        [Fact]
        public void VisibleDeskNotes_WithEightPinned_HasNoHiddenNotes()
        {
            var repository = new FakeNotesRepository();

            AddPinnedNotes(repository, DeskNoteWindow.MaxVisibleNotes);

            using var viewModel = CreateViewModel(repository);

            Assert.Equal(DeskNoteWindow.MaxVisibleNotes, VisibleNotes(viewModel).Count);
            Assert.False(viewModel.HasHiddenDeskNotes);
        }

        [Fact]
        public void ScrollDeskNotes_PastTheEnd_StopsWithFullWindow()
        {
            var repository = new FakeNotesRepository();

            AddPinnedNotes(repository, 10);

            using var viewModel = CreateViewModel(repository);

            Assert.True(viewModel.ScrollDeskNotes(5));
            Assert.Equal(2, viewModel.FirstVisibleDeskNoteIndex);
            Assert.Equal(repository.Notes.Skip(2), VisibleNotes(viewModel));
            Assert.Equal(0, viewModel.DeskNotesAfterWindowCount);
            Assert.False(viewModel.ScrollDeskNotes(1));
        }

        [Fact]
        public void ScrollDeskNotes_KeepsDeckPreviewOnFirstNotes()
        {
            var repository = new FakeNotesRepository();

            AddPinnedNotes(repository, 10);

            using var viewModel = CreateViewModel(repository);

            viewModel.ScrollDeskNotes(2);

            Assert.Equal(
                repository.Notes.Take(DeskNoteWindow.MaxVisibleNotes),
                viewModel.DeckPreviewNotes.Cast<Note>());
        }

        [Fact]
        public void ShowMoreDeskNotesCommand_AdvancesByPageAndWrapsToStart()
        {
            var repository = new FakeNotesRepository();

            AddPinnedNotes(repository, 20);

            using var viewModel = CreateViewModel(repository);

            viewModel.ShowMoreDeskNotesCommand.Execute(null);
            Assert.Equal(8, viewModel.FirstVisibleDeskNoteIndex);

            viewModel.ShowMoreDeskNotesCommand.Execute(null);
            Assert.Equal(12, viewModel.FirstVisibleDeskNoteIndex);

            viewModel.ShowMoreDeskNotesCommand.Execute(null);
            Assert.Equal(0, viewModel.FirstVisibleDeskNoteIndex);
        }

        [Fact]
        public void SetExpanded_WhenOpeningFan_StartsFromFirstNote()
        {
            var repository = new FakeNotesRepository();

            AddPinnedNotes(repository, 12);

            using var viewModel = CreateViewModel(repository);

            viewModel.SetExpanded(true);
            viewModel.ScrollDeskNotes(3);
            viewModel.SetExpanded(false);
            viewModel.SetExpanded(true);

            Assert.Equal(0, viewModel.FirstVisibleDeskNoteIndex);
        }

        [Fact]
        public void SetExpanded_WhenAlreadyOpen_KeepsScrollPosition()
        {
            var repository = new FakeNotesRepository();

            AddPinnedNotes(repository, 12);

            using var viewModel = CreateViewModel(repository);

            viewModel.SetExpanded(true);
            viewModel.ScrollDeskNotes(3);
            viewModel.SetExpanded(true);

            Assert.Equal(3, viewModel.FirstVisibleDeskNoteIndex);
        }

        [Fact]
        public void NoteChanged_WhenScrolledNoteIsUnpinned_KeepsWindowFull()
        {
            var repository = new FakeNotesRepository();

            AddPinnedNotes(repository, 10);

            using var viewModel = CreateViewModel(repository);

            viewModel.ScrollDeskNotes(2);

            Note unpinned = repository.Notes[^1];
            unpinned.IsPinnedToDesk = false;

            repository.ReportNoteChanged(
                unpinned,
                nameof(Note.IsPinnedToDesk));

            Assert.Equal(1, viewModel.FirstVisibleDeskNoteIndex);
            Assert.Equal(DeskNoteWindow.MaxVisibleNotes, VisibleNotes(viewModel).Count);
            Assert.DoesNotContain(unpinned, VisibleNotes(viewModel));
            Assert.Equal(1, viewModel.HiddenDeskNotesCount);
        }

        [Fact]
        public void NotesCollectionChanged_WhenUnpinnedNoteIsAdded_KeepsWindow()
        {
            var repository = new FakeNotesRepository();

            AddPinnedNotes(repository, 10);

            using var viewModel = CreateViewModel(repository);

            viewModel.ScrollDeskNotes(2);

            repository.Notes.Insert(0, CreateNote("Solta", isPinned: false));

            Assert.Equal(2, viewModel.FirstVisibleDeskNoteIndex);
            Assert.Equal(
                repository.Notes.Skip(3),
                VisibleNotes(viewModel));
        }

        [Fact]
        public void ChangeNoteColorCommand_WhenNoteIsOpen_ChangesOpenedNoteColor()
        {
            var repository = new FakeNotesRepository();
            Note note = CreateNote("Fixada", isPinned: true);

            repository.Notes.Add(note);

            using var viewModel = CreateViewModel(repository);

            viewModel.OpenNote(note);

            string color = NotePalette.Colors[3];

            viewModel.ChangeNoteColorCommand.Execute(color);

            Assert.Equal(color, note.Color);
        }

        [Fact]
        public void ChangeNoteColorCommand_WhenNoNoteIsOpen_ChangesNothing()
        {
            var repository = new FakeNotesRepository();
            Note note = CreateNote("Fixada", isPinned: true);

            repository.Notes.Add(note);

            using var viewModel = CreateViewModel(repository);

            string originalColor = note.Color;

            viewModel.ChangeNoteColorCommand.Execute(NotePalette.Colors[3]);

            Assert.Equal(originalColor, note.Color);
        }

        private static void AddPinnedNotes(
            FakeNotesRepository repository,
            int count)
        {
            for (int i = 0; i < count; i++)
            {
                repository.Notes.Add(
                    CreateNote($"Fixada {i + 1}", isPinned: true));
            }
        }

        private static List<Note> VisibleNotes(DeskViewModel viewModel)
        {
            return viewModel.VisibleDeskNotes.Cast<Note>().ToList();
        }

        [Fact]
        public void IsAlwaysOnTop_FollowsSettingsAndNotifies()
        {
            var settings = new AppSettings();
            using DeskViewModel viewModel = CreateViewModel(
                new FakeNotesRepository(),
                settings: settings);

            var changes = new List<string?>();
            viewModel.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

            Assert.False(viewModel.IsAlwaysOnTop);

            settings.DeskAlwaysOnTop = true;

            Assert.True(viewModel.IsAlwaysOnTop);
            Assert.Contains(nameof(DeskViewModel.IsAlwaysOnTop), changes);
        }

        [Fact]
        public void Dispose_StopsFollowingSettings()
        {
            var settings = new AppSettings();
            DeskViewModel viewModel = CreateViewModel(
                new FakeNotesRepository(),
                settings: settings);

            var changes = new List<string?>();
            viewModel.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

            viewModel.Dispose();
            settings.DeskAlwaysOnTop = true;

            Assert.Empty(changes);
        }

        private static DeskViewModel CreateViewModel(
            FakeNotesRepository repository,
            RecordingDialogService? dialogs = null,
            AppSettings? settings = null)
        {
            return new DeskViewModel(
                repository,
                dialogs ?? new RecordingDialogService(),
                settings ?? new AppSettings());
        }

        private static Note CreateNote(string title, bool isPinned)
        {
            return new Note
            {
                Title = title,
                Content = string.Empty,
                IsPinnedToDesk = isPinned
            };
        }
    }
}
