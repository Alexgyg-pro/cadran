# BACKLOG — Cadran

Backlog de user stories pour les évolutions post-V1. Chaque entrée : statut,
priorité, description, critères d'acceptation.

Trois sections : **À faire** (à prioriser), **Terminé** (les US les plus
récemment achevées en premier) et **Annulé** (les US abandonnées).

---

## À faire

### US-012 — Raccourcis clavier étendus

**Priorité :** à définir

En tant qu'utilisateur, je veux pouvoir piloter largement l'application
au clavier, au-delà de Ctrl+Z/Ctrl+Y (seuls raccourcis actuels), pour un
usage plus rapide sans dépendre de la souris.

**Chantier à cadrer avant de développer :** l'application n'a aujourd'hui
aucune notion de "tâche sélectionnée" (tout passe par clic direct sur
une ligne précise) — un usage massif de raccourcis clavier suppose
probablement d'introduire cette notion (navigation Haut/Bas, sélection
visible) avant même de câbler les actions. À définir avec le PO :
quelles actions au clavier (nouvelle tâche, renommer, marquer fait,
archiver, supprimer, naviguer entre tâches, entre quadrants…), quelles
touches, et si une sélection persistante est acceptable dans l'esprit
sobre de l'application (CLAUDE.md).

---

## Terminé

### US-015 — Migration du projet de .NET 8 vers .NET 10

**Statut :** Fait (2026-12-30)

En tant que développeur, je veux faire passer Cadran de .NET 8 à .NET 10,
pour rester synchronisé avec l'évolution de Windows et avec mes autres
applications déjà passées en .NET 10.

**Critères d'acceptation (vérifiés le 2026-12-30) :**
- [x] Les deux projets (`Cadran.csproj`, `Cadran.Tests.csproj`) ciblent
  `net10.0-windows` ; plus aucune référence à .NET 8 / `net8.0` dans les
  projets, le README et le PLAN.
- [x] Aucune modification de code applicatif : la migration ne change ni
  comportement ni interface.
- [x] `dotnet build` en Release : 0 erreur, 0 avertissement.
- [x] Les 45 tests passent sous .NET 10.
- [x] `dotnet publish` produit toujours un `.exe` unique et autonome (aucun
  .NET requis sur la machine cible) : 140 Mo, contre 162 Mo en .NET 8.
- [x] L'application se lance et fonctionne depuis le dossier `bin` (testé
  par le PO).
