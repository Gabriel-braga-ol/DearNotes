using System;
using System.ComponentModel;

namespace DearNotes.Models
{
    public class Note : INotifyPropertyChanged
    {
        private string title = string.Empty;
        private string content = string.Empty;
        private string color = NotePalette.DefaultColor;
        private bool isPinnedToDesk;
        private DateTimeOffset updatedAt;

        public Note()
        {
            Id = Guid.NewGuid();
            CreatedAt = DateTimeOffset.UtcNow;
            updatedAt = CreatedAt;
        }

        // Usado ao carregar o arquivo para preservar identidade e datas gravadas.
        public Note(
            Guid id,
            string title,
            string content,
            string color,
            bool isPinnedToDesk,
            DateTimeOffset createdAt,
            DateTimeOffset updatedAt)
        {
            Id = id;
            this.title = title;
            this.content = content;
            this.color = color;
            this.isPinnedToDesk = isPinnedToDesk;
            CreatedAt = createdAt;
            this.updatedAt = updatedAt;
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        public Guid Id { get; }

        public DateTimeOffset CreatedAt { get; }

        public DateTimeOffset UpdatedAt => updatedAt;

        public string Color
        {
            get => color;
            set
            {
                if (color == value) return;

                color = value;
                Touch();
                Notify(nameof(Color));
            }
        }

        public bool IsPinnedToDesk
        {
            get => isPinnedToDesk;
            set
            {
                if (isPinnedToDesk == value) return;

                isPinnedToDesk = value;
                Touch();
                Notify(nameof(IsPinnedToDesk));
            }
        }

        public string Title
        {
            get => title;
            set
            {
                if (title == value) return;

                title = value;
                Touch();
                Notify(nameof(Title));
            }
        }

        public string Content
        {
            get => content;
            set
            {
                if (content == value) return;

                content = value;
                Touch();
                Notify(nameof(Content));
            }
        }

        // Cópia imutável para gravação em segundo plano.
        public Note CreateSnapshot()
        {
            return new Note(
                Id,
                title,
                content,
                color,
                isPinnedToDesk,
                CreatedAt,
                updatedAt);
        }

        /// <summary>
        /// Recebe o conteúdo de outra versão da mesma nota, com a data dela. O
        /// objeto continua o mesmo, pois as janelas o compartilham por referência.
        /// </summary>
        public void RestoreFrom(Note version)
        {
            ArgumentNullException.ThrowIfNull(version);

            title = version.title;
            content = version.content;
            color = version.color;
            isPinnedToDesk = version.isPinnedToDesk;
            updatedAt = version.updatedAt;

            Notify(nameof(UpdatedAt));
            Notify(nameof(Title));
            Notify(nameof(Content));
            Notify(nameof(Color));
            Notify(nameof(IsPinnedToDesk));
        }

        private void Touch()
        {
            updatedAt = DateTimeOffset.UtcNow;

            // As prévias exibem a data de atualização, que muda junto com o conteúdo.
            Notify(nameof(UpdatedAt));
        }

        private void Notify(string propertyName)
        {
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(propertyName));
        }
    }
}
