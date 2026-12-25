using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Data;
using System.Windows.Input;
using DearNotes.Models;
using DearNotes.Services;

namespace DearNotes.ViewModels
{
    public sealed class MainViewModel : INotifyPropertyChanged, IDisposable
    {
        private readonly INotesRepository repository;

        private readonly IDialogService dialogService;

        private readonly RelayCommand toggleDeskPinCommand;

        private readonly RelayCommand deleteNoteCommand;

        private readonly ListCollectionView filteredNotes;

        private Note? selectedNote;

        // A nota em edição não sai da lista enquanto o texto muda; ela é
        // reavaliada pela busca quando deixa de ser a nota selecionada.
        private Note? noteKeptVisible;

        private string searchText = string.Empty;
        private bool showOnlyDesk;

        public ObservableCollection<Note> Notes => repository.Notes;

        public string? LoadWarningMessage =>
            repository.LoadWarningMessage;

        public ICollectionView FilteredNotes => filteredNotes;

        public int VisibleNoteCount =>
            FilteredNotes.Cast<Note>().Count();

        public ICommand CreateNoteCommand { get; }

        public ICommand OpenSettingsCommand { get; }

        public ICommand ToggleDeskPinCommand => toggleDeskPinCommand;

        public ICommand DeleteNoteCommand => deleteNoteCommand;

        public IReadOnlyList<string> NoteColors { get; } = NotePalette.Colors;

        public ICommand ChangeNoteColorCommand { get; }

        public event PropertyChangedEventHandler? PropertyChanged;

        // A View usa este evento para rolar até a nota e devolver o foco ao título.
        public event Action<Note>? NoteCreated;

        // A View abre a janela de Configurações; o ViewModel não conhece janelas.
        public event Action? SettingsRequested;

        public MainViewModel(
            INotesRepository repository,
            IDialogService dialogService)
        {
            this.repository = repository;
            this.dialogService = dialogService;

            filteredNotes = new ListCollectionView(Notes)
            {
                Filter = MatchesSearch
            };

            CreateNoteCommand = new RelayCommand(CreateNote);
            OpenSettingsCommand = new RelayCommand(RequestSettings);
            toggleDeskPinCommand = new RelayCommand(
                ToggleDeskPin,
                () => SelectedNote is not null);
            deleteNoteCommand = new RelayCommand(
                DeleteSelectedNote,
                () => SelectedNote is not null);
            ChangeNoteColorCommand = new RelayCommand<string>(ChangeNoteColor);

            repository.SaveFailed += OnSaveFailed;
            Notes.CollectionChanged += OnNotesCollectionChanged;
            SubscribeToNotes(Notes);

            SelectedNote = Notes.FirstOrDefault();
        }

        public Note? SelectedNote
        {
            get => selectedNote;
            set => SetSelectedNote(value);
        }

        public string SearchText
        {
            get => searchText;
            set
            {
                if (searchText == value) return;

                searchText = value;
                ApplySearchToAllNotes();

                Notify(nameof(SearchText));
            }
        }

        public bool ShowOnlyDesk
        {
            get => showOnlyDesk;
            set
            {
                if (showOnlyDesk == value) return;

                showOnlyDesk = value;
                Notify(nameof(ShowOnlyDesk));

                RefreshFilter();
                EnsureSelectionIsVisible();
            }
        }

        public void DeleteSelectedNote()
        {
            if (SelectedNote is null) return;

            string target = string.IsNullOrWhiteSpace(SelectedNote.Title)
                ? "esta nota"
                : $"a nota \"{SelectedNote.Title}\"";

            bool confirmed = dialogService.Confirm(
                $"Excluir {target}?\n\n" +
                "Esta ação não pode ser desfeita.",
                "Excluir nota");

            if (!confirmed) return;

            Note noteToDelete = SelectedNote;

            var visibleNotes = FilteredNotes.Cast<Note>().ToList();
            int index = visibleNotes.IndexOf(noteToDelete);

            SetSelectedNote(null, savePreviousNote: false);

            repository.RemoveNote(noteToDelete);

            visibleNotes = FilteredNotes.Cast<Note>().ToList();

            if (visibleNotes.Count > 0)
            {
                int newIndex = Math.Clamp(
                    index, 0, visibleNotes.Count - 1);

                SetSelectedNote(
                    visibleNotes[newIndex],
                    savePreviousNote: false);
            }

            repository.SavePendingChanges();
        }

        public void SaveCurrentNote()
        {
            repository.SavePendingChanges();
        }

        public async Task<bool> ConfirmCloseAsync()
        {
            bool saved = await repository.FlushAsync();

            if (saved) return true;

            return dialogService.Confirm(
                "Não foi possível salvar as notas.\n\n" +
                "Deseja fechar mesmo assim? " +
                "As alterações não gravadas serão perdidas.",
                "Falha ao salvar");
        }

        public void ShowLoadWarningIfAny()
        {
            if (LoadWarningMessage is null) return;

            dialogService.ShowWarning(LoadWarningMessage, "DearNotes");
        }

