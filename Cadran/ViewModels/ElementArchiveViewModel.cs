using System.Windows.Input;

namespace Cadran.ViewModels;

/// <summary>
/// Ligne affichée dans la fenêtre "Corbeille" : volontairement distincte de
/// TaskNodeViewModel, dont la plupart des commandes (classement, sous-tâches,
/// commentaire…) n'ont pas de sens pour une tâche archivée.
/// </summary>
public class ElementArchiveViewModel
{
    public required string Titre { get; init; }
    public int NiveauIndentation { get; init; }
    public required ICommand RestaurerCommand { get; init; }
    public required ICommand SupprimerCommand { get; init; }
}
