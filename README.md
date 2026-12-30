# Cadran

Application desktop Windows (WPF, .NET 10) implémentant la matrice
d'Eisenhower : priorisation des tâches en 4 quadrants (urgent/important),
avec sous-tâches, échéances, commentaires markdown, et une ToDoList pour
les tâches non classées. Voir [PLAN.md](PLAN.md) pour le cadrage complet
et [BACKLOG.md](BACKLOG.md) pour l'historique des évolutions.

## Prérequis (développement uniquement)

- [SDK .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0)
- Windows (l'application est en WPF, Windows uniquement)

Vérifier que le SDK est installé :
```powershell
dotnet --version
```
Doit afficher une version `8.x`.

## Lancer la version de développement

Depuis la racine du dépôt :
```powershell
dotnet run --project Cadran
```

Les données sont alors enregistrées dans `%LOCALAPPDATA%\Cadran\cadran-data.json`
(même emplacement qu'une version installée — attention si une version
installée est aussi utilisée, elles partagent les mêmes données).

## Lancer les tests

```powershell
dotnet test
```

## Publier une version autonome (sans dépendance à .NET installé)

```powershell
dotnet publish Cadran/Cadran.csproj -c Release
```

Produit un exécutable unique autonome dans
`Cadran\bin\Release\net10.0-windows\win-x64\publish\Cadran.exe` — aucune
installation de .NET requise sur la machine cible. Peut être copié
directement dans `Program Files` (voir `AIPLAN.md`, non versionné, pour
les commandes de copie utilisées jusqu'ici).

## Structure du projet

- `Cadran/` — code de l'application (MVVM : `Models`, `Services`,
  `ViewModels`, `Views`, `Behaviors`).
- `Cadran.Tests/` — tests xUnit de la logique métier (`TaskRepository`).
- `PLAN.md` — cadrage initial (architecture, modèle de données, UX).
- `BACKLOG.md` — user stories, par ordre chronologique inverse.
- `CLAUDE.md` — ligne de conduite de conception (sobriété visuelle,
  interactions par menu contextuel plutôt que par boutons).

## Workflow Git

`main` : code stable, mis à jour uniquement par release explicite depuis
`develop`. `develop` : branche d'intégration, reste locale (non poussée).
