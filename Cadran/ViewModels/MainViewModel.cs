using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Cadran.Models;
using Cadran.Services;

namespace Cadran.ViewModels;

public class MainViewModel : ObservableObject
{
    private readonly ITaskRepository _repo;
    private readonly UndoManager _undo;
    private readonly IPersistenceService _persistence;
    private readonly DispatcherTimer _minuteurSauvegarde;
    private bool _estEnregistre = true;

    public MainViewModel(ITaskRepository repo, UndoManager undo, IPersistenceService persistence)
    {
        _repo = repo;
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

        NouvelleTacheCommand = new RelayCommand(() => _repo.AjouterTacheRacine("Nouvelle tâche"));
        ViderCorbeilleCommand = new RelayCommand(ViderCorbeille);
        AnnulerCommand = new RelayCommand(Annuler);
        RetablirCommand = new RelayCommand(Retablir);

        _repo.Changed += OnRepoChanged;
        Rafraichir();
    }

    public ObservableCollection<TaskNodeViewModel> TachesAFaire { get; } = new();
    public ObservableCollection<TaskNodeViewModel> TachesFaites { get; } = new();

    public QuadrantCellViewModel CelluleUrgentImportant { get; }
    public QuadrantCellViewModel CelluleNonUrgentImportant { get; }
    public QuadrantCellViewModel CelluleUrgentNonImportant { get; }
    public QuadrantCellViewModel CelluleNonUrgentNonImportant { get; }

    public ICommand NouvelleTacheCommand { get; }
    public ICommand ViderCorbeilleCommand { get; }
    public ICommand AnnulerCommand { get; }
    public ICommand RetablirCommand { get; }

    public bool PeutAnnuler => _undo.PeutAnnuler;
    public bool PeutRetablir => _undo.PeutRetablir;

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

    /// <summary>Sauvegarde synchrone immédiate, utilisée à la fermeture de l'application.</summary>
    public void SauvegarderImmediatement()
    {
        _minuteurSauvegarde.Stop();
        Sauvegarder();
    }

    private void Sauvegarder()
    {
        _persistence.Sauvegarder(new PersistedStore { Version = 1, Taches = _repo.Taches.ToList() });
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

    internal void NouvelleSousTache(Guid parentId) => _repo.AjouterSousTache(parentId, "Nouvelle sous-tâche");

    internal void Archiver(Guid id) => _repo.ArchiverTache(id);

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

    private void ViderCorbeille()
    {
        var reponse = MessageBox.Show(
            "Supprimer définitivement toutes les tâches archivées ? Cette action est irréversible.",
            "Vider la corbeille",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (reponse == MessageBoxResult.Yes)
        {
            _repo.ViderCorbeille();
        }
    }

    private void Rafraichir()
    {
        TachesAFaire.ReplaceAvec(ConstruireSection(Statut.AFaire));
        TachesFaites.ReplaceAvec(ConstruireSection(Statut.Fait));

        CelluleUrgentImportant.Items.ReplaceAvec(ConstruireCellule(Quadrant.UrgentImportant));
        CelluleNonUrgentImportant.Items.ReplaceAvec(ConstruireCellule(Quadrant.NonUrgentImportant));
        CelluleUrgentNonImportant.Items.ReplaceAvec(ConstruireCellule(Quadrant.UrgentNonImportant));
        CelluleNonUrgentNonImportant.Items.ReplaceAvec(ConstruireCellule(Quadrant.NonUrgentNonImportant));

        OnPropertyChanged(nameof(PeutAnnuler));
        OnPropertyChanged(nameof(PeutRetablir));
    }

    /// <summary>
    /// Construit la liste plate (avec indentation) d'une section de la ToDoList.
    /// Une racine non classée ayant ce statut s'affiche normalement, avec ses
    /// sous-tâches de même statut (classées ou non — une sous-tâche classée reste
    /// visible mais atténuée, en référence vers sa cellule). Une racine classée, elle,
    /// disparaît de la ToDoList — sauf si au moins une sous-tâche de ce statut a encore
    /// besoin d'elle comme ancrage visuel, auquel cas elle s'affiche en contexte atténué.
    /// </summary>
    private List<TaskNodeViewModel> ConstruireSection(Statut statutSection)
    {
        var resultat = new List<TaskNodeViewModel>();
        var racines = _repo.Taches.Where(t => t.ParentId is null && t.Statut != Statut.Archive);

        foreach (var racine in racines)
        {
            var enfantsSection = _repo.Taches
                .Where(t => t.ParentId == racine.Id && t.Statut == statutSection)
                .ToList();

            if (racine.Statut == statutSection && racine.Quadrant is null)
            {
                resultat.Add(new TaskNodeViewModel(racine, 0, estContexte: false, this, grisageClassementActif: true));
                foreach (var enfant in enfantsSection)
                {
                    resultat.Add(new TaskNodeViewModel(enfant, 1, estContexte: false, this, grisageClassementActif: true));
                }
            }
            else if (enfantsSection.Count > 0)
            {
                resultat.Add(new TaskNodeViewModel(racine, 0, estContexte: true, this));
                foreach (var enfant in enfantsSection)
                {
                    resultat.Add(new TaskNodeViewModel(enfant, 1, estContexte: false, this, grisageClassementActif: true));
                }
            }
        }

        return resultat;
    }

    /// <summary>
    /// Construit la liste plate (avec indentation) d'une cellule de quadrant : tous les
    /// nœuds classés dans ce quadrant, précédés du fil de leur ancêtre non classé
    /// (atténué) lorsque ce dernier n'est pas lui-même classé.
    /// </summary>
    private List<TaskNodeViewModel> ConstruireCellule(Quadrant quadrant)
    {
        var resultat = new List<TaskNodeViewModel>();
        Guid? dernierAncetreAffiche = null;

        var noeuds = _repo.Taches.Where(t => t.Quadrant == quadrant && t.Statut != Statut.Archive);

        foreach (var noeud in noeuds)
        {
            var parent = noeud.ParentId is Guid pid
                ? _repo.Taches.FirstOrDefault(t => t.Id == pid)
                : null;

            if (parent is not null && parent.Quadrant is null)
            {
                if (dernierAncetreAffiche != parent.Id)
                {
                    resultat.Add(new TaskNodeViewModel(parent, 0, estContexte: true, this));
                    dernierAncetreAffiche = parent.Id;
                }

                resultat.Add(new TaskNodeViewModel(noeud, 1, estContexte: false, this));
            }
            else
            {
                resultat.Add(new TaskNodeViewModel(noeud, 0, estContexte: false, this));
                dernierAncetreAffiche = null;
            }
        }

        return resultat;
    }
}
