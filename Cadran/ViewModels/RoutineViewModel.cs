using System.Windows;
using System.Windows.Documents;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Cadran.Markdown;
using Cadran.Models;
using Cadran.Views;

namespace Cadran.ViewModels;

/// <summary>Ligne de la vue Routines.</summary>
public class RoutineViewModel
{
    private readonly MainViewModel _proprietaire;

    public RoutineViewModel(Routine modele, MainViewModel proprietaire)
    {
        Modele = modele;
        _proprietaire = proprietaire;

        ModifierCommand = new RelayCommand(() => _proprietaire.ModifierRoutine(Id));
        SupprimerCommand = new RelayCommand(() => _proprietaire.SupprimerRoutine(Id));
        CommentaireCommand = new RelayCommand(() => OuvrirCommentaire(forcerEdition: false));
        EditerCommentaireCommand = new RelayCommand(() => OuvrirCommentaire(forcerEdition: true));
        AnnulerCommand = new RelayCommand(_proprietaire.Annuler);
        RetablirCommand = new RelayCommand(_proprietaire.Retablir);
    }

    public Routine Modele { get; }

    public Guid Id => Modele.Id;
    public string Titre => Modele.Titre;
    public string Periodicite => RoutineLibelles.Periodicite(Modele);

    /// <summary>"Important · Installée" : ligne discrète sous le titre.</summary>
    public string ImportanceEtQualite =>
        $"{RoutineLibelles.Importance(Modele.Importance)}  ·  {RoutineLibelles.Qualite(Modele.Qualite)}";

    public bool PeutAnnuler => _proprietaire.PeutAnnuler;
    public bool PeutRetablir => _proprietaire.PeutRetablir;

    public bool ADuCommentaire => !string.IsNullOrWhiteSpace(Modele.Commentaire);

    /// <summary>Rendu markdown du commentaire, pour l'infobulle du point de commentaire.</summary>
    public FlowDocument DocumentCommentaire => MarkdownRenderer.Convertir(Modele.Commentaire);

    public ICommand CommentaireCommand { get; }
    public ICommand EditerCommentaireCommand { get; }
    public ICommand ModifierCommand { get; }
    public ICommand SupprimerCommand { get; }
    public ICommand AnnulerCommand { get; }
    public ICommand RetablirCommand { get; }

    private void OuvrirCommentaire(bool forcerEdition)
    {
        var demarrerEnEdition = forcerEdition || string.IsNullOrWhiteSpace(Modele.Commentaire);
        new CommentaireWindow(
            Titre,
            Modele.Commentaire,
            demarrerEnEdition,
            valeur => _proprietaire.DefinirCommentaireRoutine(Id, valeur))
        {
            Owner = Application.Current.MainWindow
        }.Show();
    }
}
