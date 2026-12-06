using System.Windows;
using System.Windows.Threading;
using Cadran.Services;
using Cadran.ViewModels;

namespace Cadran;

public partial class App : Application
{
    private MainViewModel _mainViewModel = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Filet de sécurité : une exception non prévue ne doit jamais fermer
        // l'application ni faire perdre le travail en cours.
        DispatcherUnhandledException += (_, args) =>
        {
            MessageBox.Show(
                $"Une erreur inattendue est survenue et a été ignorée :\n\n{args.Exception.Message}",
                "Cadran", MessageBoxButton.OK, MessageBoxImage.Warning);
            args.Handled = true;
        };

        var persistence = new JsonPersistenceService();
        var repo = new TaskRepository();

        var store = persistence.Charger();
        repo.ChargerDepuis(store.Taches);

        var routines = new RoutineRepository();
        routines.ChargerDepuis(store.Routines);

        var undo = new UndoManager();
        _mainViewModel = new MainViewModel(repo, routines, undo, persistence);

        var mainWindow = new MainWindow { DataContext = _mainViewModel };
        mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        // Sauvegarde synchrone finale pour ne pas perdre la dernière rafale débouncée.
        _mainViewModel?.SauvegarderImmediatement();
        base.OnExit(e);
    }
}
