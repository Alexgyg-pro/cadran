using Cadran.Models;

namespace Cadran.Services;

/// <summary>Source de vérité en mémoire des routines. Indépendant de TaskRepository :
/// une routine n'est pas une tâche (pas de hiérarchie, de statut ni de quadrant).</summary>
public class RoutineRepository : IRoutineRepository
{
    private readonly List<Routine> _routines = new();

    public IReadOnlyList<Routine> Routines => _routines;

    public event Action? Changed;

    public void ChargerDepuis(IEnumerable<Routine> routines)
    {
        _routines.Clear();
        _routines.AddRange(routines);
        // Chargement initial : pas une mutation utilisateur, pas d'événement Changed.
    }

    public Routine Ajouter(Routine routine)
    {
        if (_routines.Any(r => r.Id == routine.Id))
        {
            throw new InvalidOperationException($"Routine déjà existante : {routine.Id}");
        }

        routine.Ordre = _routines.Count == 0 ? 0 : _routines.Max(r => r.Ordre) + 1024;
        _routines.Add(routine);
        Changed?.Invoke();
        return routine;
    }

    public void Modifier(Routine donnees)
    {
        var cible = TrouverOuThrow(donnees.Id);
        cible.Titre = donnees.Titre;
        cible.Intervalle = donnees.Intervalle;
        cible.Unite = donnees.Unite;
        cible.Ancrage = donnees.Ancrage;
        cible.AncrageValeur = donnees.AncrageValeur;
        cible.Importance = donnees.Importance;
        cible.Qualite = donnees.Qualite;
        Changed?.Invoke();
    }

    public void DefinirCommentaire(Guid id, string? commentaire)
    {
        TrouverOuThrow(id).Commentaire = commentaire;
        Changed?.Invoke();
    }

    public void Supprimer(Guid id)
    {
        _routines.Remove(TrouverOuThrow(id));
        Changed?.Invoke();
    }

    public void Reinserer(Routine routine)
    {
        if (_routines.Any(r => r.Id == routine.Id))
        {
            return;
        }

        _routines.Add(routine.Clone());
        Changed?.Invoke();
    }

    private Routine TrouverOuThrow(Guid id) =>
        _routines.FirstOrDefault(r => r.Id == id)
        ?? throw new InvalidOperationException($"Routine introuvable : {id}");
}
