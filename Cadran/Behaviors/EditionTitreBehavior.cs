using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Cadran.ViewModels;

namespace Cadran.Behaviors;

/// <summary>
/// Comportement attaché au TextBox d'édition du titre : prend le focus et sélectionne
/// tout dès qu'il devient visible, valide sur Entrée (perte de focus volontaire),
/// annule la saisie en cours sur Échap, et prévient le ViewModel (TerminerEdition) à la
/// perte de focus pour qu'il repasse en affichage normal (TextBlock).
/// </summary>
public static class EditionTitreBehavior
{
    public static readonly DependencyProperty ActifProperty =
        DependencyProperty.RegisterAttached(
            "Actif", typeof(bool), typeof(EditionTitreBehavior),
            new PropertyMetadata(false, OnActifChanged));

    public static void SetActif(DependencyObject element, bool value) => element.SetValue(ActifProperty, value);
    public static bool GetActif(DependencyObject element) => (bool)element.GetValue(ActifProperty);

    private static void OnActifChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not TextBox textBox)
        {
            return;
        }

        if ((bool)e.NewValue)
        {
            textBox.IsVisibleChanged += TextBox_IsVisibleChanged;
            textBox.LostFocus += TextBox_LostFocus;
            textBox.PreviewKeyDown += TextBox_PreviewKeyDown;
        }
        else
        {
            textBox.IsVisibleChanged -= TextBox_IsVisibleChanged;
            textBox.LostFocus -= TextBox_LostFocus;
            textBox.PreviewKeyDown -= TextBox_PreviewKeyDown;
        }
    }

    private static void TextBox_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is not TextBox textBox || !textBox.IsVisible)
        {
            return;
        }

        textBox.Dispatcher.BeginInvoke(new Action(() =>
        {
            textBox.Focus();
            textBox.SelectAll();
        }), DispatcherPriority.Input);
    }

    private static void TextBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (sender is TextBox { DataContext: TaskNodeViewModel vm })
        {
            vm.TerminerEdition();
        }
    }

    private static void TextBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (sender is not TextBox textBox)
        {
            return;
        }

        if (e.Key == Key.Enter)
        {
            Keyboard.ClearFocus();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            if (textBox.DataContext is TaskNodeViewModel vm)
            {
                textBox.Text = vm.Titre;
            }

            Keyboard.ClearFocus();
            e.Handled = true;
        }
    }
}
