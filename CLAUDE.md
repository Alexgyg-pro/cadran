# CLAUDE.md — Cadran

Instructions spécifiques à ce projet, appliquées en plus du CLAUDE.md global.

## Principe directeur : sobriété visuelle

Cette application doit rester la plus sobre et épurée possible, à toutes
les évolutions futures — même quand la demande ne le précise pas
explicitement.

- Minimiser le nombre de boutons et d'éléments d'interface visibles en
  permanence (barres d'outils, contrôles dédiés…). Avant d'ajouter un
  bouton ou un contrôle permanent à l'écran, se demander s'il peut plutôt
  être une entrée de menu contextuel, ou déclenché par un clic/double-clic
  sur l'élément concerné.
- Privilégier systématiquement, pour toute nouvelle interaction : le menu
  contextuel (clic droit) en premier choix, puis le clic simple ou le
  double-clic sur l'élément lui-même. Un bouton visible en permanence est
  le dernier recours, pas le premier réflexe.
- Pas de fioritures visuelles superflues (libellés redondants avec une
  icône, décorations sans fonction, indicateurs qui ne portent pas
  d'information utile).

**Exemples déjà appliqués dans ce projet** (à prendre comme référence) :
- Annuler/Rétablir : aucun bouton dédié, uniquement Ctrl+Z/Ctrl+Y au
  clavier + entrées dans le menu contextuel de chaque tâche, en secours.
- Renommer une tâche : pas de champ toujours éditable, mais "Renommer…"
  dans le menu contextuel qui bascule temporairement en édition.
- Commentaire d'une tâche : double-clic pour l'aperçu, "Commentaire…" du
  menu contextuel pour l'édition — pas de bouton visible.
- Bouton d'aide : réduit à une simple icône "?" cliquable, sans libellé
  texte à côté.

Avant d'introduire un nouveau bouton, une nouvelle barre d'outils ou tout
élément d'UI visible en permanence, proposer d'abord une alternative par
menu contextuel ou interaction directe sur l'élément, et ne passer par un
bouton visible que si aucune de ces options n'est raisonnable.
