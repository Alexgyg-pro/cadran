using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Cadran.Models;
using Cadran.Services;
using Cadran.Views;

namespace Cadran.ViewModels;

public class MainViewModel : ObservableObject
{
    private readonly ITaskRepository _repo;
    private readonly IRoutineRepository _routines;
    private readonly UndoManager _undo;
    private readonly IPersistenceService _persistence;
    private readonly DispatcherTimer _minuteurSauvegarde;
    private bool _estEnregistre = true;

    public MainViewModel(ITaskRepository repo, IRoutineRepository routines, UndoManager undo, IPersistenceService persistence)
    {
        _repo = repo;
        _routines = routines;
        _undo = undo;
        _persistence = persistence;

        // Sauvegarde automatique débouncée : chaque mutation relance ce minuteur ;
        // seule la dernière rafale (ex. drag & drop) déclenche réellement l'écriture disque.
        _minuteurSauvegarde = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _minuteurSauvegarde.Tick += (_, _) =>
        {
            _minuteurSauvegarde.Stop();
            Sauvegarder();
        };

        CelluleUrgentImportant = new QuadrantCellViewModel { Titre = "Urgent + Important", Quadrant = Quadrant.UrgentImportant };
        CelluleNonUrgentImportant = new QuadrantCellViewModel { Titre = "Non urgent + Important", Quadrant = Quadrant.NonUrgentImportant };
        CelluleUrgentNonImportant = new QuadrantCellViewModel { Titre = "Urgent + Non important", Quadrant = Quadrant.UrgentNonImportant };
        CelluleNonUrgentNonImportant = new QuadrantCellViewModel { Titre = "Non urgent + Non important", Quadrant = Quadrant.NonUrgentNonImportant };

        foreach (var cellule in new[] { CelluleUrgentImportant, CelluleNonUrgentImportant, CelluleUrgentNonImportant, CelluleNonUrgentNonImportant })
        {
            var quadrantCellule = cellule.Quadrant;
            cellule.ReclassifierCommand = new RelayCommand<Guid?>(id =>
            {
                if (id is Guid g)
                {
                    Reclassifier(g, quadrantCellule);
                }
            });
        }

        // Le "+" crée une tâche ou une routine selon la vue affichée.
        AjouterCommand = new RelayCommand(() =>
        {
            if (EstVueRoutines)
            {
                NouvelleRoutine();
            }
            else
            {
                DemarrerEditionDe(_repo.AjouterTacheRacine("Nouvelle tâche").Id);
            }
        });
        BasculerVueCommand = new RelayCommand(() => EstVueRoutines = !EstVueRoutines);
        OuvrirArchiveCommand = new RelayCommand(() =>
            new ArchiveWindow { DataContext = this, Owner = Application.Current.MainWindow }.Show());
        ViderArchiveCommand = new RelayCommand(ViderArchive);
        AnnulerCommand = new RelayCommand(Annuler);
        RetablirCommand = new RelayCommand(Retablir);

        _repo.Changed += OnRepoChanged;
        _routines.Changed += OnRepoChanged;
        Rafraichir();
    }

    public ObservableCollection<TaskNodeViewModel> TachesAFaire { get; } = new();
    public ObservableCollection<TaskNodeViewModel> TachesFaites { get; } = new();
    public ObservableCollection<ElementArchiveViewModel> TachesArchivees { get; } = new();
    public ObservableCollection<RoutineViewModel> Routines { get; } = new();

    public QuadrantCellViewModel CelluleUrgentImportant { get; }
    public QuadrantCellViewModel CelluleNonUrgentImportant { get; }
    public QuadrantCellViewModel CelluleUrgentNonImportant { get; }
    public QuadrantCellViewModel CelluleNonUrgentNonImportant { get; }

    public ICommand AjouterCommand { get; }
    public ICommand BasculerVueCommand { get; }
    public ICommand OuvrirArchiveCommand { get; }
    public ICommand ViderArchiveCommand { get; }
    public ICommand AnnulerCommand { get; }
    public ICommand RetablirCommand { get; }

    private bool _estVueRoutines;

    /// <summary>Colonne de droite : ToDoList (À faire / Fait) ou Routines. Non persisté :
    /// l'application redémarre toujours sur la ToDoList.</summary>
    public bool EstVueRoutines
    {
        get => _estVueRoutines;
        private set
        {
            if (SetProperty(ref _estVueRoutines, value))
            {
                OnPropertyChanged(nameof(TitreVue));
                OnPropertyChanged(nameof(TexteBascule));
                OnPropertyChanged(nameof(TexteAideAjout));
            }
        }
    }

    public string TitreVue => EstVueRoutines ? "Routines" : "À faire";
    public string TexteBascule => EstVueRoutines ? "Afficher À faire" : "Afficher Routines";
    public string TexteAideAjout => EstVueRoutines ? "Ajouter une routine" : "Ajouter une tâche";

