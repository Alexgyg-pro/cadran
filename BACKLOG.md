# BACKLOG — Cadran

Backlog de user stories pour les évolutions post-V1. Chaque entrée : statut,
priorité, description, critères d'acceptation.

---

## US-001 — Barre d'état de sauvegarde + Annuler/Rétablir dans le menu contextuel

**Statut :** Fait (2026-09-28)

En tant qu'utilisateur, je veux voir si mes modifications sont enregistrées
sans avoir à y penser, et ne pas avoir de boutons "Annuler"/"Rétablir"
imposants dans la barre d'outils.

**Livré :**
- Barre d'état en bas de fenêtre : "Enregistré" (vert) / "Modifications non
  enregistrées…" (ambre), reflétant en direct le minuteur de sauvegarde
  débouncée.
- Boutons "Annuler"/"Rétablir" retirés de la barre d'outils ; disponibles
  dans le menu contextuel de chaque tâche. Ctrl+Z/Ctrl+Y restent actifs.

---

## US-002 — Cascade de classement + révision de l'affichage ToDoList/cellule

**Statut :** Fait (2026-09-28)

En tant qu'utilisateur, quand je déplace une tâche racine vers un quadrant,
je veux que ses sous-tâches actives la suivent automatiquement, en gardant
leur hiérarchie, et que la ToDoList ne montre plus une tâche qui "vit"
désormais entièrement dans sa cellule.

**Principe retenu (clarifié avec le PO, métaphore du tableau à post-it) :**
une tâche et ses sous-tâches "voyagent ensemble" normalement, sans laisser
de trace, tant qu'elles finissent au même endroit (même quadrant, ou toutes
non classées). Le grisé/l'ancrage atténué n'intervient que lors d'un vrai
*split* : racine et sous-tâche séparées entre la ToDoList et une cellule,
ou entre deux cellules différentes.

**Livré :**
- Classer une tâche racine (drag ou "Déplacer vers…") classe aussi ses
  sous-tâches actives (non archivées) dans le même quadrant.
- Une tâche racine classée disparaît entièrement de la ToDoList si elle
  n'a plus de sous-tâche *séparée* d'elle ; sinon elle reste en ancrage
  atténué, non interactif, pour resituer cette sous-tâche.
- Une sous-tâche classée dans le même quadrant que sa racine n'apparaît
  plus du tout dans la ToDoList (voyage avec elle, pas de fantôme) ; une
  sous-tâche séparée de sa racine reste visible, atténuée (référence).
- Dans les cellules : une racine et ses sous-tâches classées ensemble
  s'affichent hiérarchisées (racine puis sous-tâches indentées), plus une
  tâche classée ne s'atténue plus à tort dans sa propre cellule.
- Règle unifiée : seules les lignes "vivantes" sont éditables et
  glissables. Undo/Redo correct sur les changements en cascade.

**Bugs corrigés en cours de route :**
- Hiérarchie cassée dans les cellules : une racine et sa sous-tâche
  classées ensemble s'affichaient à plat, côte à côte, au lieu d'être
  indentées.
- "Supprimer (archiver)" plantait l'application sur une tâche pas encore
  "Fait" (exception non interceptée). Corrigé + filet de sécurité global
  contre toute exception imprévue.

---

## US-003 — Renommer une tâche depuis le menu contextuel

**Statut :** À faire
**Priorité :** à définir

En tant qu'utilisateur, je veux pouvoir renommer une tâche de façon fiable,
sans que le glisser-déposer n'interfère avec la sélection de texte.

**Contexte :** le titre est un TextBox toujours éditable ; cliquer dessus
pour amorcer un drag sélectionne le texte à la place la plupart du temps
(seul un clic hors de la zone de texte permet de glisser correctement).

**Piste retenue par le PO :** déplacer l'édition du titre dans le menu
contextuel plutôt que de la laisser toujours accessible par simple clic —
supprime le conflit avec le drag à la source.

**Critères d'acceptation (à affiner) :**
- Le titre n'est plus un champ toujours éditable ; un simple clic-glissé
  n'importe où sur la ligne amorce un déplacement.
- "Renommer…" dans le menu contextuel bascule la ligne en mode édition
  (ou ouvre une saisie dédiée) ; validation par Entrée ou perte de focus.

---

## US-004 — Commentaire par tâche (markdown)

**Statut :** À faire
**Priorité :** à définir

En tant qu'utilisateur, je veux pouvoir attacher une note détaillée à
chaque tâche ou sous-tâche, mise en forme en markdown.

**Critères d'acceptation (à affiner) :**
- Double-clic sur une tâche/sous-tâche "vivante" (noire) → modale affichant
  son commentaire (rendu markdown).
- Le menu contextuel permet d'éditer ce commentaire (saisie markdown brute).
- Nouveau champ `Commentaire` (string?) sur TaskNode, persisté en JSON.
- Une tâche sans commentaire n'affiche aucun indicateur superflu (ou un
  indicateur discret à définir) dans les listes/cellules.

---

## US-005 — Écran "Comprendre la matrice d'Eisenhower"

**Statut :** À faire
**Priorité :** à définir

En tant qu'utilisateur, je ne veux pas d'aide sur le fonctionnement de
l'application, mais je veux un écran expliquant en profondeur la théorie
derrière la matrice d'Eisenhower — notamment comment déterminer si une
tâche est urgente et/ou importante.

**Contenu à rédiger (par l'équipe de dev) :**
- Origine et principe de la matrice (distinction urgence/importance).
- Questions à se poser pour qualifier l'importance d'une tâche.
- Questions à se poser pour qualifier l'urgence d'une tâche.
- Le cas "ni urgent ni important" (readily identifiable, à traiter
  brièvement).
- Ce que chaque quadrant implique en pratique (agir, planifier, déléguer,
  éliminer).

**Critères d'acceptation (à affiner) :**
- Accessible depuis l'application (emplacement à définir : menu, bouton
  dédié).
- Contenu réel, pas un simple mode d'emploi de l'UI.
