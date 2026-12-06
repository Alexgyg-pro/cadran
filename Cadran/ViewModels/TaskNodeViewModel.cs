using System.Windows;
using System.Windows.Documents;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Cadran.Markdown;
using Cadran.Models;
using Cadran.Views;

namespace Cadran.ViewModels;

/// <summary>
/// Représente une ligne affichée (dans la ToDoList ou dans une cellule de quadrant).
/// EstContexte = ligne d'ancêtre (ou de racine) affichée atténuée, non interactive,
/// uniquement pour resituer visuellement un nœud qui, lui, appartient bien à cette
/// section/cellule. grisageClassementActif n'est vrai que pour les lignes de la
/// ToDoList : un nœud classé y reste visible mais atténué et non interactif (sa copie
/// "vivante" est dans sa cellule) ; dans sa propre cellule, il reste normal.
/// </summary>
public class TaskNodeViewModel : ObservableObject
{
    private readonly MainViewModel _proprietaire;
    private readonly bool _grisageClassementActif;

    public TaskNodeViewModel(
        TaskNode modele,
        int niveauIndentation,
        bool estContexte,
        MainViewModel proprietaire,
        bool grisageClassementActif = false)
    {
        Modele = modele;
        NiveauIndentation = niveauIndentation;
        EstContexte = estContexte;
        _proprietaire = proprietaire;
        _grisageClassementActif = grisageClassementActif;

        MarquerFaitCommand = new RelayCommand(() => _proprietaire.ChangerStatut(Id, Statut.Fait));
        MarquerAFaireCommand = new RelayCommand(() => _proprietaire.ChangerStatut(Id, Statut.AFaire));
        DeplacerVersCommand = new RelayCommand<Quadrant?>(q => _proprietaire.Reclassifier(Id, q));
        NouvelleSousTacheCommand = new RelayCommand(() => _proprietaire.NouvelleSousTache(Id));
        ArchiverCommand = new RelayCommand(() => _proprietaire.Archiver(Id));
        SupprimerCommand = new RelayCommand(() => _proprietaire.Supprimer(Id));
        OuvrirArchiveCommand = _proprietaire.OuvrirArchiveCommand;
        AnnulerCommand = new RelayCommand(_proprietaire.Annuler);
        RetablirCommand = new RelayCommand(_proprietaire.Retablir);
        CommentaireCommand = new RelayCommand(() => OuvrirCommentaire(forcerEdition: false), () => !EstLectureSeule);
        EditerCommentaireCommand = new RelayCommand(() => OuvrirCommentaire(forcerEdition: true), () => !EstLectureSeule);
        RenommerCommand = new RelayCommand(() => EstEnEdition = true, () => !EstLectureSeule);
        ModifierEcheanceCommand = new RelayCommand(() => EstEnEditionEcheance = true, () => !EstLectureSeule);
    }

    public TaskNode Modele { get; }

    public Guid Id => Modele.Id;
    public int NiveauIndentation { get; }
    public bool EstContexte { get; }
    public bool EstRacine => Modele.ParentId is null;
    public Statut Statut => Modele.Statut;
    public Quadrant? Quadrant => Modele.Quadrant;
    public bool EstClasse => Modele.Quadrant is not null;
    public bool EstFait => Modele.Statut == Statut.Fait;

    /// <summary>Nœud classé montré comme simple référence dans la ToDoList (sa version
    /// vivante est ailleurs, dans sa cellule).</summary>
    public bool EstAtenueCommeClasse => _grisageClassementActif && EstClasse;

    /// <summary>Ligne non interactive (contexte d'ancêtre/de racine, ou référence à un
    /// nœud déjà classé) : ni éditable, ni glissable — seules les lignes "vivantes"
    /// (noires) le sont.</summary>
    public bool EstLectureSeule => EstContexte || EstAtenueCommeClasse;
    public bool EstModifiable => !EstLectureSeule;
    public bool PeutArchiver => EstModifiable && EstFait;
    public bool PeutSupprimer => EstModifiable;

    /// <summary>Vide sur une ligne non modifiable (contexte/référence) : AideSurvolBehavior
    /// n'affiche rien dans ce cas, ces lignes n'étant pas vraiment interactives.</summary>
    public string TexteAideSurvol => EstModifiable
        ? "Double-clic : commentaire  ·  Clic droit : menu  ·  Glisser-déposer : classer, déplacer, réordonner"
        : string.Empty;
    public bool PeutAnnuler => _proprietaire.PeutAnnuler;
    public bool PeutRetablir => _proprietaire.PeutRetablir;
    public bool ADuCommentaire => !string.IsNullOrWhiteSpace(Modele.Commentaire);

