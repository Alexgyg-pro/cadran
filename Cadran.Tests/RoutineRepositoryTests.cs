using Cadran.Models;
using Cadran.Services;

namespace Cadran.Tests;

public class RoutineRepositoryTests
{
    private static Routine Nouvelle(string titre) => new() { Titre = titre };

    [Fact]
    public void Ajouter_AttribueUnOrdreCroissantEtDeclencheChanged()
    {
        var repo = new RoutineRepository();
        var compteur = 0;
        repo.Changed += () => compteur++;

        var a = repo.Ajouter(Nouvelle("A"));
        var b = repo.Ajouter(Nouvelle("B"));

        Assert.True(b.Ordre > a.Ordre);
        Assert.Equal(2, repo.Routines.Count);
        Assert.Equal(2, compteur);
    }

    [Fact]
    public void Modifier_RemplaceLeContenuEtConserveLOrdre()
    {
        var repo = new RoutineRepository();
        var routine = repo.Ajouter(Nouvelle("Ancien"));
        var ordre = routine.Ordre;

        var donnees = routine.Clone();
        donnees.Titre = "Nouveau";
        donnees.Intervalle = 2;
        donnees.Unite = UnitePeriodicite.Mois;
        donnees.Ancrage = TypeAncrage.JourDuMois;
        donnees.AncrageValeur = 5;
        donnees.Importance = ImportanceRoutine.Important;
        donnees.Qualite = QualiteRoutine.BienInstallee;
        donnees.Ordre = 999;
        repo.Modifier(donnees);

        var stockee = repo.Routines.Single();
        Assert.Equal("Nouveau", stockee.Titre);
        Assert.Equal(2, stockee.Intervalle);
        Assert.Equal(UnitePeriodicite.Mois, stockee.Unite);
        Assert.Equal(TypeAncrage.JourDuMois, stockee.Ancrage);
        Assert.Equal(5, stockee.AncrageValeur);
        Assert.Equal(ImportanceRoutine.Important, stockee.Importance);
        Assert.Equal(QualiteRoutine.BienInstallee, stockee.Qualite);
        Assert.Equal(ordre, stockee.Ordre);
    }

    [Fact]
    public void Modifier_RoutineInconnue_Leve()
    {
        var repo = new RoutineRepository();

        Assert.Throws<InvalidOperationException>(() => repo.Modifier(Nouvelle("Fantôme")));
    }

    [Fact]
    public void Supprimer_RetireLaRoutine()
    {
        var repo = new RoutineRepository();
        var routine = repo.Ajouter(Nouvelle("A"));

        repo.Supprimer(routine.Id);

        Assert.Empty(repo.Routines);
    }

    [Fact]
    public void Reinserer_RemetLaRoutineAvecSonOrdreDOrigine()
    {
        var repo = new RoutineRepository();
        repo.Ajouter(Nouvelle("A"));
        var b = repo.Ajouter(Nouvelle("B"));
        var instantane = b.Clone();

        repo.Supprimer(b.Id);
        repo.Reinserer(instantane);

        Assert.Equal(2, repo.Routines.Count);
        Assert.Equal(instantane.Ordre, repo.Routines.Single(r => r.Id == b.Id).Ordre);
    }

    [Fact]
    public void Reinserer_RoutineDejaPresente_NeFaitRien()
    {
        var repo = new RoutineRepository();
        var routine = repo.Ajouter(Nouvelle("A"));
        var compteur = 0;
        repo.Changed += () => compteur++;

        repo.Reinserer(routine);

        Assert.Single(repo.Routines);
        Assert.Equal(0, compteur);
    }

    [Fact]
    public void ChargerDepuis_NeDeclenchePasChanged()
    {
        var repo = new RoutineRepository();
        var compteur = 0;
        repo.Changed += () => compteur++;

        repo.ChargerDepuis(new[] { Nouvelle("A") });

        Assert.Single(repo.Routines);
        Assert.Equal(0, compteur);
    }

