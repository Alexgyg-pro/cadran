namespace Cadran.Models;

public class TaskNode
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Titre { get; set; } = string.Empty;
    public Guid? ParentId { get; set; }
    public Quadrant? Quadrant { get; set; }
    public Statut Statut { get; set; } = Statut.AFaire;
    public DateTime? DateEcheance { get; set; }
    public string? Commentaire { get; set; }
}
