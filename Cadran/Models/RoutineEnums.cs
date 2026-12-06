namespace Cadran.Models;

public enum UnitePeriodicite
{
    Jours,
    Semaines,
    Mois
}

/// <summary>Nature du point d'ancrage d'une routine ; la valeur associée est portée par
/// Routine.AncrageValeur. Jours : jamais d'ancrage. Semaines : JourSemaine. Mois :
/// JourDuMois ou SemaineDuMois.</summary>
public enum TypeAncrage
{
    Aucun,
    /// <summary>AncrageValeur = (int)DayOfWeek (0 = dimanche … 6 = samedi).</summary>
    JourSemaine,
    /// <summary>AncrageValeur = 1 à 31.</summary>
    JourDuMois,
    /// <summary>AncrageValeur = 1 à 4 (n-ième semaine du mois), 5 = dernière semaine.</summary>
    SemaineDuMois
}

public enum ImportanceRoutine
{
    Facultatif,
    Recommande,
    Important
}

public enum QualiteRoutine
{
    Nouvelle,
    Recente,
    Installee,
    BienInstallee
}