    public bool PeutAnnuler => _undo.PeutAnnuler;
    public bool PeutRetablir => _undo.PeutRetablir;
    public bool ArchiveEstVide => TachesArchivees.Count == 0;

    public string TexteMenuArchive =>
        TachesArchivees.Count > 0 ? $"Ouvrir l'archive ({TachesArchivees.Count})…" : "Ouvrir l'archive…";

    public bool EstEnregistre
    {
        get => _estEnregistre;
        private set
        {
            if (SetProperty(ref _estEnregistre, value))
            {
                OnPropertyChanged(nameof(TexteStatut));
            }
        }
    }

    public string TexteStatut => EstEnregistre ? "Enregistré" : "Modifications non enregistrées…";

    private string _texteAide = string.Empty;

    /// <summary>Texte d'aide affiché à droite de la barre d'état tant que la souris
    /// survole un élément porteur d'AideSurvolBehavior.Texte.</summary>
    public string TexteAide
    {
        get => _texteAide;
        set => SetProperty(ref _texteAide, value);
    }

    /// <summary>Sauvegarde synchrone immédiate, utilisée à la fermeture de l'application.</summary>
    public void SauvegarderImmediatement()
    {
        _minuteurSauvegarde.Stop();
        Sauvegarder();
    }

    private void Sauvegarder()
    {
        _persistence.Sauvegarder(new PersistedStore { Version = 1, Taches = _repo.Taches.ToList(), Routines = _routines.Routines.ToList() });
        EstEnregistre = true;
    }

    private void OnRepoChanged()
    {
        Rafraichir();
        EstEnregistre = false;
        _minuteurSauvegarde.Stop();
        _minuteurSauvegarde.Start();
    }

    internal void ChangerStatut(Guid id, Statut statut) => _repo.DefinirStatut(id, statut);

    internal void Renommer(Guid id, string titre) => _repo.RenommerTache(id, titre);

    internal void DefinirEcheance(Guid id, DateTime? date) => _repo.DefinirEcheance(id, date);

    internal void DefinirCommentaire(Guid id, string? commentaire) => _repo.DefinirCommentaire(id, commentaire);

    internal void NouvelleSousTache(Guid parentId) =>
        DemarrerEditionDe(_repo.AjouterSousTache(parentId, "Nouvelle sous-tâche").Id);

    /// <summary>
    /// Fait démarrer la ligne tout juste créée directement en édition de son titre, sans
    /// avoir à passer par "Renommer…". Les nouvelles tâches sont toujours "À faire" et
    /// non classées, donc toujours dans TachesAFaire à ce stade — déjà reconstruite au
    /// moment où on arrive ici, puisque AjouterTacheRacine/AjouterSousTache ont déclenché
    /// Changed (donc Rafraichir) avant de retourner.
    /// </summary>
    private void DemarrerEditionDe(Guid id)
    {
        if (TachesAFaire.FirstOrDefault(t => t.Id == id) is TaskNodeViewModel vm)
        {
            vm.EstEnEdition = true;
        }
    }

    internal void Archiver(Guid id) => _repo.ArchiverTache(id);

    internal void Restaurer(Guid id) => _repo.RestaurerDepuisArchive(id);

    internal void Reordonner(Guid idDeplace, Guid idCible, bool avant) => _repo.Reordonner(idDeplace, idCible, avant);

