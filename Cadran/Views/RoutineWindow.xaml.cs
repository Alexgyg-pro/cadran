using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Cadran.Models;

namespace Cadran.Views;

/// <summary>Fenêtre modale de création / modification d'une routine. Le résultat n'est
/// exposé (Resultat) que si l'utilisateur valide par OK ; la routine d'origine n'est
/// jamais modifiée directement.</summary>
public partial class RoutineWindow : Window
{
    private sealed record Choix(string Libelle, int Valeur);

    private const int Aucun = -1;

    private readonly Routine _routine;
    private bool _initialisation = true;

    public RoutineWindow(Routine? existante)
    {
        InitializeComponent();

        _routine = existante ?? new Routine();
        Title = existante is null ? "Nouvelle routine" : "Modifier la routine";

        UniteCombo.ItemsSource = new[]
        {
            new Choix("jour(s)", (int)UnitePeriodicite.Jours),
            new Choix("semaine(s)", (int)UnitePeriodicite.Semaines),
            new Choix("mois", (int)UnitePeriodicite.Mois)
        };
        ImportanceCombo.ItemsSource = Enum.GetValues<ImportanceRoutine>()
            .Select(i => new Choix(RoutineLibelles.Importance(i), (int)i)).ToList();
        QualiteCombo.ItemsSource = Enum.GetValues<QualiteRoutine>()
            .Select(q => new Choix(RoutineLibelles.Qualite(q), (int)q)).ToList();

        TitreBox.Text = _routine.Titre;
        CommentaireBox.Text = _routine.Commentaire ?? string.Empty;
        IntervalleBox.Text = _routine.Intervalle.ToString();
        Selectionner(UniteCombo, (int)_routine.Unite);
        Selectionner(ImportanceCombo, (int)_routine.Importance);
        Selectionner(QualiteCombo, (int)_routine.Qualite);

        ConstruireAncrage();
        Selectionner(AncrageValeurCombo, _routine.Ancrage == TypeAncrage.Aucun ? Aucun : _routine.AncrageValeur);

        _initialisation = false;
        MettreAJourOk();
        TitreBox.Focus();
        TitreBox.SelectAll();
    }

    /// <summary>Routine validée (valide uniquement si ShowDialog() a retourné true).</summary>
    public Routine Resultat { get; private set; } = null!;

    private UnitePeriodicite Unite => (UnitePeriodicite)Valeur(UniteCombo);

    private static int Valeur(ComboBox combo) => ((Choix)combo.SelectedItem).Valeur;

    private static void Selectionner(ComboBox combo, int valeur)
    {
        if (combo.ItemsSource is null)
        {
            return;   // ex. ancrage d'une routine en jours : aucun choix à sélectionner
        }

        var choix = combo.ItemsSource.Cast<Choix>().ToList();
        combo.SelectedItem = choix.FirstOrDefault(c => c.Valeur == valeur) ?? choix.First();
    }

    /// <summary>Reconstruit les choix d'ancrage selon l'unité : aucun pour les jours, un
    /// jour de la semaine pour les semaines, un jour ou une semaine du mois pour les mois.</summary>
    private void ConstruireAncrage()
    {
        switch (Unite)
        {
            case UnitePeriodicite.Jours:
                AncragePanel.Visibility = Visibility.Collapsed;
                break;

            case UnitePeriodicite.Semaines:
                AncragePanel.Visibility = Visibility.Visible;
                AncrageTypeCombo.Visibility = Visibility.Collapsed;
                AncrageTypeCombo.ItemsSource = new[] { new Choix(string.Empty, (int)TypeAncrage.JourSemaine) };
                AncrageTypeCombo.SelectedIndex = 0;
                AncrageValeurCombo.Visibility = Visibility.Visible;
                AncrageValeurCombo.ItemsSource = new[] { new Choix("(aucun)", Aucun) }
                    .Concat(new[] { 1, 2, 3, 4, 5, 6, 0 }   // lundi → dimanche
                        .Select(j => new Choix(RoutineLibelles.JourSemaine(j), j)))
                    .ToList();
                AncrageValeurCombo.SelectedIndex = 0;
                break;

            default:
                AncragePanel.Visibility = Visibility.Visible;
                AncrageTypeCombo.Visibility = Visibility.Visible;
                AncrageTypeCombo.ItemsSource = new[]
                {
                    new Choix("(aucun)", (int)TypeAncrage.Aucun),
                    new Choix("Jour du mois", (int)TypeAncrage.JourDuMois),
                    new Choix("Semaine du mois", (int)TypeAncrage.SemaineDuMois)
                };
                Selectionner(AncrageTypeCombo, _routine.Unite == UnitePeriodicite.Mois ? (int)_routine.Ancrage : 0);
                ConstruireValeursMois();
                break;
        }
    }

