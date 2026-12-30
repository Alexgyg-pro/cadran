# PLAN.md — Cadran

Application desktop Windows de priorisation de tâches selon la matrice d'Eisenhower.

Statut du document : **phase de cadrage — en attente de validation PO**.

---

## 1. Objectif et périmètre V1

Une application WPF mono-utilisateur, locale, sans réseau, qui permet de :
- créer des tâches (et sous-tâches, profondeur max 2) ;
- les classer dans un quadrant Eisenhower (Urgent/Important) sans jamais perdre leur position dans l'arborescence ;
- suivre leur statut (À faire / Fait / Archivé) avec des règles de cascade automatiques ;
- les glisser-déposer entre cellules, avec une alternative au clavier/menu ;
- annuler (Ctrl+Z) un reclassement.

Persistance locale en JSON, aucune dépendance à une base de données ni à un service externe.

---

## 2. Stack technique

- **.NET 10**, **WPF** (`net10.0-windows`)
- **CommunityToolkit.Mvvm** (seule dépendance NuGet externe) : fournit `ObservableObject`, `[ObservableProperty]`, `RelayCommand` via générateurs de source — réduit le code répétitif du pattern MVVM sans ajouter de dépendance lourde (maintenu par Microsoft).
- **System.Text.Json** pour la sérialisation (inclus dans le runtime, pas de dépendance supplémentaire).
- Publication **self-contained + single-file** :
  ```xml
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net10.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
    <RuntimeIdentifier>win-x64</RuntimeIdentifier>
    <SelfContained>true</SelfContained>
    <PublishSingleFile>true</PublishSingleFile>
    <PublishTrimmed>false</PublishTrimmed>
    <IncludeNativeLibrariesForSelfExtract>true</IncludeNativeLibrariesForSelfExtract>
  </PropertyGroup>
  ```
  `PublishTrimmed` reste à `false` : le trimming casse le binding WPF par réflexion. Résultat : un `.exe` unique, exécutable sur une machine sans .NET installé.
- Un projet de tests **xUnit** couvrant la logique métier (règles de cascade, profondeur max, non-destructivité du classement) — cette logique est suffisamment subtile (cascade bidirectionnelle statut/quadrant) pour justifier des tests automatisés, indépendants de l'UI.

---

## 3. Architecture applicative (MVVM)

```
Cadran.sln
├── Cadran/                      (projet WPF)
│   ├── Models/
│   │   ├── TaskNode.cs
│   │   ├── Quadrant.cs          (enum)
│   │   └── Statut.cs            (enum)
│   ├── Services/
│   │   ├── ITaskRepository.cs
│   │   ├── TaskRepository.cs    (règles métier, source de vérité en mémoire)
│   │   ├── IPersistenceService.cs
│   │   ├── JsonPersistenceService.cs
│   │   └── UndoManager.cs       (undo/redo des reclassements)
│   ├── ViewModels/
│   │   ├── MainViewModel.cs
│   │   ├── TaskNodeViewModel.cs
│   │   ├── QuadrantCellViewModel.cs
│   │   └── ToDoListViewModel.cs
│   ├── Views/
│   │   ├── MainWindow.xaml
│   │   ├── QuadrantCellView.xaml
│   │   ├── ToDoListView.xaml
│   │   └── TaskNodeTemplate.xaml (DataTemplates de nœud)
│   ├── Behaviors/
│   │   └── TaskDragDropBehavior.cs
│   ├── Converters/
│   │   └── (StatutToStrikethrough, QuadrantToVisibility, ClassementToOpacity, ...)
│   └── App.xaml / App.xaml.cs
└── Cadran.Tests/
    └── TaskRepositoryTests.cs
```

`TaskRepository` centralise **toute** la logique métier (cascade, profondeur, classement) et ne dépend d'aucune classe WPF : les ViewModels l'appellent, ne réimplémentent jamais une règle. C'est ce composant que couvrent les tests xUnit.

---

## 4. Modèle de données

```csharp
public enum Quadrant
{
    UrgentImportant,
    UrgentNonImportant,
    NonUrgentImportant,
    NonUrgentNonImportant
}

public enum Statut
{
    AFaire,
    Fait,
    Archive
}

public class TaskNode
{
    public Guid Id { get; set; }
    public string Titre { get; set; }
    public Guid? ParentId { get; set; }
    public Quadrant? Quadrant { get; set; }   // null = non classé
    public Statut Statut { get; set; }
    public DateTime? DateEcheance { get; set; }
}
```

