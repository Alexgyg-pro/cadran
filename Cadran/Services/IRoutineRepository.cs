using Cadran.Models;

namespace Cadran.Services;

public interface IRoutineRepository
{
    IReadOnlyList<Routine> Routines { get; }

    event Action? Changed;

    void ChargerDepuis(IEnumerable<Routine> routines);

    /// <summary>Ajoute la routine en fin de liste (son Ordre est attribué ici).</summary>
    Routine Ajouter(Routine routine);

    /// <summary>Remplace le contenu éditable de la routine de même Id (l'Ordre et le commentaire sont conservés).</summary>
    void Modifier(Routine donnees);

    void DefinirCommentaire(Guid id, string? commentaire);

    void Supprimer(Guid id);

    /// <summary>Remet en place une routine supprimée, avec son Ordre d'origine
    /// (annulation d'une suppression / rétablissement d'un ajout). Sans effet si une
    /// routine de même Id existe déjà.</summary>
    void Reinserer(Routine routine);
}
