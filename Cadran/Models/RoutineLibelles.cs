namespace Cadran.Models;

/// <summary>Libellés français des énumérations de routine et description lisible d'une
/// périodicité (ex. "Toutes les 2 semaines, le lundi"). Sans dépendance WPF.</summary>
public static class RoutineLibelles
{
    // Indexé par (int)DayOfWeek : 0 = dimanche.
    private static readonly string[] JoursSemaine =
        { "dimanche", "lundi", "mardi", "mercredi", "jeudi", "vendredi", "samedi" };

    public const int DerniereSemaine = 5;

    public static string JourSemaine(int dayOfWeek) => JoursSemaine[dayOfWeek];

    public static string JourDuMois(int jour) => jour == 1 ? "1er" : jour.ToString();

    public static string SemaineDuMois(int numero) => numero switch
    {
        1 => "1re",
        DerniereSemaine => "dernière",
        _ => $"{numero}e"
    };

    public static string Importance(ImportanceRoutine importance) => importance switch
    {
        ImportanceRoutine.Facultatif => "Facultatif",
        ImportanceRoutine.Recommande => "Recommandé",
        ImportanceRoutine.Important => "Important",
        _ => importance.ToString()
    };

    public static string Qualite(QualiteRoutine qualite) => qualite switch
    {
        QualiteRoutine.Nouvelle => "Nouvelle",
        QualiteRoutine.Recente => "Récente",
        QualiteRoutine.Installee => "Installée",
        QualiteRoutine.BienInstallee => "Bien installée",
        _ => qualite.ToString()
    };

    public static string Periodicite(Routine routine)
    {
        var n = routine.Intervalle;
        var cadence = routine.Unite switch
        {
            UnitePeriodicite.Jours => n == 1 ? "Tous les jours" : $"Tous les {n} jours",
            UnitePeriodicite.Semaines => n == 1 ? "Toutes les semaines" : $"Toutes les {n} semaines",
            _ => n == 1 ? "Tous les mois" : $"Tous les {n} mois"
        };

        var v = routine.AncrageValeur;
        var ancrage = (routine.Unite, routine.Ancrage) switch
        {
            (UnitePeriodicite.Semaines, TypeAncrage.JourSemaine) => $"le {JourSemaine(v)}",
            (UnitePeriodicite.Mois, TypeAncrage.JourDuMois) => $"le {JourDuMois(v)}",
            (UnitePeriodicite.Mois, TypeAncrage.SemaineDuMois) when v == DerniereSemaine => "la dernière semaine",
            (UnitePeriodicite.Mois, TypeAncrage.SemaineDuMois) => $"la {SemaineDuMois(v)} semaine",
            _ => null
        };

        return ancrage is null ? cadence : $"{cadence}, {ancrage}";
    }
}