Le classement (`Quadrant`) et la position dans l'arbre (`ParentId`) sont deux axes indépendants : déplacer un nœud vers un quadrant ne touche jamais `ParentId`, et inversement.

### Persistance JSON

```json
{
  "version": 1,
  "taches": [ { "id": "...", "titre": "...", "parentId": null, "quadrant": null, "statut": "AFaire", "dateEcheance": null } ]
}
```

- Fichier `cadran-data.json` situé à côté de l'exécutable.
- Note technique : en mode single-file, `Assembly.Location` retourne une chaîne vide — le chemin de l'exe doit être obtenu via `Environment.ProcessPath`, pas via `Assembly.GetExecutingAssembly().Location`.
- Champ `version` prévu pour une migration future du format sans casser les fichiers existants (pas de logique de migration en V1, juste le champ réservé).
- Sauvegarde automatique après chaque mutation validée (débouncée à ~500 ms pour absorber les rafales, ex. drag & drop), pas de bouton "Enregistrer" explicite.

---

## 5. Règles métier (portées par `TaskRepository`)

**Profondeur**
- Une tâche racine (`ParentId == null`) peut avoir des sous-tâches.
- Une sous-tâche (`ParentId != null`) ne peut pas avoir de sous-tâche : l'action "Nouvelle sous-tâche" est indisponible sur un nœud déjà à profondeur 1.

**Classement (Quadrant)**
- Action non destructive : changer le `Quadrant` d'un nœud n'affecte jamais `ParentId`. Un nœud garde son parent quel que soit son classement.
- Le classement est indépendant par nœud : un parent non classé peut avoir un enfant classé, et réciproquement.

**Statut — cascade descendante**
- Marquer un nœud "Fait" force tous ses descendants à "Fait".

**Statut — cascade ascendante**
- Repasser un nœud à "À faire" force tous ses ancêtres à "À faire".
- Invariant garanti en permanence : un nœud "Fait" ne peut jamais avoir d'enfant "À faire".