    /// <summary>Rendu markdown du commentaire, pour la grosse infobulle au survol du
    /// point de commentaire (même rendu que l'aperçu de CommentaireWindow).</summary>
    public FlowDocument DocumentCommentaire => MarkdownRenderer.Convertir(Modele.Commentaire);

    private bool _estEnEdition;

    /// <summary>Bascule l'affichage du titre entre TextBlock (par défaut, glissable) et
    /// TextBox (édition, déclenchée par "Renommer…" dans le menu contextuel).</summary>
    public bool EstEnEdition
    {
        get => _estEnEdition;
        set => SetProperty(ref _estEnEdition, value);
    }

    /// <summary>Appelé par le comportement d'édition à la perte de focus du TextBox.</summary>
    public void TerminerEdition() => EstEnEdition = false;

    private bool _estEnEditionEcheance;

    /// <summary>Bascule l'affichage de l'échéance entre texte (par défaut) et DatePicker
    /// (édition, déclenchée par "Échéance…" dans le menu contextuel).</summary>
    public bool EstEnEditionEcheance
    {
        get => _estEnEditionEcheance;
        set => SetProperty(ref _estEnEditionEcheance, value);
    }

    /// <summary>Appelé par le comportement d'édition à la perte de focus du DatePicker,
    /// ou dès qu'une date est choisie dans le calendrier.</summary>
    public void TerminerEditionEcheance() => EstEnEditionEcheance = false;

    public bool AUneEcheance => Modele.DateEcheance is not null;
    public string TexteEcheance => Modele.DateEcheance?.ToString("dd/MM/yyyy") ?? string.Empty;

    public string Titre
    {
        get => Modele.Titre;
        set
        {
            if (Modele.Titre == value)
            {
                return;
            }

            _proprietaire.Renommer(Id, value);
            OnPropertyChanged();
        }
    }

    public DateTime? DateEcheance
    {
        get => Modele.DateEcheance;
        set
        {
            if (Modele.DateEcheance == value)
            {
                return;
            }

            _proprietaire.DefinirEcheance(Id, value);
            OnPropertyChanged();
            OnPropertyChanged(nameof(AUneEcheance));
            OnPropertyChanged(nameof(TexteEcheance));
        }
    }

    public ICommand MarquerFaitCommand { get; }
    public ICommand MarquerAFaireCommand { get; }
    public ICommand DeplacerVersCommand { get; }
    public ICommand NouvelleSousTacheCommand { get; }
    public ICommand ArchiverCommand { get; }
    public ICommand SupprimerCommand { get; }
    public ICommand OuvrirArchiveCommand { get; }
    public string TexteMenuArchive => _proprietaire.TexteMenuArchive;
    public ICommand AnnulerCommand { get; }
    public ICommand RetablirCommand { get; }
    public ICommand CommentaireCommand { get; }
    public ICommand EditerCommentaireCommand { get; }
    public ICommand RenommerCommand { get; }
    public ICommand ModifierEcheanceCommand { get; }

    /// <summary>
    /// Appelé par le comportement de glisser-déposer quand une tâche est déposée
    /// précisément sur cette ligne : reclasse la tâche déposée dans le quadrant de la
    /// cellule ambiante (null si la ligne est dans la ToDoList), puis la positionne
    /// juste avant/après cette ligne au sein de sa fratrie.
    /// </summary>
    internal void RecevoirDepot(Guid idDepose, bool avant, Quadrant? quadrantCible)
    {
        if (idDepose == Id)
        {
            return;
        }

        _proprietaire.Reclassifier(idDepose, quadrantCible);
        _proprietaire.Reordonner(idDepose, Id, avant);
    }

    private void OuvrirCommentaire(bool forcerEdition)
    {
        var demarrerEnEdition = forcerEdition || string.IsNullOrWhiteSpace(Modele.Commentaire);
        var fenetre = new CommentaireWindow(
            Titre,
            Modele.Commentaire,
            demarrerEnEdition,
            valeur => _proprietaire.DefinirCommentaire(Id, valeur))
        {
            Owner = Application.Current.MainWindow
        };
        fenetre.Show();
    }
}
