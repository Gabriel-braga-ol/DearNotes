using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Windows.Data;
using System.Windows.Input;
using DearNotes.Models;
using DearNotes.Services;

namespace DearNotes.ViewModels
{
    public sealed class DeskViewModel : INotifyPropertyChanged, IDisposable
    {
        private readonly INotesRepository repository;

        private readonly IDialogService dialogService;

        private readonly AppSettings settings;

        // Os filtros das janelas do leque e do baralho consultam estes
        // conjuntos de referências; as notas continuam vindo do repositório.
        private HashSet<Note> visibleNotes = new();
        private HashSet<Note> previewNotes = new();

        private Note? openedNote;
        private bool isExpanded;
        private bool isOnRight = true;
        private int firstVisibleIndex;
        private int pinnedCount;

        public ObservableCollection<Note> Notes => repository.Notes;

        /// <summary>
        /// Todas as notas fixadas no Desk.
        /// </summary>
        public ICollectionView DeskNotes { get; }

        /// <summary>
        /// Notas fixadas que o leque mostra agora, a partir da posição rolada.
        /// </summary>
        public ICollectionView VisibleDeskNotes { get; }

        /// <summary>
        /// Primeiras notas fixadas, representadas pelas pílulas do baralho.
        /// </summary>
        public ICollectionView DeckPreviewNotes { get; }

        public IReadOnlyList<string> NoteColors { get; } = NotePalette.Colors;

        public Note? OpenedNote => openedNote;
        public bool IsExpanded => isExpanded;
        public bool IsOnRight => isOnRight;

        /// <summary>
        /// Mantém o Desk e o editor aberto por ele acima das outras janelas.
        /// </summary>
        public bool IsAlwaysOnTop => settings.DeskAlwaysOnTop;

        public int FirstVisibleDeskNoteIndex => firstVisibleIndex;

        /// <summary>
        /// Notas fixadas que não cabem no leque de uma vez.
        /// </summary>
        public int HiddenDeskNotesCount =>
            DeskNoteWindow.CountHiddenNotes(pinnedCount);

        public bool HasHiddenDeskNotes => HiddenDeskNotesCount > 0;

        /// <summary>
        /// Notas fixadas depois da última carta visível do leque.
        /// </summary>
        public int DeskNotesAfterWindowCount =>
            DeskNoteWindow.CountNotesAfter(firstVisibleIndex, pinnedCount);

        public ICommand CloseOpenedNoteCommand { get; }

        public ICommand CreateNoteCommand { get; }

        public ICommand ChangeNoteColorCommand { get; }

        public ICommand ShowMoreDeskNotesCommand { get; }

        public event PropertyChangedEventHandler? PropertyChanged;

        public DeskViewModel(
            INotesRepository repository,
            IDialogService dialogService,
            AppSettings settings)
        {
            this.repository = repository;
            this.dialogService = dialogService;
            this.settings = settings;

            UpdateWindowSets();

            DeskNotes = new ListCollectionView(Notes)
            {
                Filter = item => item is Note note && note.IsPinnedToDesk
            };

            VisibleDeskNotes = new ListCollectionView(Notes)
            {
                Filter = item => item is Note note && visibleNotes.Contains(note)
            };

            DeckPreviewNotes = new ListCollectionView(Notes)
            {
                Filter = item => item is Note note && previewNotes.Contains(note)
            };

            CloseOpenedNoteCommand = new RelayCommand(CloseNote);
            CreateNoteCommand = new RelayCommand(CreateNote);
            ChangeNoteColorCommand = new RelayCommand<string>(ChangeNoteColor);
            ShowMoreDeskNotesCommand = new RelayCommand(ShowMoreDeskNotes);

            repository.NoteChanged += OnNoteChanged;
            Notes.CollectionChanged += OnNotesCollectionChanged;
            settings.PropertyChanged += OnSettingsChanged;
        }

        public void OpenNote(Note note)
        {
            if (!Notes.Contains(note) || !note.IsPinnedToDesk) return;

            UpdateState(note, expanded: true);
        }

        public void SetExpanded(bool expanded)
        {
            bool expanding = expanded && !isExpanded && !DeskNotes.IsEmpty;

            // Cada abertura do leque começa pelas primeiras notas, as mesmas
            // que as pílulas do baralho representam.
            if (expanding) ScrollDeskNotesTo(0);

            UpdateState(openedNote, expanded && !DeskNotes.IsEmpty);
        }

        public void CloseNote()
        {
            UpdateState(null, isExpanded);
        }

        public void SetSide(bool onRight)
        {
            if (isOnRight == onRight) return;

            isOnRight = onRight;
            Notify(nameof(IsOnRight));
        }

        /// <summary>
        /// Rola o leque pelo número de cartas indicado.
        /// </summary>
        /// <returns>Se a janela de notas visíveis mudou.</returns>
        public bool ScrollDeskNotes(int delta)
        {
            return ScrollDeskNotesTo(firstVisibleIndex + delta);
        }

        /// <summary>
        /// Faz o leque começar pela nota fixada no índice indicado, ajustado
        /// para que a janela continue cheia.
        /// </summary>
        /// <returns>Se a janela de notas visíveis mudou.</returns>
        public bool ScrollDeskNotesTo(int firstIndex)
        {
            int clampedIndex = DeskNoteWindow.ClampFirstIndex(firstIndex, pinnedCount);

            if (clampedIndex == firstVisibleIndex) return false;

            firstVisibleIndex = clampedIndex;

            RefreshWindow();

            return true;
        }

