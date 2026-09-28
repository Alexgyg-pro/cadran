using System.Windows;
using Cadran.Services;
using Cadran.ViewModels;

namespace Cadran;

public partial class App : Application
{
    private MainViewModel _mainViewModel = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var persistence = new JsonPersistenceService();
        var repo = new TaskRepository();

        var store = persistence.Charger();
        repo.ChargerDepuis(store.Taches);

        var undo = new UndoManager();
        _mainViewModel = new MainViewModel(repo, undo, persistence);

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
