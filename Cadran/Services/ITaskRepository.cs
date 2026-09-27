using Cadran.Models;

namespace Cadran.Services;

public interface ITaskRepository
{
    IReadOnlyList<TaskNode> Taches { get; }

    event Action? Changed;

    void ChargerDepuis(IEnumerable<TaskNode> taches);

    TaskNode AjouterTacheRacine(string titre);
    TaskNode AjouterSousTache(Guid parentId, string titre);

    void RenommerTache(Guid id, string titre);
    void DefinirEcheance(Guid id, DateTime? echeance);

    void DefinirStatut(Guid id, Statut statut);
    Quadrant? DefinirQuadrant(Guid id, Quadrant? quadrant);

    void ArchiverTache(Guid id);
    void ViderCorbeille();
}