        private void ShowMoreDeskNotes()
        {
            ScrollDeskNotesTo(DeskNoteWindow.ComputeNextPageFirstIndex(
                firstVisibleIndex,
                pinnedCount));
        }

        private void CreateNote()
        {
            Note note = repository.CreateNote();

            note.IsPinnedToDesk = true;

            repository.SavePendingChanges();

            RefreshPinnedNotes();
            ScrollToShow(note);

            UpdateState(note, expanded: true);
        }

        private void ScrollToShow(Note note)
        {
            int pinnedIndex = PinnedNotes().IndexOf(note);

            if (pinnedIndex < 0 ||
                DeskNoteWindow.IsVisible(pinnedIndex, firstVisibleIndex, pinnedCount))
            {
                return;
            }

            int firstIndex = pinnedIndex < firstVisibleIndex
                ? pinnedIndex
                : pinnedIndex - DeskNoteWindow.MaxVisibleNotes + 1;

            ScrollDeskNotesTo(firstIndex);
        }

        private void ChangeNoteColor(string color)
        {
            if (openedNote is null || !NotePalette.Contains(color)) return;

            openedNote.Color = color;
        }

        private void UpdateState(Note? note, bool expanded)
        {
            bool noteChanged = !ReferenceEquals(openedNote, note);
            bool expandedChanged = isExpanded != expanded;

            // Atualiza os dois estados de notificar a interface.
            openedNote = note;
            isExpanded = expanded;

            if (noteChanged) Notify(nameof(OpenedNote));

            if (expandedChanged) Notify(nameof(IsExpanded));
        }

        private void OnNoteChanged(
            Note note,
            string? propertyName)
        {
            if (string.IsNullOrEmpty(propertyName) ||
                propertyName == nameof(Note.IsPinnedToDesk))
            {
                RefreshPinnedNotes();
                ValidateState();
            }
        }

        private void OnNotesCollectionChanged(
            object? sender,
            NotifyCollectionChangedEventArgs e)
        {
            RefreshWindow();
            ValidateState();
        }

        private void RefreshPinnedNotes()
        {
            DeskNotes.Refresh();
            RefreshWindow();
        }

        /// <summary>
        /// Recalcula as notas do leque e do baralho e só renova as vistas cujo
        /// conteúdo mudou, para não recriar as cartas a cada nota nova solta.
        /// </summary>
        private void RefreshWindow()
        {
            int previousAfterCount = DeskNotesAfterWindowCount;
            int previousHiddenCount = HiddenDeskNotesCount;
            int previousFirstIndex = firstVisibleIndex;

            (bool visibleChanged, bool previewChanged) = UpdateWindowSets();

            if (visibleChanged) VisibleDeskNotes.Refresh();

            if (previewChanged) DeckPreviewNotes.Refresh();

            NotifyWindowCounts(previousFirstIndex, previousAfterCount, previousHiddenCount);
        }

        private (bool VisibleChanged, bool PreviewChanged) UpdateWindowSets()
        {
            List<Note> pinnedNotes = PinnedNotes();

            pinnedCount = pinnedNotes.Count;
            firstVisibleIndex = DeskNoteWindow.ClampFirstIndex(firstVisibleIndex, pinnedCount);

            var nextVisibleNotes = pinnedNotes
                .Skip(firstVisibleIndex)
                .Take(DeskNoteWindow.MaxVisibleNotes)
                .ToHashSet();

            var nextPreviewNotes = pinnedNotes
                .Take(DeskNoteWindow.MaxVisibleNotes)
                .ToHashSet();

            bool visibleChanged = !visibleNotes.SetEquals(nextVisibleNotes);
            bool previewChanged = !previewNotes.SetEquals(nextPreviewNotes);

            visibleNotes = nextVisibleNotes;
            previewNotes = nextPreviewNotes;

            return (visibleChanged, previewChanged);
        }

        private List<Note> PinnedNotes()
        {
            return Notes.Where(note => note.IsPinnedToDesk).ToList();
        }

        private void NotifyWindowCounts(
            int previousFirstIndex,
            int previousAfterCount,
            int previousHiddenCount)
        {
            if (previousFirstIndex != firstVisibleIndex)
            {
                Notify(nameof(FirstVisibleDeskNoteIndex));
            }

            if (previousAfterCount != DeskNotesAfterWindowCount)
            {
                Notify(nameof(DeskNotesAfterWindowCount));
            }

            if (previousHiddenCount != HiddenDeskNotesCount)
            {
                Notify(nameof(HiddenDeskNotesCount));
                Notify(nameof(HasHiddenDeskNotes));
            }
        }

        private void ValidateState()
        {
            bool openedNoteIsGone =
                openedNote is not null &&
                (!Notes.Contains(openedNote) ||
                 !openedNote.IsPinnedToDesk);

            if (openedNoteIsGone)
            {
                CloseNote();
            }

            if (DeskNotes.IsEmpty)
            {
                SetExpanded(false);
            }
        }

        private void OnSettingsChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(AppSettings.DeskAlwaysOnTop))
            {
                Notify(nameof(IsAlwaysOnTop));
            }
        }

        private void Notify(string propertyName)
        {
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(propertyName));
        }

        public void Dispose()
        {
            repository.NoteChanged -= OnNoteChanged;
            Notes.CollectionChanged -= OnNotesCollectionChanged;
            settings.PropertyChanged -= OnSettingsChanged;
        }
    }
}
