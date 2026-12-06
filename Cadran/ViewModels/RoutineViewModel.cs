using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Cadran.Models;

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

    public ICommand ModifierCommand { get; }
    public ICommand SupprimerCommand { get; }
    public ICommand AnnulerCommand { get; }
    public ICommand RetablirCommand { get; }
}
