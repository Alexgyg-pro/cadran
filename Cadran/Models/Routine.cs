namespace Cadran.Models;

public class Routine
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Titre { get; set; } = string.Empty;

    /// <summary>Périodicité : "tous les <see cref="Intervalle"/> <see cref="Unite"/>".</summary>
    public int Intervalle { get; set; } = 1;
    public UnitePeriodicite Unite { get; set; } = UnitePeriodicite.Semaines;

    /// <summary>Point d'ancrage de la périodicité (le lundi, le 5 du mois, la première
    /// semaine du mois…).</summary>
    public TypeAncrage Ancrage { get; set; } = TypeAncrage.Aucun;
    public int AncrageValeur { get; set; }

    public ImportanceRoutine Importance { get; set; } = ImportanceRoutine.Recommande;
    public QualiteRoutine Qualite { get; set; } = QualiteRoutine.Nouvelle;

    /// <summary>Note markdown libre, comme pour une tâche. Hors de ContenuEgal et de
    /// Modifier : elle s'édite à part (DefinirCommentaire), donc annuler une modification
    /// de la routine n'écrase jamais un commentaire saisi depuis.</summary>
    public string? Commentaire { get; set; }

    /// <summary>Ordre d'affichage (ordre de création par défaut).</summary>
    public double Ordre { get; set; }

    public Routine Clone() => (Routine)MemberwiseClone();

    /// <summary>Même contenu éditable (hors Id et Ordre) : sert à ne pas empiler dans
    /// l'historique d'annulation une modification qui n'a rien changé.</summary>
    public bool ContenuEgal(Routine autre) =>
        Titre == autre.Titre
        && Intervalle == autre.Intervalle
        && Unite == autre.Unite
        && Ancrage == autre.Ancrage
        && AncrageValeur == autre.AncrageValeur
        && Importance == autre.Importance
        && Qualite == autre.Qualite;
}
