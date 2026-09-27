using Cadran.Models;

namespace Cadran.Services;

/// <summary>
/// Enveloppe de sérialisation du fichier JSON. Le champ Version est réservé
/// pour une future migration de format (aucune logique de migration en V1).
/// </summary>
public class PersistedStore
{
    public int Version { get; set; } = 1;
    public List<TaskNode> Taches { get; set; } = new();
}
