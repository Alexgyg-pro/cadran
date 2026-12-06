using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Cadran.Models;
using Cadran.ViewModels;
using Cadran.Views;

namespace Cadran.Behaviors;

/// <summary>
/// Comportement attaché pour le glisser-déposer d'un nœud de tâche vers une cellule
/// de quadrant. Source : IsDragSource="True" sur le conteneur de la ligne. Cible :
/// IsDropTarget="True" sur le panneau de la cellule (son DataContext doit être un
/// QuadrantCellViewModel exposant ReclassifierCommand).
/// </summary>
public static class TaskDragDropBehavior
{
    private const string FormatId = "CadranTaskId";
    private static Point _pointDepart;
    private static bool _autoriserDrag;

    public static readonly DependencyProperty IsDragSourceProperty =
        DependencyProperty.RegisterAttached(
            "IsDragSource", typeof(bool), typeof(TaskDragDropBehavior),
            new PropertyMetadata(false, OnIsDragSourceChanged));

    public static void SetIsDragSource(DependencyObject element, bool value) => element.SetValue(IsDragSourceProperty, value);
    public static bool GetIsDragSource(DependencyObject element) => (bool)element.GetValue(IsDragSourceProperty);

    public static readonly DependencyProperty IsDropTargetProperty =
        DependencyProperty.RegisterAttached(
            "IsDropTarget", typeof(bool), typeof(TaskDragDropBehavior),
            new PropertyMetadata(false, OnIsDropTargetChanged));

    public static void SetIsDropTarget(DependencyObject element, bool value) => element.SetValue(IsDropTargetProperty, value);
    public static bool GetIsDropTarget(DependencyObject element) => (bool)element.GetValue(IsDropTargetProperty);

    /// <summary>Dépôt précis sur une ligne de tâche : reclasse (selon la cellule/liste
    /// ambiante) et positionne juste avant/après cette ligne. Priment sur IsDropTarget
    /// du conteneur englobant (l'évènement Drop ne bubble plus une fois traité ici).</summary>
    public static readonly DependencyProperty IsRowDropTargetProperty =
        DependencyProperty.RegisterAttached(
            "IsRowDropTarget", typeof(bool), typeof(TaskDragDropBehavior),
            new PropertyMetadata(false, OnIsRowDropTargetChanged));

    public static void SetIsRowDropTarget(DependencyObject element, bool value) => element.SetValue(IsRowDropTargetProperty, value);
    public static bool GetIsRowDropTarget(DependencyObject element) => (bool)element.GetValue(IsRowDropTargetProperty);