    /// <summary>Suppression définitive et immédiate (pas d'archivage), avec
    /// confirmation — pour corriger une erreur, contrairement à Archiver.</summary>
    internal void Supprimer(Guid id)
    {
        var reponse = MessageBox.Show(
            "Supprimer définitivement cette tâche ? Cette action est irréversible.",
            "Supprimer",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (reponse == MessageBoxResult.Yes)
        {
            _repo.SupprimerDefinitivement(id);
        }
    }

    /// <summary>Ouvre la fenêtre de saisie ; la routine n'est créée que si elle est validée.</summary>
    internal void NouvelleRoutine()
    {
        var fenetre = new RoutineWindow(null) { Owner = Application.Current.MainWindow };
        if (fenetre.ShowDialog() != true)
        {
            return;
        }

        var instantane = _routines.Ajouter(fenetre.Resultat).Clone();
        EnregistrerAnnulation(
            undo: () => _routines.Supprimer(instantane.Id),
            redo: () => _routines.Reinserer(instantane));
    }

    internal void ModifierRoutine(Guid id)
    {
        var avant = _routines.Routines.First(r => r.Id == id).Clone();
        var fenetre = new RoutineWindow(avant.Clone()) { Owner = Application.Current.MainWindow };
        if (fenetre.ShowDialog() != true)
        {
            return;
        }

        var apres = fenetre.Resultat.Clone();

        // Le commentaire n'est pas dans l'historique d'annulation (comme pour les tâches) :
        // il s'applique à part, pour qu'annuler une modification ne l'écrase jamais.
        if (apres.Commentaire != avant.Commentaire)
        {
            _routines.DefinirCommentaire(id, apres.Commentaire);
        }

        if (apres.ContenuEgal(avant))
        {
            return;
        }

        _routines.Modifier(apres);
        EnregistrerAnnulation(
            undo: () => _routines.Modifier(avant),
            redo: () => _routines.Modifier(apres));
    }

    internal void DefinirCommentaireRoutine(Guid id, string? commentaire) =>
        _routines.DefinirCommentaire(id, commentaire);

    internal void SupprimerRoutine(Guid id)
    {
        var reponse = MessageBox.Show(
            "Supprimer cette routine ?",
            "Supprimer",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (reponse != MessageBoxResult.Yes)
        {
            return;
        }

        var instantane = _routines.Routines.First(r => r.Id == id).Clone();
        _routines.Supprimer(id);
        EnregistrerAnnulation(
            undo: () => _routines.Reinserer(instantane),
            redo: () => _routines.Supprimer(id));
    }

    private void EnregistrerAnnulation(Action undo, Action redo)
    {
        _undo.Enregistrer(new UndoableAction { Undo = undo, Redo = redo });
        OnPropertyChanged(nameof(PeutAnnuler));
        OnPropertyChanged(nameof(PeutRetablir));
    }

    internal void Reclassifier(Guid id, Quadrant? quadrant)
    {
        var anciens = _repo.DefinirQuadrant(id, quadrant);
        if (anciens.Count == 0)
        {
            return;
        }

        var nouveaux = anciens.Keys.ToDictionary(k => k, _ => quadrant);

        _undo.Enregistrer(new UndoableAction
        {
            Undo = () => _repo.RestaurerQuadrants(anciens),
            Redo = () => _repo.RestaurerQuadrants(nouveaux)
        });

        OnPropertyChanged(nameof(PeutAnnuler));
        OnPropertyChanged(nameof(PeutRetablir));
    }

    internal void Annuler()
    {
        _undo.Annuler();
        OnPropertyChanged(nameof(PeutAnnuler));
        OnPropertyChanged(nameof(PeutRetablir));
    }

    internal void Retablir()
    {
        _undo.Retablir();
        OnPropertyChanged(nameof(PeutAnnuler));
        OnPropertyChanged(nameof(PeutRetablir));
    }

    private void ViderArchive()
    {
        var reponse = MessageBox.Show(
            "Supprimer définitivement toutes les tâches archivées ? Cette action est irréversible.",
            "Vider l'archive",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (reponse == MessageBoxResult.Yes)
        {
            _repo.ViderArchive();
        }
    }

    private void Rafraichir()
    {
        TachesAFaire.ReplaceAvec(ConstruireSection(Statut.AFaire));
        TachesFaites.ReplaceAvec(ConstruireSection(Statut.Fait));
        TachesArchivees.ReplaceAvec(ConstruireArchive());
        Routines.ReplaceAvec(_routines.Routines.OrderBy(r => r.Ordre).Select(r => new RoutineViewModel(r, this)));

        CelluleUrgentImportant.Items.ReplaceAvec(ConstruireCellule(Quadrant.UrgentImportant));
        CelluleNonUrgentImportant.Items.ReplaceAvec(ConstruireCellule(Quadrant.NonUrgentImportant));
        CelluleUrgentNonImportant.Items.ReplaceAvec(ConstruireCellule(Quadrant.UrgentNonImportant));
        CelluleNonUrgentNonImportant.Items.ReplaceAvec(ConstruireCellule(Quadrant.NonUrgentNonImportant));

        OnPropertyChanged(nameof(PeutAnnuler));
        OnPropertyChanged(nameof(PeutRetablir));
        OnPropertyChanged(nameof(ArchiveEstVide));
        OnPropertyChanged(nameof(TexteMenuArchive));
    }

    /// <summary>
    /// Liste plate des tâches archivées pour la fenêtre Archive : une racine archivée
    /// suivie de ses enfants archivés indentés dessous ; une sous-tâche archivée dont la
    /// racine ne l'est pas (encore) s'affiche à plat, pour ne pas la perdre de vue.
    /// </summary>
    private List<ElementArchiveViewModel> ConstruireArchive()
    {
        var archives = _repo.Taches.Where(t => t.Statut == Statut.Archive).ToList();
        var idsArchives = archives.Select(t => t.Id).ToHashSet();
        var resultat = new List<ElementArchiveViewModel>();

        foreach (var racine in archives.Where(t => t.ParentId is null))
        {
            resultat.Add(CreerElementArchive(racine, 0));
            foreach (var enfant in archives.Where(t => t.ParentId == racine.Id))
            {
                resultat.Add(CreerElementArchive(enfant, 1));
            }
        }

        foreach (var enfant in archives.Where(t => t.ParentId is Guid parentId && !idsArchives.Contains(parentId)))
        {
            resultat.Add(CreerElementArchive(enfant, 0));
        }

        return resultat;
    }

    private ElementArchiveViewModel CreerElementArchive(TaskNode noeud, int niveau) => new()
    {
        Titre = noeud.Titre,
        NiveauIndentation = niveau,
        RestaurerCommand = new RelayCommand(() => Restaurer(noeud.Id)),
        SupprimerCommand = new RelayCommand(() => Supprimer(noeud.Id))
    };

    /// <summary>
    /// Une tâche et sa sous-tâche "voyagent ensemble" quand elles finissent classées
    /// dans le même quadrant (y compris "toutes les deux non classées") : dans ce cas,
    /// normal, pas de rappel visuel nécessaire. Le grisé/l'ancrage n'intervient que
    /// lorsqu'elles se retrouvent effectivement séparées (split) entre la ToDoList et
    /// une cellule, ou entre deux cellules différentes.
    /// </summary>
    private static bool VoyagentEnsemble(TaskNode racine, TaskNode enfant) =>
        racine.Quadrant is not null && enfant.Quadrant == racine.Quadrant;

    /// <summary>
    /// Construit la liste plate (avec indentation) d'une section de la ToDoList.
    /// Une racine non classée ayant ce statut s'affiche normalement. Une racine classée
    /// disparaît de la ToDoList (elle "vit" désormais dans sa cellule) — sauf si au
    /// moins une sous-tâche de ce statut est séparée d'elle (split), auquel cas elle
    /// s'affiche en ancrage atténué pour resituer cette sous-tâche.
    /// </summary>
    private List<TaskNodeViewModel> ConstruireSection(Statut statutSection)
    {
        var resultat = new List<TaskNodeViewModel>();
        var racines = _repo.Taches.Where(t => t.ParentId is null && t.Statut != Statut.Archive).OrderBy(t => t.Ordre);

        foreach (var racine in racines)
        {
            var enfantsSepares = _repo.Taches
                .Where(t => t.ParentId == racine.Id && t.Statut == statutSection && !VoyagentEnsemble(racine, t))
                .OrderBy(t => t.Ordre)
                .ToList();

            if (racine.Statut == statutSection && racine.Quadrant is null)
            {
                resultat.Add(new TaskNodeViewModel(racine, 0, estContexte: false, this, grisageClassementActif: true));
                foreach (var enfant in enfantsSepares)
                {
                    resultat.Add(new TaskNodeViewModel(enfant, 1, estContexte: false, this, grisageClassementActif: true));
                }
            }
            else if (enfantsSepares.Count > 0)
            {
                resultat.Add(new TaskNodeViewModel(racine, 0, estContexte: true, this));
                foreach (var enfant in enfantsSepares)
                {
                    resultat.Add(new TaskNodeViewModel(enfant, 1, estContexte: false, this, grisageClassementActif: true));
                }
            }
        }

        return resultat;
    }

    /// <summary>
    /// Construit la liste plate (avec indentation) d'une cellule de quadrant, racine par
    /// racine : une racine classée dans ce quadrant s'affiche normalement avec ses
    /// sous-tâches qui l'ont suivie (même quadrant), indentées sous elle. Une sous-tâche
    /// classée ici séparément de sa racine (split) affiche cette dernière en ancrage
    /// atténué au-dessus, pour resituer la hiérarchie.
    /// </summary>
    private List<TaskNodeViewModel> ConstruireCellule(Quadrant quadrant)
    {
        var resultat = new List<TaskNodeViewModel>();
        var racines = _repo.Taches.Where(t => t.ParentId is null && t.Statut != Statut.Archive).OrderBy(t => t.Ordre);

        foreach (var racine in racines)
        {
            var enfantsIci = _repo.Taches
                .Where(t => t.ParentId == racine.Id && t.Statut != Statut.Archive && t.Quadrant == quadrant)
                .OrderBy(t => t.Ordre)
                .ToList();

            if (racine.Quadrant == quadrant)
            {
                resultat.Add(new TaskNodeViewModel(racine, 0, estContexte: false, this));
                foreach (var enfant in enfantsIci)
                {
                    resultat.Add(new TaskNodeViewModel(enfant, 1, estContexte: false, this));
                }
            }
            else if (enfantsIci.Count > 0)
            {
                resultat.Add(new TaskNodeViewModel(racine, 0, estContexte: true, this));
                foreach (var enfant in enfantsIci)
                {
                    resultat.Add(new TaskNodeViewModel(enfant, 1, estContexte: false, this));
                }
            }
        }

        return resultat;
    }
}
