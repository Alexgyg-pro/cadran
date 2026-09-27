using System.Windows;
using System.Windows.Threading;
using Cadran.Services;
using Cadran.ViewModels;

namespace Cadran;

public partial class App : Application
{
    private IPersistenceService _persistence = null!;
    private ITaskRepository _repo = null!;
    private DispatcherTimer _minuteurSauvegarde = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _persistence = new JsonPersistenceService();
        _repo = new TaskRepository();

        var store = _persistence.Charger();
        _repo.ChargerDepuis(store.Taches);

        // Sauvegarde automatique débouncée : chaque mutation relance un minuteur de
        // 500 ms ; seule la dernière rafale déclenche réellement l'écriture disque.
        _minuteurSauvegarde = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _minuteurSauvegarde.Tick += (_, _) =>
        {
            _minuteurSauvegarde.Stop();
            _persistence.Sauvegarder(new PersistedStore { Version = 1, Taches = _repo.Taches.ToList() });
        };
        _repo.Changed += () =>
        {
            _minuteurSauvegarde.Stop();
            _minuteurSauvegarde.Start();
        };

        var undo = new UndoManager();
        var mainViewModel = new MainViewModel(_repo, undo);

        var mainWindow = new MainWindow { DataContext = mainViewModel };
        mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        // Sauvegarde synchrone finale pour ne pas perdre la dernière rafale débouncée.
        _minuteurSauvegarde?.Stop();
        _persistence?.Sauvegarder(new PersistedStore { Version = 1, Taches = _repo.Taches.ToList() });
        base.OnExit(e);
    }
}
