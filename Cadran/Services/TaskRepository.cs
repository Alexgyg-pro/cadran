using Cadran.Models;

namespace Cadran.Services;

/// <summary>
/// Source de vérité en mémoire des tâches et de toutes les règles métier
/// (profondeur max, cascade de statut, archivage). Ne dépend d'aucune classe WPF.
/// </summary>
public class TaskRepository : ITaskRepository
{
    private readonly List<TaskNode> _taches = new();

    public IReadOnlyList<TaskNode> Taches => _taches;

    public event Action? Changed;

    public void ChargerDepuis(IEnumerable<TaskNode> taches)
    {
        _taches.Clear();
        _taches.AddRange(taches);
        // Chargement initial : pas une mutation utilisateur, pas d'événement Changed.
    }

    public TaskNode AjouterTacheRacine(string titre)
    {
        var node = new TaskNode { Titre = titre, Ordre = ProchainOrdre() };
        _taches.Add(node);
        Changed?.Invoke();
        return node;
    }

    public TaskNode AjouterSousTache(Guid parentId, string titre)
    {
        var parent = TrouverOuThrow(parentId);
        if (parent.ParentId is not null)
        {
            throw new InvalidOperationException(
                "Profondeur maximale atteinte : une sous-tâche ne peut pas avoir de sous-tâche.");
        }

        var node = new TaskNode { Titre = titre, ParentId = parentId, Ordre = ProchainOrdre() };
        _taches.Add(node);
        Changed?.Invoke();
        return node;
    }

    /// <summary>
    /// Déplace <paramref name="idDeplace"/> juste avant ou juste après
    /// <paramref name="idCible"/>, au sein de leur fratrie commune (même ParentId). Ne
    /// fait rien si les deux nœuds n'ont pas le même parent : le réordonnancement ne
    /// modifie jamais la hiérarchie, seulement la séquence au sein d'une même fratrie.
    /// </summary>
    public void Reordonner(Guid idDeplace, Guid idCible, bool avant)
    {
        var deplace = TrouverOuThrow(idDeplace);
        var cible = TrouverOuThrow(idCible);

        if (deplace.Id == cible.Id || deplace.ParentId != cible.ParentId)
        {
            return;
        }

        var freres = _taches
            .Where(t => t.ParentId == cible.ParentId && t.Statut != Statut.Archive && t.Id != deplace.Id)
            .OrderBy(t => t.Ordre)
            .ToList();

        var indexCible = freres.FindIndex(t => t.Id == cible.Id);
        double? ordreAvant;
        double? ordreApres;

        if (avant)
        {
            ordreApres = cible.Ordre;
            ordreAvant = indexCible > 0 ? freres[indexCible - 1].Ordre : null;
        }
        else
        {
            ordreAvant = cible.Ordre;
            ordreApres = indexCible < freres.Count - 1 ? freres[indexCible + 1].Ordre : null;
        }

        deplace.Ordre = (ordreAvant, ordreApres) switch
        {
            (double a, double b) => (a + b) / 2,
            (double a, null) => a + 1,
            (null, double b) => b - 1,
            _ => 0
        };

        Changed?.Invoke();
    }

    private double ProchainOrdre() => _taches.Count == 0 ? 0 : _taches.Max(t => t.Ordre) + 1024;

    public void RenommerTache(Guid id, string titre)
    {
        TrouverOuThrow(id).Titre = titre;
        Changed?.Invoke();
    }

    public void DefinirEcheance(Guid id, DateTime? echeance)
    {
        TrouverOuThrow(id).DateEcheance = echeance;
        Changed?.Invoke();
    }

    public void DefinirCommentaire(Guid id, string? commentaire)
    {
        TrouverOuThrow(id).Commentaire = commentaire;
        Changed?.Invoke();
    }

    public void DefinirStatut(Guid id, Statut statut)
    {
        if (statut == Statut.Archive)
        {
            throw new ArgumentException(
                "Utiliser ArchiverTache pour archiver une tâche.", nameof(statut));
        }

        var node = TrouverOuThrow(id);
        node.Statut = statut;

        if (statut == Statut.Fait)
        {
            // Cascade descendante : tous les descendants passent "Fait".
            foreach (var descendant in ObtenirDescendants(id).ToList())
            {
                if (descendant.Statut != Statut.Archive)
                {
                    descendant.Statut = Statut.Fait;
                }
            }
        }
        else
        {
            // Cascade ascendante : un nœud "Fait" ne peut jamais avoir d'enfant "À faire".
            foreach (var ancetre in ObtenirAncetres(node).ToList())
            {
                ancetre.Statut = Statut.AFaire;
            }
        }

        Changed?.Invoke();
    }