        public void Dispose()
        {
            repository.SaveFailed -= OnSaveFailed;
            Notes.CollectionChanged -= OnNotesCollectionChanged;
            UnsubscribeFromNotes(Notes);
            repository.StopAutoSave();
        }

        private void CreateNote()
        {
            // A nota nova nasce sem fixação; limpar os filtros garante que ela apareça.
            ShowOnlyDesk = false;
            SearchText = string.Empty;

            Note note = repository.CreateNote();

            SetSelectedNote(note, savePreviousNote: false);
            repository.SavePendingChanges();

            NoteCreated?.Invoke(note);
        }

        private void RequestSettings()
        {
            SettingsRequested?.Invoke();
        }

        private void ToggleDeskPin()
        {
            if (SelectedNote is null) return;

            SelectedNote.IsPinnedToDesk =
                !SelectedNote.IsPinnedToDesk;

            repository.SavePendingChanges();

            RefreshFilter();
            EnsureSelectionIsVisible();
        }

        private void ChangeNoteColor(string color)
        {
            if (SelectedNote is null || !NotePalette.Contains(color)) return;

            SelectedNote.Color = color;
        }

        private void SetSelectedNote(
            Note? value,
            bool savePreviousNote = true)
        {
            if (selectedNote == value) return;

            if (savePreviousNote &&
                selectedNote is not null &&
                Notes.Contains(selectedNote))
            {
                repository.SavePendingChanges();
            }

            Note? previouslyKeptNote = noteKeptVisible;

            selectedNote = value;
            noteKeptVisible = value;

            if (previouslyKeptNote is not null)
            {
                ReevaluateFilter(previouslyKeptNote);
            }

            toggleDeskPinCommand.RaiseCanExecuteChanged();
            deleteNoteCommand.RaiseCanExecuteChanged();

            Notify(nameof(SelectedNote));
        }

        private void RefreshFilter()
        {
            FilteredNotes.Refresh();
            Notify(nameof(VisibleNoteCount));
        }

        private void ApplySearchToAllNotes()
        {
            // Uma busca nova vale também para a nota em edição.
            noteKeptVisible = null;

            RefreshFilter();
            EnsureSelectionIsVisible();

            noteKeptVisible = selectedNote;
        }

        private void ReevaluateFilter(Note note)
        {
            if (!Notes.Contains(note)) return;

            // EditItem/CommitEdit reavalia o filtro só desta nota; Refresh
            // recriaria a lista inteira e perderia a rolagem.
            filteredNotes.EditItem(note);
            filteredNotes.CommitEdit();

            Notify(nameof(VisibleNoteCount));
        }

        private void EnsureSelectionIsVisible()
        {
            if (SelectedNote is not null &&
                FilteredNotes.Contains(SelectedNote))
            {
                return;
            }

            SetSelectedNote(
                FilteredNotes.Cast<Note>().FirstOrDefault());
        }

        private bool MatchesSearch(object item)
        {
            if (item is not Note note) return false;

            if (showOnlyDesk && !note.IsPinnedToDesk) return false;

            string query = searchText.Trim();

            if (query.Length == 0 || note == noteKeptVisible) return true;

            return note.Title.Contains(
                       query, StringComparison.OrdinalIgnoreCase)
                   || note.Content.Contains(
                       query, StringComparison.OrdinalIgnoreCase);
        }

        private void OnNotesCollectionChanged(
            object? sender,
            NotifyCollectionChangedEventArgs e)
        {
            if (e.OldItems is not null)
            {
                UnsubscribeFromNotes(e.OldItems.OfType<Note>());
            }

            if (e.NewItems is not null)
            {
                SubscribeToNotes(e.NewItems.OfType<Note>());
            }

            Notify(nameof(VisibleNoteCount));
        }

        private void SubscribeToNotes(IEnumerable<Note> notes)
        {
            foreach (Note note in notes)
            {
                note.PropertyChanged += OnNotePropertyChanged;
            }
        }

        private void UnsubscribeFromNotes(IEnumerable<Note> notes)
        {
            foreach (Note note in notes)
            {
                note.PropertyChanged -= OnNotePropertyChanged;
            }
        }

        // Notas alteradas fora da seleção (no Desk ou por um backup) entram e
        // saem da busca e do filtro na hora; a nota selecionada espera a troca de seleção.
        private void OnNotePropertyChanged(
            object? sender,
            PropertyChangedEventArgs e)
        {
            if (sender is not Note note || note == noteKeptVisible) return;

            if (e.PropertyName == nameof(Note.IsPinnedToDesk))
            {
                if (showOnlyDesk) ReevaluateFilter(note);

                return;
            }

            if (e.PropertyName is not (nameof(Note.Title) or nameof(Note.Content))) return;

            if (searchText.Trim().Length == 0) return;

            ReevaluateFilter(note);
        }

        private void OnSaveFailed(string message)
        {
            dialogService.ShowWarning(message, "Falha ao salvar");
        }

        private void Notify(string propertyName)
        {
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(propertyName));
        }
    }
}