- [x] L'`.exe` installé dans `C:\Program Files\Cadran` est remplacé par la
  version .NET 10 (taille contrôlée : 140111524 octets, identique à
  l'exe publié).
- [x] Livré sur `main` et poussé sur GitHub.
- [ ] Redémarrage de l'application installée avec les données existantes :
  non constaté explicitement par le PO (les données, dans
  `%LOCALAPPDATA%\Cadran`, n'ont pas été touchées).

**Point d'attention (poste de développement) :** la variable utilisateur
`DOTNET_ROOT` pointait vers un dotnet local (`%LOCALAPPDATA%\Microsoft\dotnet`)
ne contenant que .NET 8. `dotnet build` fonctionnait, mais `dotnet test`
échouait (« You must install or update .NET ») car l'hôte de test cherche
le runtime dans ce dossier. Variable supprimée : .NET utilise désormais
`C:\Program Files\dotnet` (SDK et runtime 10).

---

### US-014 — Vue "Routines" en alternative à la ToDoList

**Statut :** Fait (2026-12-06)

En tant qu'utilisateur, je veux disposer d'une vue "Routines", alternative
à la ToDoList, pour enregistrer mes routines (activités récurrentes) à
part de mes tâches ponctuelles.

**Principes retenus (clarifiés avec le PO) :**
- Pas d'onglets ni de bouton dédié (sobriété, CLAUDE.md) : la colonne de
  droite affiche soit la ToDoList ("À faire"), soit les Routines, et on
  bascule de l'une à l'autre depuis le titre de la colonne.
- Les échelles d'importance et de qualité des routines sont propres aux
  routines, distinctes de la matrice d'Eisenhower des tâches.

**Critères d'acceptation :**

*Bascule*
- Le titre de la colonne ("À faire") est cliquable ; au survol, il se
  transforme en "Afficher Routines" (et inversement depuis la vue
  Routines, vers "Afficher À faire"). Curseur main au survol.
- Un clic droit sur le titre ou la zone de la colonne propose une entrée
  de menu pour passer à l'autre vue.
- Aucun bouton ni onglet permanent n'est ajouté.
- Les raccourcis clavier (type Tab + combinaison) sont écartés pour
  l'instant, jugés peu intuitifs ; à reconsidérer avec US-012.

*Création*
- En vue Routines, le bouton "+" crée une routine (au lieu d'une tâche) ;
  en vue À faire, il garde son comportement actuel.
- Le "+" ouvre une fenêtre modale où l'on saisit : titre, périodicité,
  importance, qualité.

*Périodicité*
- Une fréquence : tous les N jours, semaines ou mois.
- Un point d'ancrage selon la fréquence (par exemple : le lundi ; la
  première semaine du mois ; le 5 du mois).

*Importance et qualité*
- Importance, sur une échelle fermée propre aux routines (distincte de
  urgent/important) : facultatif, recommandé, important.
- Qualité de la routine, sur une échelle fermée : nouvelle, récente,
  installée, bien installée.

*Persistance et comportement*
- Les routines sont sauvegardées dans le JSON, avec l'enregistrement
  automatique et la barre d'état existants.
- Une routine peut être modifiée et supprimée (menu contextuel, avec
  confirmation pour la suppression).
- Annuler/Rétablir s'appliquent à la création, modification et
  suppression d'une routine.

**Livré :**
- Vue Routines en alternative à la ToDoList, bascule par clic sur le titre
  de la colonne (fondu au survol) ou par le menu contextuel ; le "+" crée
  une routine dans cette vue.
- Fenêtre de saisie : titre, périodicité (jours/semaines/mois + ancrage),
  importance, qualité, commentaire markdown.
- Modification (double-clic ou menu), suppression avec confirmation,
  annulation/rétablissement de la création, modification et suppression
  (hors commentaire, comme pour les tâches).
- Commentaire : point gris + grosse infobulle, comme pour une tâche.
- Persistance dans le JSON (`Routines`), compatible avec les anciens fichiers.
- Le bouton "Archive" est retiré : "Ouvrir l'archive (n)…" est désormais
  dans le menu contextuel (tâches et fond de colonne).

---

### US-013 — Grosse infobulle au survol du point de commentaire

**Statut :** Fait (2026-10-12)

En tant qu'utilisateur, je veux voir le contenu d'un commentaire en
survolant simplement le point qui le signale, sans avoir à cliquer, pour
une consultation rapide sans ouvrir la fenêtre dédiée.

**Livré :**
- Infobulle riche (FlowDocumentScrollViewer, markdown rendu via le même
  MarkdownRenderer que CommentaireWindow) au survol du point, au lieu
  d'un texte générique. Le clic garde son comportement actuel.
- Largeur/hauteur plafonnées, pas de scroll interne (inutilisable dans
  une infobulle WPF, qui se referme dès que la souris quitte l'élément
  porteur) — un petit rappel "Clic : voir/éditer en entier" en bas.
- Durée d'affichage portée à 60 secondes (contre 5 par défaut).

---

### US-010 — Édition immédiate du titre à la création d'une tâche

**Statut :** Fait (2026-10-12)

En tant qu'utilisateur, je veux que le titre d'une tâche fraîchement
créée soit immédiatement éditable, sans avoir à passer par "Renommer…"
dans le menu contextuel.

**Livré :** "+ Nouvelle tâche" et "Nouvelle sous-tâche…" basculent la
ligne créée directement en édition du titre (focus + sélection
automatiques, comme pour "Renommer…"). Repose sur le fait que
AjouterTacheRacine/AjouterSousTache déclenchent déjà Rafraichir() avant
de retourner : MainViewModel retrouve la tâche tout juste créée dans
TachesAFaire et bascule directement EstEnEdition à true dessus.

**Correctif (même jour) :** le focus/la sélection ne se déclenchaient
en réalité pas pour une tâche neuve — EditionTitreBehavior ne réagissait
qu'à IsVisibleChanged, qui suppose une ligne déjà existante basculant de
caché à visible ("Renommer…"). Un TextBox tout juste créé naît déjà
visible, donc rien ne se déclenchait. Ajout d'un déclencheur sur Loaded
(se produit une fois à la création, quelle que soit la visibilité
initiale) en complément.

---

### US-011 — Entrée doit valider le renommage

**Statut :** Fait (2026-09-30)

En tant qu'utilisateur, je veux qu'appuyer sur Entrée après avoir
renommé une tâche valide la saisie, pas seulement le fait de cliquer
ailleurs.

**Investigation :** une première vérification de code laissait penser
que c'était déjà fonctionnel. Ce n'était pas le cas — retour terrain du
PO très précis (le curseur de texte disparaît mais la police reste
celle d'édition, curseur texte au survol tant qu'on n'a pas cliqué
ailleurs) qui a permis d'identifier la vraie cause.

**Cause :** `Keyboard.ClearFocus()` ne retire que le focus *clavier*
(d'où le curseur qui arrête de clignoter), pas le focus *logique* WPF
qu'écoutent `LostFocus` et la liaison `Text`
(`UpdateSourceTrigger=LostFocus`) — rien ne se validait tant qu'on ne
cliquait pas ailleurs pour de vrai.

**Livré :** Entrée et Échap valident/annulent désormais explicitement
(`UpdateSource` sur la liaison + `TerminerEdition`) au lieu de compter
sur cet évènement.

---

### US-009 — Données stockées dans %LOCALAPPDATA% (installation en Program Files)

**Statut :** Fait (2026-09-30)

En tant qu'utilisateur, je veux installer Cadran dans Program Files sans
que l'application échoue à sauvegarder ses données.

**Contexte :** le fichier de données était écrit à côté de l'exécutable
— fonctionnait en développement, mais Program Files est protégé en
écriture pour un utilisateur standard une fois l'exe copié là.

**Livré :** `cadran-data.json` déplacé vers
`%LOCALAPPDATA%\Cadran\cadran-data.json` (dossier créé automatiquement
au démarrage), même principe que sur alxBudgetDesktop.

---

### US-008 — Curseur main + rappel des interactions en barre d'état

**Statut :** Fait (2026-09-30)

En tant qu'utilisateur (et futur utilisateur externe potentiel), je veux
un signal visuel qu'un élément est cliquable, et un rappel discret des
interactions disponibles (double-clic, clic droit, glisser-déposer), pour
que l'application reste compréhensible sans mode d'emploi.

**Livré :**
- Curseur main sur tout ce qui est cliquable : style implicite global
  pour les boutons, plus les lignes de tâche modifiables et les lignes
  de l'archive.
- Barre d'état reconstruite (Grid statut/aide, plus de StatusBar) :
  statut d'enregistrement à gauche, aide contextuelle alignée à droite.
  L'aide n'apparaît qu'au survol d'un élément concerné — une tâche ou
  sous-tâche modifiable ("Double-clic : commentaire · Clic droit : menu
  · Glisser-déposer : classer, déplacer, réordonner"), le bouton "+"
  ("Ajouter une tâche"), ou le bouton Archive ("Accéder aux archives") —
  plutôt qu'en permanence.
- Bouton "+ Nouvelle tâche" réduit à "+", agrandi.

---

### US-007 — Drag inverse, réordonnancement manuel, épuration titre/échéance

**Statut :** Fait (2026-09-30)

En tant qu'utilisateur, je veux pouvoir glisser une tâche d'un cadran vers
la ToDoList, changer l'ordre des tâches et sous-tâches, et une interface
moins chargée visuellement (case à cocher, calendrier).

**Livré :**
- Glisser-déposer d'une cellule vers la ToDoList : dépose n'importe où
  dans la ToDoList retire le classement (symétrique du sens existant).
- Réordonnancement manuel : déposer une tâche précisément sur une autre
  ligne (pas l'espace vide) la positionne juste avant/après selon la
  moitié survolée, et reclasse en même temps si besoin. Fonctionne pour
  les tâches racines et les sous-tâches, au sein d'une même fratrie
  (pas de changement de hiérarchie).
- Case à cocher retirée ; "Marquer fait"/"Repasser à faire" restent dans
  le menu contextuel.
- Échéance : texte discret (petite police grise) après le titre au lieu
  d'un calendrier toujours visible ; "Échéance…" dans le menu contextuel
  bascule vers le calendrier le temps de choisir une date.
- Titre en police cursive (Segoe Script) et légèrement agrandi, point de
  bascule unique et commenté pour revenir en arrière facilement.

---

### US-006 — Différencier Archiver de Supprimer, voir le contenu de l'archive

**Statut :** Fait (2026-09-29)

En tant qu'utilisateur, je veux distinguer archiver une tâche terminée dont
je veux garder la trace, et supprimer une tâche créée par erreur ; et je
veux pouvoir voir le contenu de l'archive et agir dessus, pas seulement la
vider en bloc.

**Livré :**
- "Archiver" (sur une tâche "Fait") : inchangé, archivage doux.
- "Supprimer…" (nouveau, sur n'importe quelle tâche vivante) :
  suppression définitive immédiate, avec confirmation — pour une erreur,
  pas pour une tâche terminée normalement.
- Un bouton "Archive (n)" ouvre une fenêtre dédiée listant les tâches
  archivées ; clic droit sur chacune pour la restaurer (retour à "Fait")
  ou la supprimer définitivement ; l'action groupée "Vider l'archive" y
  reste disponible.
- Renommé "Corbeille" en "Archive" partout (UI et code), terminologie
  plus cohérente avec le concept d'archivage.

---

### US-003 — Renommer une tâche depuis le menu contextuel

**Statut :** Fait (2026-09-28)

En tant qu'utilisateur, je veux pouvoir renommer une tâche de façon fiable,
sans que le glisser-déposer n'interfère avec la sélection de texte.

**Livré :**
- Le titre n'est plus un TextBox toujours éditable : c'est un TextBlock
  par défaut, glissable comme le reste de la ligne.
- "Renommer…" dans le menu contextuel bascule vers un TextBox d'édition :
  focus + sélection automatique, Entrée valide, Échap annule la saisie
  en cours, perte de focus repasse en affichage normal.

---

### US-004 — Commentaire par tâche (markdown)

**Statut :** Fait (2026-09-28)

En tant qu'utilisateur, je veux pouvoir attacher une note détaillée à
chaque tâche ou sous-tâche, mise en forme en markdown.

**Livré :**
- Double-clic sur une tâche/sous-tâche "vivante" (noire) → fenêtre en
  aperçu (rendu markdown) si un commentaire existe déjà, sinon
  directement en édition.
- Menu contextuel "Commentaire…" → toujours en édition (saisie markdown
  brute).
- Bascule Aperçu/Modifier dans la fenêtre ; sauvegarde automatique à la
  perte de focus, comme pour le titre.
- Rendu markdown minimal maison (titres, gras, italique, listes à
  puces), sans dépendance externe.
- Nouveau champ `Commentaire` (string?) sur TaskNode, persisté en JSON.
- Pastille discrète dans les lignes ayant un commentaire ; rien
  n'apparaît sinon. Cliquable en un seul clic (curseur main au survol),
  affinage demandé par le PO après coup.

---

### US-005 — Écran "Comprendre la matrice d'Eisenhower"

**Statut :** Fait (2026-09-28)

En tant qu'utilisateur, je ne veux pas d'aide sur le fonctionnement de
l'application, mais je veux un écran expliquant en profondeur la théorie
derrière la matrice d'Eisenhower — notamment comment déterminer si une
tâche est urgente et/ou importante.

**Livré :**
- Bouton "Aide" dans une barre d'outils en haut de la fenêtre, aligné à
  gauche.
- Fenêtre dédiée (non modale) : origine et principe de la matrice
  (urgence/importance comme deux axes indépendants), question à se poser
  pour chacun des deux axes, détail des quatre cadrans et de ce qu'ils
  impliquent en pratique, piège du report qui transforme l'important en
  urgent.

---

### US-002 — Cascade de classement + révision de l'affichage ToDoList/cellule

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

### US-001 — Barre d'état de sauvegarde + Annuler/Rétablir dans le menu contextuel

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

## Annulé