    private static void OnIsDragSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not UIElement element)
        {
            return;
        }

        if ((bool)e.NewValue)
        {
            element.PreviewMouseLeftButtonDown += Element_PreviewMouseLeftButtonDown;
            element.PreviewMouseMove += Element_PreviewMouseMove;
        }
        else
        {
            element.PreviewMouseLeftButtonDown -= Element_PreviewMouseLeftButtonDown;
            element.PreviewMouseMove -= Element_PreviewMouseMove;
        }
    }

    private static void Element_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _pointDepart = e.GetPosition(null);

        // Un clic qui démarre sur un contrôle interactif (édition du titre, case à
        // cocher, échéance) ne doit pas amorcer un drag : sinon le moindre tremblement
        // de souris pendant le clic vole le focus au contrôle et empêche l'édition.
        _autoriserDrag = sender is DependencyObject limite
            && e.OriginalSource is DependencyObject origine
            && !EstSurControleInteractif(origine, limite);
    }

    private static bool EstSurControleInteractif(DependencyObject origine, DependencyObject limite)
    {
        var courant = origine;
        while (courant is not null && !ReferenceEquals(courant, limite))
        {
            if (courant is TextBox or CheckBox or DatePicker or ButtonBase)
            {
                return true;
            }

            courant = VisualTreeHelper.GetParent(courant);
        }

        return false;
    }

    private static void Element_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (!_autoriserDrag || e.LeftButton != MouseButtonState.Pressed || sender is not FrameworkElement element)
        {
            return;
        }

        var position = e.GetPosition(null);
        if (Math.Abs(position.X - _pointDepart.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(position.Y - _pointDepart.Y) < SystemParameters.MinimumVerticalDragDistance)
        {
            return;
        }

        if (element.DataContext is not TaskNodeViewModel vm || vm.EstLectureSeule)
        {
            return;
        }

        DragDrop.DoDragDrop(element, new DataObject(FormatId, vm.Id), DragDropEffects.Move);
    }

    private static void OnIsDropTargetChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not UIElement element)
        {
            return;
        }

        if ((bool)e.NewValue)
        {
            element.AllowDrop = true;
            element.DragOver += Element_DragOver;
            element.Drop += Element_Drop;
        }
        else
        {
            element.AllowDrop = false;
            element.DragOver -= Element_DragOver;
            element.Drop -= Element_Drop;
        }
    }

    private static void Element_DragOver(object sender, DragEventArgs e)
    {
        // Vue Routines affichée dans la colonne : on ne dépose rien dessus (sinon une
        // tâche glissée depuis un cadran serait déclassée sans que la liste le montre).
        var colonneRoutines = sender is FrameworkElement { DataContext: MainViewModel { EstVueRoutines: true } };
        e.Effects = e.Data.GetDataPresent(FormatId) && !colonneRoutines ? DragDropEffects.Move : DragDropEffects.None;
        e.Handled = true;
    }

    private static void Element_Drop(object sender, DragEventArgs e)
    {
        if (sender is not FrameworkElement element || !e.Data.GetDataPresent(FormatId))
        {
            return;
        }

        if (e.Data.GetData(FormatId) is Guid id)
        {
            if (element.DataContext is QuadrantCellViewModel celluleVm)
            {
                celluleVm.ReclassifierCommand?.Execute(id);
            }
            else if (element.DataContext is MainViewModel { EstVueRoutines: false } mainVm)
            {
                // Dépôt dans la ToDoList (hors d'une ligne précise) : retire le classement.
                mainVm.Reclassifier(id, null);
            }
        }

        e.Handled = true;
    }

    private static void OnIsRowDropTargetChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not UIElement element)
        {
            return;
        }

        if ((bool)e.NewValue)
        {
            element.AllowDrop = true;
            element.DragOver += Row_DragOver;
            element.Drop += Row_Drop;
        }
        else
        {
            element.AllowDrop = false;
            element.DragOver -= Row_DragOver;
            element.Drop -= Row_Drop;
        }
    }

    private static void Row_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(FormatId) ? DragDropEffects.Move : DragDropEffects.None;
        e.Handled = true;
    }

    private static void Row_Drop(object sender, DragEventArgs e)
    {
        if (sender is not FrameworkElement element || !e.Data.GetDataPresent(FormatId))
        {
            return;
        }

        if (e.Data.GetData(FormatId) is Guid idDepose && element.DataContext is TaskNodeViewModel cibleVm)
        {
            var avant = e.GetPosition(element).Y < element.ActualHeight / 2;
            var celluleAncetre = TrouverAncetre<QuadrantCellView>(element);
            var quadrantCible = celluleAncetre?.DataContext is QuadrantCellViewModel cellVm ? cellVm.Quadrant : (Quadrant?)null;

            cibleVm.RecevoirDepot(idDepose, avant, quadrantCible);
        }

        e.Handled = true;
    }

    private static T? TrouverAncetre<T>(DependencyObject element) where T : DependencyObject
    {
        var courant = VisualTreeHelper.GetParent(element);
        while (courant is not null)
        {
            if (courant is T trouve)
            {
                return trouve;
            }

            courant = VisualTreeHelper.GetParent(courant);
        }

        return null;
    }
}