**Archivage (soft delete)**
- Seul un nœud "Fait" peut être archivé (suppression = passage à "Archivé").
- Archiver un nœud cascade à tous ses descendants (cohérent avec l'invariant ci-dessus : ils sont nécessairement déjà "Fait").
- "Vider la corbeille" supprime **définitivement** tous les nœuds "Archivé" (et leurs descendants) du fichier JSON. Action irréversible, confirmation demandée à l'utilisateur.
- Pas de restauration Archivé → Fait en V1 (cf. § 13, hors périmètre).

**Undo**
- Pile d'annulation limitée aux **reclassements** (changement de `Quadrant`, via drag & drop ou menu "Déplacer vers…").
- Redo (Ctrl+Y) ajouté en complément naturel d'Undo, même mécanisme de pile — écart mineur par rapport au texte du cadrage, à valider.
- Pile en mémoire uniquement, vidée à la fermeture de l'application (pas persistée dans le JSON).

---

## 6. UI / UX

### Disposition générale (MainWindow)

```
┌─────────────┬─────────────┬───────────────┐
│             │             │               │
│  Urgent +   │ Non urgent  │               │
│  Important  │ + Important │               │
│             │             │   ToDoList    │
├─────────────┼─────────────┤  (pleine      │
│             │             │   hauteur)    │
│  Urgent +   │ Non urgent  │               │
│  Non imp.   │ + Non imp.  │               │
│             │             │               │
└─────────────┴─────────────┴───────────────┘
```
Grid WPF : 2 colonnes de quadrants + 1 colonne ToDoList (`ColumnSpan` sur les 2 lignes), 2 lignes de quadrants.

### Cellule de quadrant

- Liste des nœuds classés dans ce quadrant.
- Pour chaque nœud classé dont le parent n'est **pas** classé : le fil d'ancêtres (au maximum 1, vu la profondeur max 2) s'affiche au-dessus, en style atténué (opacité réduite, non interactif ou action limitée).
- Un nœud "Fait" s'affiche **barré**, jamais masqué.
- Cible de drop et source de drag.

### ToDoList (3ᵉ colonne)

- Deux sections empilées : **"À faire"** et **"Fait"** (les "Archivé" n'y apparaissent jamais).
- Chaque section affiche l'arbre complet (racines + sous-tâches) des nœuds ayant ce statut.
- Un nœud déjà classé dans un quadrant est affiché **grisé** (visuellement désaturé) mais reste présent et visible : la ToDoList est la vue exhaustive, les quadrants sont des vues filtrées.

### Interactions

- **Drag & drop** : d'un nœud (ToDoList ou cellule) vers une cellule de quadrant → change son `Quadrant`. Implémenté via un comportement attaché (`TaskDragDropBehavior`) au-dessus de `DragDrop.DoDragDrop`, payload = `Id` du nœud.
- **Menu contextuel "Déplacer vers…"** : sous-menu listant les 4 quadrants + "Retirer du classement", alternative complète au drag & drop (accessibilité, précision).
- **Statut** : case à cocher ou action de menu "Marquer comme fait" / "Repasser à faire" sur chaque nœud.
- **Création** : bouton "Nouvelle tâche" (racine) dans la ToDoList ; "Nouvelle sous-tâche" dans le menu contextuel d'une tâche racine (absent/désactivé sur une sous-tâche).
- **Suppression** : action "Supprimer" sur un nœud "Fait" → passe en "Archivé" (retiré de la ToDoList et des cellules). Bouton "Vider la corbeille" dans la barre d'outils, avec confirmation.
- **Ctrl+Z / Ctrl+Y** : annuler/rétablir le dernier reclassement.

Hypothèse explicite à valider : le drag & drop ne sert **qu'au reclassement** (changement de quadrant), pas à recomposer l'arborescence parent/enfant — la structure parent/enfant n'est modifiable qu'à la création (pas de "déplacer sous une autre tâche" en V1).

---

## 7. Points ouverts / hypothèses à valider par le PO

1. **Redo (Ctrl+Y)** ajouté en plus de l'Undo demandé — à confirmer ou retirer.
2. **Pas de restauration** Archivé → Fait en V1 (seule "Vider la corbeille" existe) — à confirmer, sinon ajout d'une action "Restaurer".
3. **Ordre d'affichage** des tâches dans une liste/cellule : ordre de création par défaut en V1 (pas de tri par échéance ni de réorganisation manuelle) — évolutions possibles en backlog.
4. **Édition du titre / de l'échéance** : via un panneau ou une boîte de dialogue simple au double-clic — détail d'implémentation, pas de point bloquant.
5. Le drag & drop ne modifie jamais l'arborescence parent/enfant, seulement le classement (voir § 6).

---

## 8. Hors périmètre V1 (candidats pour BACKLOG.md ultérieur)

- Recherche / filtrage dans la ToDoList.
- Restauration depuis la corbeille.
- Tri manuel ou par échéance au sein d'une liste.
- Rappels / notifications liés à `DateEcheance`.
- Export/import, synchronisation, multi-fichiers.
- Thème sombre / personnalisation visuelle.
- Undo au-delà des reclassements.

---

## 9. Ordre d'exécution interne (pas un découpage en tickets — exécution V1 continue)

1. Solution + projets (`Cadran`, `Cadran.Tests`), configuration `.csproj` (publish single-file).
2. Modèles (`TaskNode`, enums) + `TaskRepository` avec toutes les règles métier + tests xUnit sur les cascades et la profondeur.
3. `JsonPersistenceService` (lecture/écriture, chemin via `Environment.ProcessPath`).
4. ViewModels (`MainViewModel`, `TaskNodeViewModel`, etc.) branchés sur `TaskRepository`.
5. Layout XAML principal (grille 3×2 + ToDoList) avec données statiques, sans interaction.
6. Data templates de nœud (états grisé / atténué / barré) + converters.
7. Menu contextuel "Déplacer vers…", création/suppression, changement de statut.
8. Drag & drop entre cellules.
9. Undo/redo des reclassements.
10. Corbeille + "Vider la corbeille".
11. Câblage de la sauvegarde automatique débouncée + chargement au démarrage.
12. Publication self-contained single-file, vérification sur une machine sans SDK .NET.

---

## 10. Validation attendue

Merci de confirmer ou d'ajuster les points ouverts (§ 7), en particulier le Redo et la restauration depuis la corbeille. Une fois validé, exécution intégrale de la V1 selon l'ordre du § 9, sans repasser par une étape de validation intermédiaire.