    public IReadOnlyDictionary<Guid, Quadrant?> DefinirQuadrant(Guid id, Quadrant? quadrant)
    {
        var node = TrouverOuThrow(id);
        var resultats = new Dictionary<Guid, Quadrant?>();

        if (node.Quadrant != quadrant)
        {
            resultats[node.Id] = node.Quadrant;
            node.Quadrant = quadrant;
        }

        if (node.ParentId is null)
        {
            // Cascade : les sous-tâches actives (non archivées) suivent leur tâche racine.
            foreach (var enfant in _taches.Where(t => t.ParentId == id && t.Statut != Statut.Archive))
            {
                if (enfant.Quadrant != quadrant)
                {
                    resultats[enfant.Id] = enfant.Quadrant;
                    enfant.Quadrant = quadrant;
                }
            }
        }

        if (resultats.Count > 0)
        {
            Changed?.Invoke();
        }

        return resultats;
    }

    public void RestaurerQuadrants(IReadOnlyDictionary<Guid, Quadrant?> valeurs)
    {
        if (valeurs.Count == 0)
        {
            return;
        }

        foreach (var (id, quadrant) in valeurs)
        {
            var node = _taches.FirstOrDefault(t => t.Id == id);
            if (node is not null)
            {
                node.Quadrant = quadrant;
            }
        }

        Changed?.Invoke();
    }

    public void ArchiverTache(Guid id)
    {
        var node = TrouverOuThrow(id);
        if (node.Statut != Statut.Fait)
        {
            throw new InvalidOperationException("Seule une tâche « Fait » peut être archivée.");
        }

        node.Statut = Statut.Archive;
        foreach (var descendant in ObtenirDescendants(id).ToList())
        {
            descendant.Statut = Statut.Archive;
        }

        Changed?.Invoke();
    }

    public void RestaurerDepuisArchive(Guid id)
    {
        var node = TrouverOuThrow(id);
        if (node.Statut != Statut.Archive)
        {
            throw new InvalidOperationException("Seule une tâche archivée peut être restaurée.");
        }

        node.Statut = Statut.Fait;
        foreach (var descendant in ObtenirDescendants(id).ToList())
        {
            if (descendant.Statut == Statut.Archive)
            {
                descendant.Statut = Statut.Fait;
            }
        }

        Changed?.Invoke();
    }

    public void SupprimerDefinitivement(Guid id)
    {
        var aSupprimer = new HashSet<Guid> { TrouverOuThrow(id).Id };
        foreach (var descendant in ObtenirDescendants(id))
        {
            aSupprimer.Add(descendant.Id);
        }

        _taches.RemoveAll(t => aSupprimer.Contains(t.Id));
        Changed?.Invoke();
    }

    public void ViderArchive()
    {
        var aSupprimer = _taches
            .Where(t => t.Statut == Statut.Archive)
            .Select(t => t.Id)
            .ToHashSet();

        if (aSupprimer.Count == 0)
        {
            return;
        }

        _taches.RemoveAll(t => aSupprimer.Contains(t.Id));
        Changed?.Invoke();
    }

    private TaskNode TrouverOuThrow(Guid id) =>
        _taches.FirstOrDefault(t => t.Id == id)
        ?? throw new InvalidOperationException($"Tâche introuvable : {id}");

    private IEnumerable<TaskNode> ObtenirDescendants(Guid id)
    {
        foreach (var enfant in _taches.Where(t => t.ParentId == id))
        {
            yield return enfant;
            foreach (var petitEnfant in ObtenirDescendants(enfant.Id))
            {
                yield return petitEnfant;
            }
        }
    }

    private IEnumerable<TaskNode> ObtenirAncetres(TaskNode node)
    {
        var courant = node;
        while (courant.ParentId is Guid parentId)
        {
            var parent = _taches.FirstOrDefault(t => t.Id == parentId);
            if (parent is null)
            {
                yield break;
            }

            yield return parent;
            courant = parent;
        }
    }
}
