using System.Windows;
using System.Windows.Input;
using Cadran.ViewModels;

namespace Cadran.Behaviors;

/// <summary>
/// Affiche un texte d'aide dans la barre d'état (MainViewModel.TexteAide) tant que la
/// souris survole l'élément porteur, quel que soit son propre DataContext — on remonte
/// jusqu'à la fenêtre pour retrouver le MainViewModel.
/// </summary>
public static class AideSurvolBehavior
{
    public static readonly DependencyProperty TexteProperty =
        DependencyProperty.RegisterAttached(
            "Texte", typeof(string), typeof(AideSurvolBehavior),
            new PropertyMetadata(null, OnTexteChanged));

    public static void SetTexte(DependencyObject element, string value) => element.SetValue(TexteProperty, value);
    public static string GetTexte(DependencyObject element) => (string)element.GetValue(TexteProperty);

    private static void OnTexteChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not UIElement element)
        {
            return;
        }

        element.MouseEnter -= Element_MouseEnter;
        element.MouseLeave -= Element_MouseLeave;

        if (e.NewValue is string texte && !string.IsNullOrEmpty(texte))
        {
            element.MouseEnter += Element_MouseEnter;
            element.MouseLeave += Element_MouseLeave;
        }
    }

    private static void Element_MouseEnter(object sender, MouseEventArgs e)
    {
        if (sender is DependencyObject d && Window.GetWindow(d) is { DataContext: MainViewModel mainVm })
        {
            mainVm.TexteAide = GetTexte(d);
        }
    }

    private static void Element_MouseLeave(object sender, MouseEventArgs e)
    {
        if (sender is DependencyObject d && Window.GetWindow(d) is { DataContext: MainViewModel mainVm })
        {
            mainVm.TexteAide = string.Empty;
        }
    }
}
