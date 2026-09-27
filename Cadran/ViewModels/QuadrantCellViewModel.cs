using System.Collections.ObjectModel;
using System.Windows.Input;
using Cadran.Models;

namespace Cadran.ViewModels;

public class QuadrantCellViewModel
{
    public required string Titre { get; init; }
    public required Quadrant Quadrant { get; init; }
    public ObservableCollection<TaskNodeViewModel> Items { get; } = new();

    /// <summary>
    /// Renseignée par MainViewModel après construction : reclasse la tâche (par Id)
    /// dans ce quadrant. Utilisée par le comportement de drop.
    /// </summary>
    public ICommand? ReclassifierCommand { get; set; }
}
