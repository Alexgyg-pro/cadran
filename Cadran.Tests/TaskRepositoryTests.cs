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
    public void DefinirCommentaire_MetAJourLeCommentaireEtDeclencheChanged()
    {
        var repo = new TaskRepository();
        var tache = repo.AjouterTacheRacine("Tâche");
        var compteur = 0;
        repo.Changed += () => compteur++;

        repo.DefinirCommentaire(tache.Id, "**Important** : _voir_ le client avant vendredi.");

        Assert.Equal("**Important** : _voir_ le client avant vendredi.", repo.Taches.Single(t => t.Id == tache.Id).Commentaire);
        Assert.Equal(1, compteur);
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

        var anciens = repo.DefinirQuadrant(tache.Id, Quadrant.NonUrgentNonImportant);

        Assert.Equal(Quadrant.UrgentImportant, anciens[tache.Id]);
    }

    [Fact]
    public void DefinirQuadrant_SurUneRacine_CascadeVersLesSousTachesActives()
    {
        var repo = new TaskRepository();
        var racine = repo.AjouterTacheRacine("Racine");
        var enfant1 = repo.AjouterSousTache(racine.Id, "Enfant 1");
        var enfant2 = repo.AjouterSousTache(racine.Id, "Enfant 2");

        repo.DefinirQuadrant(racine.Id, Quadrant.UrgentImportant);

        Assert.Equal(Quadrant.UrgentImportant, repo.Taches.Single(t => t.Id == racine.Id).Quadrant);
        Assert.Equal(Quadrant.UrgentImportant, repo.Taches.Single(t => t.Id == enfant1.Id).Quadrant);
        Assert.Equal(Quadrant.UrgentImportant, repo.Taches.Single(t => t.Id == enfant2.Id).Quadrant);
    }

    [Fact]
    public void DefinirQuadrant_SurUneRacine_NeCascadePasVersLesSousTachesArchivees()
    {
        var repo = new TaskRepository();
        var racine = repo.AjouterTacheRacine("Racine");
        var enfant = repo.AjouterSousTache(racine.Id, "Enfant");
        repo.DefinirStatut(enfant.Id, Statut.Fait);
        repo.ArchiverTache(enfant.Id);

        repo.DefinirQuadrant(racine.Id, Quadrant.UrgentImportant);

        Assert.Null(repo.Taches.Single(t => t.Id == enfant.Id).Quadrant);
    }

    [Fact]
    public void DefinirQuadrant_SurUneSousTache_NeCascadePasVersLesFreresNiLeParent()
    {
        var repo = new TaskRepository();
        var racine = repo.AjouterTacheRacine("Racine");
        var enfant1 = repo.AjouterSousTache(racine.Id, "Enfant 1");
        var enfant2 = repo.AjouterSousTache(racine.Id, "Enfant 2");

        repo.DefinirQuadrant(enfant1.Id, Quadrant.UrgentImportant);

        Assert.Null(repo.Taches.Single(t => t.Id == racine.Id).Quadrant);
        Assert.Null(repo.Taches.Single(t => t.Id == enfant2.Id).Quadrant);
    }

    [Fact]
    public void RestaurerQuadrants_RetablitLesValeursSansCascader()
    {
        var repo = new TaskRepository();
        var racine = repo.AjouterTacheRacine("Racine");
        var enfant = repo.AjouterSousTache(racine.Id, "Enfant");
        repo.DefinirQuadrant(racine.Id, Quadrant.UrgentImportant);

        repo.RestaurerQuadrants(new Dictionary<Guid, Quadrant?> { [racine.Id] = null });

        Assert.Null(repo.Taches.Single(t => t.Id == racine.Id).Quadrant);
        // Pas de cascade : l'enfant, déjà classé par la cascade précédente, n'est pas touché.
        Assert.Equal(Quadrant.UrgentImportant, repo.Taches.Single(t => t.Id == enfant.Id).Quadrant);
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
    public void ViderArchive_SupprimeDefinitivementLesTachesArchivees()
    {
        var repo = new TaskRepository();
        var racine = repo.AjouterTacheRacine("Racine");
        var enfant = repo.AjouterSousTache(racine.Id, "Enfant");
        var autre = repo.AjouterTacheRacine("Autre tâche");

        repo.DefinirStatut(racine.Id, Statut.Fait);
        repo.ArchiverTache(racine.Id);

        repo.ViderArchive();

        Assert.DoesNotContain(repo.Taches, t => t.Id == racine.Id);
        Assert.DoesNotContain(repo.Taches, t => t.Id == enfant.Id);
        Assert.Contains(repo.Taches, t => t.Id == autre.Id);
    }

    [Fact]
    public void RestaurerDepuisArchive_SurUneTacheNonArchivee_Leve()
    {
        var repo = new TaskRepository();
        var tache = repo.AjouterTacheRacine("Tâche");

        Assert.Throws<InvalidOperationException>(() => repo.RestaurerDepuisArchive(tache.Id));
    }

    [Fact]
    public void RestaurerDepuisArchive_RemetLaTacheEtSesDescendantsAFait()
    {
        var repo = new TaskRepository();
        var racine = repo.AjouterTacheRacine("Racine");
        var enfant = repo.AjouterSousTache(racine.Id, "Enfant");
        repo.DefinirStatut(racine.Id, Statut.Fait);
        repo.ArchiverTache(racine.Id);

        repo.RestaurerDepuisArchive(racine.Id);

        Assert.Equal(Statut.Fait, repo.Taches.Single(t => t.Id == racine.Id).Statut);
        Assert.Equal(Statut.Fait, repo.Taches.Single(t => t.Id == enfant.Id).Statut);
    }

    [Fact]
    public void SupprimerDefinitivement_SupprimeLaTacheEtSesDescendantsQuelQueSoitLeStatut()
    {
        var repo = new TaskRepository();
        var racine = repo.AjouterTacheRacine("Racine");
        var enfant = repo.AjouterSousTache(racine.Id, "Enfant");
        var autre = repo.AjouterTacheRacine("Autre tâche");

        // Ni la racine ni l'enfant ne sont "Fait" : ArchiverTache serait refusé ici,
        // mais SupprimerDefinitivement doit fonctionner quel que soit le statut.
        repo.SupprimerDefinitivement(racine.Id);

        Assert.DoesNotContain(repo.Taches, t => t.Id == racine.Id);
        Assert.DoesNotContain(repo.Taches, t => t.Id == enfant.Id);
        Assert.Contains(repo.Taches, t => t.Id == autre.Id);
    }

    [Fact]
    public void AjouterTacheRacine_AssigneUnOrdreCroissant()
    {
        var repo = new TaskRepository();
        var premiere = repo.AjouterTacheRacine("Première");
        var seconde = repo.AjouterTacheRacine("Seconde");

        Assert.True(seconde.Ordre > premiere.Ordre);
    }

    [Fact]
    public void Reordonner_PlaceLeNoeudAvantLaCible()
    {
        var repo = new TaskRepository();
        var a = repo.AjouterTacheRacine("A");
        var b = repo.AjouterTacheRacine("B");
        var c = repo.AjouterTacheRacine("C");

        // Ordre initial : A, B, C. On déplace C juste avant B → A, C, B.
        repo.Reordonner(c.Id, b.Id, avant: true);

        var ordonnes = repo.Taches.OrderBy(t => t.Ordre).Select(t => t.Titre).ToList();
        Assert.Equal(new[] { "A", "C", "B" }, ordonnes);
    }

    [Fact]
    public void Reordonner_PlaceLeNoeudApresLaCible()
    {
        var repo = new TaskRepository();
        var a = repo.AjouterTacheRacine("A");
        var b = repo.AjouterTacheRacine("B");
        var c = repo.AjouterTacheRacine("C");

        // Ordre initial : A, B, C. On déplace A juste après B → B, A, C.
        repo.Reordonner(a.Id, b.Id, avant: false);

        var ordonnes = repo.Taches.OrderBy(t => t.Ordre).Select(t => t.Titre).ToList();
        Assert.Equal(new[] { "B", "A", "C" }, ordonnes);
    }

    [Fact]
    public void Reordonner_EntreDeuxParentsDifferents_NeFaitRien()
    {
        var repo = new TaskRepository();
        var racine1 = repo.AjouterTacheRacine("Racine 1");
        var racine2 = repo.AjouterTacheRacine("Racine 2");
        var enfant1 = repo.AjouterSousTache(racine1.Id, "Enfant 1");
        var enfant2 = repo.AjouterSousTache(racine2.Id, "Enfant 2");
        var ordreInitial = enfant1.Ordre;

        repo.Reordonner(enfant1.Id, enfant2.Id, avant: true);

        Assert.Equal(ordreInitial, repo.Taches.Single(t => t.Id == enfant1.Id).Ordre);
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
