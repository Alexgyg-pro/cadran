using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Cadran.ViewModels;

namespace Cadran.Behaviors;

/// <summary>
/// Comportement attaché au TextBox d'édition du titre : prend le focus et sélectionne
/// tout dès qu'il devient visible, valide sur Entrée, annule la saisie en cours sur
/// Échap, et prévient le ViewModel (TerminerEdition) à la perte de focus pour qu'il
/// repasse en affichage normal (TextBlock).
///
/// Entrée/Échap valident explicitement (UpdateSource + TerminerEdition) plutôt que de
/// compter sur Keyboard.ClearFocus() + l'évènement LostFocus : ClearFocus() ne retire
/// que le focus CLAVIER (le curseur de texte arrête de clignoter), pas le focus LOGIQUE
/// WPF qu'écoutent à la fois LostFocus et la liaison Text (UpdateSourceTrigger=LostFocus)
/// — résultat, rien ne se validait tant qu'on ne cliquait pas ailleurs pour de vrai.
///
/// Focus+sélection sont déclenchés à la fois par IsVisibleChanged (ligne déjà existante
/// qui bascule de TextBlock à TextBox, ex. "Renommer…") et par Loaded (ligne toute
/// neuve dont le TextBox naît déjà visible — IsVisibleChanged ne se déclenche alors
/// jamais, puisqu'il n'y a pas de transition caché→visible à observer).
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
            textBox.Loaded += TextBox_Loaded;
            textBox.LostFocus += TextBox_LostFocus;
            textBox.PreviewKeyDown += TextBox_PreviewKeyDown;
        }
        else
        {
            textBox.IsVisibleChanged -= TextBox_IsVisibleChanged;
            textBox.Loaded -= TextBox_Loaded;
            textBox.LostFocus -= TextBox_LostFocus;
            textBox.PreviewKeyDown -= TextBox_PreviewKeyDown;
        }
    }

    private static void TextBox_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is TextBox textBox && textBox.IsVisible)
        {
            FocusEtSelectionne(textBox);
        }
    }

    private static void TextBox_Loaded(object sender, RoutedEventArgs e)
    {
        if (sender is TextBox { IsVisible: true } textBox)
        {
            FocusEtSelectionne(textBox);
        }
    }

    private static void FocusEtSelectionne(TextBox textBox)
    {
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
            Valider(textBox);
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            if (textBox.DataContext is TaskNodeViewModel vm)
            {
                textBox.Text = vm.Titre;
            }

            Valider(textBox);
            e.Handled = true;
        }
    }

    private static void Valider(TextBox textBox)
    {
        // Pousse la saisie vers le ViewModel nous-mêmes : ne dépend plus de l'évènement
        // LostFocus (focus logique), qui ne se déclenche pas de façon fiable ici.
        textBox.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();

        if (textBox.DataContext is TaskNodeViewModel vm)
        {
            vm.TerminerEdition();
        }

        Keyboard.ClearFocus();
    }
}
