using Cadran.Models;

namespace Cadran.Services;

public interface ITaskRepository
{
    IReadOnlyList<TaskNode> Taches { get; }

    event Action? Changed;

    void ChargerDepuis(IEnumerable<TaskNode> taches);

    TaskNode AjouterTacheRacine(string titre);
    TaskNode AjouterSousTache(Guid parentId, string titre);

    /// <summary>Déplace idDeplace juste avant/après idCible, au sein de leur fratrie
    /// commune (même ParentId) ; ne fait rien sinon.</summary>
    void Reordonner(Guid idDeplace, Guid idCible, bool avant);

    void RenommerTache(Guid id, string titre);
    void DefinirEcheance(Guid id, DateTime? echeance);
    void DefinirCommentaire(Guid id, string? commentaire);

    void DefinirStatut(Guid id, Statut statut);

    /// <summary>
    /// Classe le nœud dans <paramref name="quadrant"/>. Si le nœud est une tâche racine,
    /// ses sous-tâches actives (non archivées) suivent automatiquement le même classement.
    /// Retourne, pour chaque nœud effectivement modifié, sa valeur de Quadrant précédente
    /// (utilisé pour construire l'annulation).
    /// </summary>
    IReadOnlyDictionary<Guid, Quadrant?> DefinirQuadrant(Guid id, Quadrant? quadrant);

    /// <summary>
    /// Restaure directement les valeurs de Quadrant fournies, sans cascade. Réservé à
    /// l'annulation/rétablissement d'un DefinirQuadrant précédent.
    /// </summary>
    void RestaurerQuadrants(IReadOnlyDictionary<Guid, Quadrant?> valeurs);

    void ArchiverTache(Guid id);

    /// <summary>Restaure une tâche archivée (et ses descendants archivés) vers "Fait".</summary>
    void RestaurerDepuisArchive(Guid id);

    /// <summary>Supprime définitivement un nœud et ses descendants, quel que soit leur
    /// statut. Utilisé pour corriger une erreur (tâche jamais censée exister) et pour
    /// purger un élément individuel de l'archive.</summary>
    void SupprimerDefinitivement(Guid id);

    void ViderArchive();
}
