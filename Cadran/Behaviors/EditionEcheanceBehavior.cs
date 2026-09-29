using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Cadran.ViewModels;

namespace Cadran.Behaviors;

/// <summary>
/// Comportement attaché au DatePicker d'édition de l'échéance : ouvre automatiquement
/// le calendrier dès qu'il devient visible, referme (TerminerEditionEcheance) dès
/// qu'une date est choisie ou à la perte de focus, pour repasser en affichage texte.
/// </summary>
public static class EditionEcheanceBehavior
{
    public static readonly DependencyProperty ActifProperty =
        DependencyProperty.RegisterAttached(
            "Actif", typeof(bool), typeof(EditionEcheanceBehavior),
            new PropertyMetadata(false, OnActifChanged));

    public static void SetActif(DependencyObject element, bool value) => element.SetValue(ActifProperty, value);
    public static bool GetActif(DependencyObject element) => (bool)element.GetValue(ActifProperty);

    private static void OnActifChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not DatePicker datePicker)
        {
            return;
        }

        if ((bool)e.NewValue)
        {
            datePicker.IsVisibleChanged += DatePicker_IsVisibleChanged;
            datePicker.LostFocus += DatePicker_LostFocus;
            datePicker.SelectedDateChanged += DatePicker_SelectedDateChanged;
        }
        else
        {
            datePicker.IsVisibleChanged -= DatePicker_IsVisibleChanged;
            datePicker.LostFocus -= DatePicker_LostFocus;
            datePicker.SelectedDateChanged -= DatePicker_SelectedDateChanged;
        }
    }

    private static void DatePicker_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is not DatePicker datePicker || !datePicker.IsVisible)
        {
            return;
        }

        datePicker.Dispatcher.BeginInvoke(new Action(() =>
        {
            datePicker.Focus();
            datePicker.IsDropDownOpen = true;
        }), DispatcherPriority.Input);
    }

    private static void DatePicker_LostFocus(object sender, RoutedEventArgs e) => Terminer(sender);

    private static void DatePicker_SelectedDateChanged(object? sender, SelectionChangedEventArgs e) => Terminer(sender);

    private static void Terminer(object? sender)
    {
        if (sender is DatePicker { DataContext: TaskNodeViewModel vm })
        {
            vm.TerminerEditionEcheance();
        }
    }
}
