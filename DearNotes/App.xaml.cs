using System;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using DearNotes.Models;
using DearNotes.Services;
using DearNotes.ViewModels;
using DearNotes.Views;

namespace DearNotes
{
    public partial class App : Application, IDisposable
    {
        private const string SingleInstanceMutexName =
            @"Local\DearNotes.SingleInstance";

        private NotesRepository? notesRepository;

        private NoteFontThemeService? noteFontThemeService;

        private UpdateViewModel? updateViewModel;

        private bool isWindowsSessionEnding;

        private Mutex? singleInstanceMutex;

        private readonly MessageBoxDialogService dialogService = new();

        private void Application_Startup(
            object sender,
            StartupEventArgs e)
        {
            DispatcherUnhandledException += OnDispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += OnAppDomainUnhandledException;
            TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;

            if (!TryAcquireSingleInstance())
            {
                dialogService.ShowInformation(
                    "O DearNotes já está aberto.\n\n" +
                    "Feche a outra janela antes de iniciar uma nova instância.",
                    "DearNotes");

                Shutdown();
                return;
            }

            if (!StorageMigration.TryMigrateIfNeeded(out string? migrationError))
            {
                dialogService.ShowError(
                    migrationError ?? "Não foi possível migrar as notas.",
                    "DearNotes");

                Shutdown(1);
                return;
            }

            var settingsStore = new SettingsStore(
                AppPaths.SettingsFilePath,
                AppLogger.LogWarning);

            AppSettings settings = settingsStore.Load();

            // As fontes escolhidas valem antes de a primeira janela ser criada.
            noteFontThemeService = new NoteFontThemeService(Resources, settings);
            noteFontThemeService.ApplyAll();

            MainViewModel viewModel;
            DeskViewModel deskViewModel;

            try
            {
                var noteEncryption = new AesGcmNoteEncryption(
                    new DpapiKeyProvider(AppPaths.NotesKeyFilePath));

                var noteStore = new NoteStorage(noteEncryption);

                var noteAutoSaver = new NotesAutoSaver(noteStore);

                Dispatcher dispatcher = Dispatcher.CurrentDispatcher;

                notesRepository = new NotesRepository(
                    noteStore,
                    noteAutoSaver,
                    action => PostToDispatcher(dispatcher, action));

                viewModel = new MainViewModel(notesRepository, dialogService);
                deskViewModel = new DeskViewModel(
                    notesRepository,
                    dialogService,
                    settings);
            }
            catch (Exception ex) when (
                ex is IOException ||
                ex is UnauthorizedAccessException ||
                ex is CryptographicException)
            {
                AppLogger.LogError("Falha ao carregar as notas", ex);

                dialogService.ShowError(
                    "Não foi possível carregar ou descriptografar as notas.\n\n" +
                    "O aplicativo será encerrado sem salvar alterações.\n\n" +
                    "Detalhes: " + ex.Message,
                    "DearNotes");

                Shutdown();
                return;
            }

            var windowFrameService = new WindowFrameService();

            var backupViewModel = new BackupViewModel(
                notesRepository,
                new NotesBackupStore(),
                new BackupDialogService(),
                dialogService,
                AppLogger.LogError);

            var settingsViewModel = new SettingsViewModel(
                settings,
                settingsStore,
                backupViewModel);

            updateViewModel = new UpdateViewModel(
                new VelopackAppUpdater(),
                AppLogger.LogError);

            MainWindow window = new MainWindow(
                viewModel,
                settingsViewModel,
                updateViewModel,
                windowFrameService);

            window.Show();

            var screenService = new DeskScreenService();
            var deskPositionStore = new DeskPositionStore();

            DeskWindow deskWindow = new DeskWindow(
                deskViewModel,
                screenService,
                deskPositionStore);
            deskWindow.Closed += (_, _) => deskViewModel.Dispose();
            deskWindow.Show();

            window.Closed += (_, _) => deskWindow.Close();

            _ = updateViewModel.DownloadLatestAsync();
        }

