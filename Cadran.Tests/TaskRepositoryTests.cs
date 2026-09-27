using Cadran.Models;
using Cadran.Services;

namespace Cadran.Tests;

public class TaskRepositoryTests
{
    [Fact]
    public void AjouterSousTache_SurUneSousTache_Leve()
    {
        var repo = new TaskRepository();
        var racine = repo.AjouterTacheRacine("Racine");
        var sousTache = repo.AjouterSousTache(racine.Id, "Sous-tâche");

        Assert.Throws<InvalidOperationException>(() => repo.AjouterSousTache(sousTache.Id, "Trop profond"));
    }

    [Fact]
    public void DefinirStatutFait_CascadeVersLesDescendants()
    {
        var repo = new TaskRepository();
        var racine = repo.AjouterTacheRacine("Racine");
        var enfant1 = repo.AjouterSousTache(racine.Id, "Enfant 1");
        var enfant2 = repo.AjouterSousTache(racine.Id, "Enfant 2");

        repo.DefinirStatut(racine.Id, Statut.Fait);

        Assert.Equal(Statut.Fait, repo.Taches.Single(t => t.Id == enfant1.Id).Statut);
        Assert.Equal(Statut.Fait, repo.Taches.Single(t => t.Id == enfant2.Id).Statut);
    }

    [Fact]
    public void RepasserEnfantAFaire_FaitRemonterLeParentAFaire()
    {
        var repo = new TaskRepository();
        var racine = repo.AjouterTacheRacine("Racine");
        var enfant = repo.AjouterSousTache(racine.Id, "Enfant");

        repo.DefinirStatut(racine.Id, Statut.Fait);
        repo.DefinirStatut(enfant.Id, Statut.AFaire);

        Assert.Equal(Statut.AFaire, repo.Taches.Single(t => t.Id == racine.Id).Statut);
        Assert.Equal(Statut.AFaire, repo.Taches.Single(t => t.Id == enfant.Id).Statut);
    }

    [Fact]
    public void UnNoeudFait_NePeutJamaisAvoirUnEnfantAFaire()
    {
        var repo = new TaskRepository();
        var racine = repo.AjouterTacheRacine("Racine");
        var enfant1 = repo.AjouterSousTache(racine.Id, "Enfant 1");
        var enfant2 = repo.AjouterSousTache(racine.Id, "Enfant 2");

        repo.DefinirStatut(racine.Id, Statut.Fait);
        repo.DefinirStatut(enfant1.Id, Statut.AFaire);

        // enfant2 doit rester Fait, mais la racine (leur parent commun) repasse à faire.
        Assert.Equal(Statut.AFaire, repo.Taches.Single(t => t.Id == racine.Id).Statut);
        Assert.Equal(Statut.AFaire, repo.Taches.Single(t => t.Id == enfant1.Id).Statut);
        Assert.Equal(Statut.Fait, repo.Taches.Single(t => t.Id == enfant2.Id).Statut);
    }

    [Fact]
    public void DefinirQuadrant_NeModifieJamaisLeParentId()
    {
        var repo = new TaskRepository();
        var racine = repo.AjouterTacheRacine("Racine");
        var enfant = repo.AjouterSousTache(racine.Id, "Enfant");

        repo.DefinirQuadrant(enfant.Id, Quadrant.UrgentImportant);

        var enfantMisAJour = repo.Taches.Single(t => t.Id == enfant.Id);
        Assert.Equal(racine.Id, enfantMisAJour.ParentId);
        Assert.Equal(Quadrant.UrgentImportant, enfantMisAJour.Quadrant);
    }

    [Fact]
    public void DefinirQuadrant_RetourneLAncienneValeur()
    {
        var repo = new TaskRepository();
        var tache = repo.AjouterTacheRacine("Tâche");
        repo.DefinirQuadrant(tache.Id, Quadrant.UrgentImportant);

        var ancien = repo.DefinirQuadrant(tache.Id, Quadrant.NonUrgentNonImportant);

        Assert.Equal(Quadrant.UrgentImportant, ancien);
    }

    [Fact]
    public void ArchiverTache_SurUneTacheNonFaite_Leve()
    {
        var repo = new TaskRepository();
        var tache = repo.AjouterTacheRacine("Tâche");

        Assert.Throws<InvalidOperationException>(() => repo.ArchiverTache(tache.Id));
    }

    [Fact]
    public void ArchiverTache_CascadeVersLesDescendants()
    {
        var repo = new TaskRepository();
        var racine = repo.AjouterTacheRacine("Racine");
        var enfant = repo.AjouterSousTache(racine.Id, "Enfant");

        repo.DefinirStatut(racine.Id, Statut.Fait);
        repo.ArchiverTache(racine.Id);

        Assert.Equal(Statut.Archive, repo.Taches.Single(t => t.Id == racine.Id).Statut);
        Assert.Equal(Statut.Archive, repo.Taches.Single(t => t.Id == enfant.Id).Statut);
    }

    [Fact]
    public void DefinirStatut_VersArchive_Leve()
    {
        var repo = new TaskRepository();
        var tache = repo.AjouterTacheRacine("Tâche");

        Assert.Throws<ArgumentException>(() => repo.DefinirStatut(tache.Id, Statut.Archive));
    }

    [Fact]
    public void ViderCorbeille_SupprimeDefinitivementLesTachesArchivees()
    {
        var repo = new TaskRepository();
        var racine = repo.AjouterTacheRacine("Racine");
        var enfant = repo.AjouterSousTache(racine.Id, "Enfant");
        var autre = repo.AjouterTacheRacine("Autre tâche");

        repo.DefinirStatut(racine.Id, Statut.Fait);
        repo.ArchiverTache(racine.Id);

        repo.ViderCorbeille();

        Assert.DoesNotContain(repo.Taches, t => t.Id == racine.Id);
        Assert.DoesNotContain(repo.Taches, t => t.Id == enfant.Id);
        Assert.Contains(repo.Taches, t => t.Id == autre.Id);
    }

    [Fact]
    public void Changed_EstDeclencheSurMutationMaisPasAuChargement()
    {
        var repo = new TaskRepository();
        var compteur = 0;
        repo.ChargerDepuis(new[] { new TaskNode { Titre = "Chargée" } });
        repo.Changed += () => compteur++;

        repo.AjouterTacheRacine("Nouvelle");

        Assert.Equal(1, compteur);
        Assert.Equal(2, repo.Taches.Count);
    }
}