    [Fact]
    public void ContenuEgal_IgnoreIdEtOrdre()
    {
        var a = Nouvelle("A");
        var b = a.Clone();
        b.Id = Guid.NewGuid();
        b.Ordre = 42;

        Assert.True(a.ContenuEgal(b));

        b.Qualite = QualiteRoutine.Installee;
        Assert.False(a.ContenuEgal(b));
    }
}

public class RoutineLibellesTests
{
    [Theory]
    [InlineData(1, UnitePeriodicite.Jours, TypeAncrage.Aucun, 0, "Tous les jours")]
    [InlineData(3, UnitePeriodicite.Jours, TypeAncrage.Aucun, 0, "Tous les 3 jours")]
    [InlineData(1, UnitePeriodicite.Semaines, TypeAncrage.Aucun, 0, "Toutes les semaines")]
    [InlineData(1, UnitePeriodicite.Semaines, TypeAncrage.JourSemaine, 1, "Toutes les semaines, le lundi")]
    [InlineData(2, UnitePeriodicite.Semaines, TypeAncrage.JourSemaine, 0, "Toutes les 2 semaines, le dimanche")]
    [InlineData(1, UnitePeriodicite.Mois, TypeAncrage.Aucun, 0, "Tous les mois")]
    [InlineData(1, UnitePeriodicite.Mois, TypeAncrage.JourDuMois, 5, "Tous les mois, le 5")]
    [InlineData(1, UnitePeriodicite.Mois, TypeAncrage.JourDuMois, 1, "Tous les mois, le 1er")]
    [InlineData(1, UnitePeriodicite.Mois, TypeAncrage.SemaineDuMois, 1, "Tous les mois, la 1re semaine")]
    [InlineData(3, UnitePeriodicite.Mois, TypeAncrage.SemaineDuMois, 2, "Tous les 3 mois, la 2e semaine")]
    [InlineData(1, UnitePeriodicite.Mois, TypeAncrage.SemaineDuMois, 5, "Tous les mois, la dernière semaine")]
    public void Periodicite_DecritLaCadenceEtLAncrage(
        int intervalle, UnitePeriodicite unite, TypeAncrage ancrage, int valeur, string attendu)
    {
        var routine = new Routine { Intervalle = intervalle, Unite = unite, Ancrage = ancrage, AncrageValeur = valeur };

        Assert.Equal(attendu, RoutineLibelles.Periodicite(routine));
    }

    [Fact]
    public void Echelles_ontLesLibellesAttendus()
    {
        Assert.Equal(
            new[] { "Facultatif", "Recommandé", "Important" },
            Enum.GetValues<ImportanceRoutine>().Select(RoutineLibelles.Importance));
        Assert.Equal(
            new[] { "Nouvelle", "Récente", "Installée", "Bien installée" },
            Enum.GetValues<QualiteRoutine>().Select(RoutineLibelles.Qualite));
    }
}

public class RoutineCommentaireTests
{
    [Fact]
    public void DefinirCommentaire_MetAJourEtDeclencheChanged()
    {
        var repo = new RoutineRepository();
        var routine = repo.Ajouter(new Routine { Titre = "A" });
        var compteur = 0;
        repo.Changed += () => compteur++;

        repo.DefinirCommentaire(routine.Id, "**Penser** à l'arrosage.");

        Assert.Equal("**Penser** à l'arrosage.", repo.Routines.Single().Commentaire);
        Assert.Equal(1, compteur);
    }

    [Fact]
    public void Modifier_ConserveLeCommentaire()
    {
        var repo = new RoutineRepository();
        var routine = repo.Ajouter(new Routine { Titre = "A" });
        repo.DefinirCommentaire(routine.Id, "Note");

        var donnees = routine.Clone();
        donnees.Titre = "B";
        donnees.Commentaire = null;   // ex. instantané pris avant la saisie du commentaire
        repo.Modifier(donnees);

        Assert.Equal("B", repo.Routines.Single().Titre);
        Assert.Equal("Note", repo.Routines.Single().Commentaire);
    }
}