        private bool TryAcquireSingleInstance()
        {
            try
            {
                singleInstanceMutex = new Mutex(
                    initiallyOwned: false,
                    name: SingleInstanceMutexName);

                bool acquired = singleInstanceMutex.WaitOne(
                    TimeSpan.Zero);

                if (acquired) return true;

                singleInstanceMutex.Dispose();
                singleInstanceMutex = null;

                return false;
            }
            catch (AbandonedMutexException exception)
            {
                // A instância anterior terminou sem liberar o Mutex; a posse passa para esta.
                AppLogger.LogWarning(
                    "Mutex abandonado por uma instância anterior: " +
                    exception.Message);

                return true;
            }
            catch (UnauthorizedAccessException exception)
            {
                // Sem acesso ao Mutex, o aplicativo segue sem a proteção em vez de ficar inutilizável.
                AppLogger.LogError(
                    "Falha ao verificar a instância única",
                    exception);

                singleInstanceMutex?.Dispose();
                singleInstanceMutex = null;

                return true;
            }
        }

        private void OnDispatcherUnhandledException(
            object sender,
            DispatcherUnhandledExceptionEventArgs e)
        {
            AppLogger.LogError(
                "Exceção não tratada na interface",
                e.Exception);

            bool notesSaved = TrySavePendingNotes();

            dialogService.ShowError(
                "Ocorreu um erro inesperado e o aplicativo será encerrado.\n\n" +
                (notesSaved
                    ? "As notas foram salvas."
                    : "Não foi possível salvar as notas.") +
                "\n\nDetalhes em: " + AppPaths.LogFilePath,
                "DearNotes");

            e.Handled = true;
            Shutdown(1);
        }

        private void OnAppDomainUnhandledException(
            object sender,
            UnhandledExceptionEventArgs e)
        {
            if (e.ExceptionObject is Exception exception)
            {
                AppLogger.LogError(
                    "Exceção não tratada fora da interface",
                    exception);
                return;
            }

            AppLogger.LogWarning(
                "Uma exceção não tratada fora da interface foi encerrada sem detalhes.");
        }

        private void OnUnobservedTaskException(
            object? sender,
            UnobservedTaskExceptionEventArgs e)
        {
            AppLogger.LogError(
                "Exceção não observada em tarefa",
                e.Exception);

            e.SetObserved();
        }

        private bool TrySavePendingNotes()
        {
            if (notesRepository is null) return true;

            bool saved = notesRepository.TrySaveNotes(
                out string? errorMessage);

            if (!saved && errorMessage is not null)
            {
                AppLogger.LogWarning(errorMessage);
            }

            return saved;
        }

        private static void PostToDispatcher(
            Dispatcher dispatcher,
            Action action)
        {
            if (dispatcher.HasShutdownStarted ||
                dispatcher.HasShutdownFinished)
            {
                return;
            }

            dispatcher.BeginInvoke(action);
        }

        protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
        {
            isWindowsSessionEnding = true;

            base.OnSessionEnding(e);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            DispatcherUnhandledException -= OnDispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException -= OnAppDomainUnhandledException;
            TaskScheduler.UnobservedTaskException -= OnUnobservedTaskException;

            Dispose();

            // O Windows poderia encerrar o atualizador no meio da troca dos arquivos.
            if (!isWindowsSessionEnding) updateViewModel?.ApplyOnExit();

            base.OnExit(e);
        }

        public void Dispose()
        {
            notesRepository?.Dispose();
            notesRepository = null;

            noteFontThemeService?.Dispose();
            noteFontThemeService = null;

            if (singleInstanceMutex is not null)
            {
                singleInstanceMutex.ReleaseMutex();
                singleInstanceMutex.Dispose();
                singleInstanceMutex = null;
            }

            GC.SuppressFinalize(this);
        }
    }
}