    private void ConstruireValeursMois()
    {
        var type = (TypeAncrage)Valeur(AncrageTypeCombo);
        switch (type)
        {
            case TypeAncrage.JourDuMois:
                AncrageValeurCombo.Visibility = Visibility.Visible;
                AncrageValeurCombo.ItemsSource = Enumerable.Range(1, 31)
                    .Select(j => new Choix($"Le {RoutineLibelles.JourDuMois(j)}", j)).ToList();
                break;

            case TypeAncrage.SemaineDuMois:
                AncrageValeurCombo.Visibility = Visibility.Visible;
                AncrageValeurCombo.ItemsSource = Enumerable.Range(1, 5)
                    .Select(n => new Choix(
                        n == RoutineLibelles.DerniereSemaine
                            ? "Dernière semaine"
                            : $"{RoutineLibelles.SemaineDuMois(n)} semaine", n)).ToList();
                break;

            default:
                AncrageValeurCombo.Visibility = Visibility.Collapsed;
                AncrageValeurCombo.ItemsSource = new[] { new Choix(string.Empty, Aucun) };
                break;
        }

        AncrageValeurCombo.SelectedIndex = 0;
    }

    private void UniteCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_initialisation)
        {
            return;
        }

        // Changer d'unité invalide l'ancrage précédent : on repart de "aucun".
        _routine.Ancrage = TypeAncrage.Aucun;
        ConstruireAncrage();
    }

    private void AncrageTypeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_initialisation || AncrageTypeCombo.SelectedItem is null)
        {
            return;
        }

        ConstruireValeursMois();
    }

    private void Intervalle_PreviewTextInput(object sender, TextCompositionEventArgs e) =>
        e.Handled = !e.Text.All(char.IsDigit);

    private void Saisie_Changed(object sender, TextChangedEventArgs e) => MettreAJourOk();

    private bool IntervalleValide(out int intervalle) =>
        int.TryParse(IntervalleBox.Text, out intervalle) && intervalle >= 1;

    private void MettreAJourOk()
    {
        if (_initialisation)
        {
            return;
        }

        OkBouton.IsEnabled = !string.IsNullOrWhiteSpace(TitreBox.Text) && IntervalleValide(out _);
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        if (!IntervalleValide(out var intervalle))
        {
            return;
        }

        var resultat = _routine.Clone();
        resultat.Titre = TitreBox.Text.Trim();
        resultat.Intervalle = intervalle;
        resultat.Unite = Unite;
        resultat.Commentaire = string.IsNullOrWhiteSpace(CommentaireBox.Text) ? null : CommentaireBox.Text;
        resultat.Importance = (ImportanceRoutine)Valeur(ImportanceCombo);
        resultat.Qualite = (QualiteRoutine)Valeur(QualiteCombo);

        var valeur = AncrageValeurCombo.SelectedItem is Choix choix ? choix.Valeur : Aucun;
        (resultat.Ancrage, resultat.AncrageValeur) = Unite switch
        {
            UnitePeriodicite.Semaines when valeur != Aucun => (TypeAncrage.JourSemaine, valeur),
            UnitePeriodicite.Mois when valeur != Aucun
                && (TypeAncrage)Valeur(AncrageTypeCombo) is var type and not TypeAncrage.Aucun => (type, valeur),
            _ => (TypeAncrage.Aucun, 0)
        };

        Resultat = resultat;
        DialogResult = true;
    }
}
