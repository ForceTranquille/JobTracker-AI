# JobTracker-AI — frontend Angular

Interface web de JobTracker-AI : **Angular 21** (composants autonomes, signaux, zoneless), **CDK** (glisser-déposer, dialogues, menus, accessibilité) et un système de conception maison (Material ne sert plus qu'aux notifications). Interface en français (Québec), dates en locale `fr-CA`.

## Démarrage

Prérequis : Node.js 22 LTS. L'API doit tourner sur le profil `https` (port 7080) :

```bash
# À la racine du dépôt
dotnet run --project src/JobTracker.Api   # profil https par défaut (port 7080)

# Dans ce dossier
npm install
npm start          # http://localhost:4200
```

`ng serve` relaie `/api/*` vers `https://localhost:7080` (`proxy.conf.json`). Les services appellent des URL relatives : en production, le frontend peut être servi par la même origine que l'API.

## Écrans

- `/connexion` : connexion au compte unique
- `/tableau-de-bord` : indicateurs, relances dues, dernières candidatures, compétences à travailler (page d'accueil)
- `/candidatures` : à la manière d'Azure Boards. Vue Tableau (colonnes repliables, limites par colonne, couloirs « À relancer » / « Autres ») ou Liste triable, filtres en ligne synchronisés avec l'adresse (`?vue`, `?q`, `?entreprise`, `?score`, `?relance`, `?type`, `?mode`). Glisser-déposer ou menu « Déplacer vers… » (`PUT /api/candidatures/{id}/statut`), avec retour en arrière si l'API refuse. Un clic sur une carte ouvre le panneau latéral (`?detail=<id>`).
- `/candidatures/:id` : en-tête et statut, onglets Aperçu (relance, notes), Lettre et Historique, panneau de score collant
- `/offres`, `/offres/nouvelle`, `/offres/:id` : tableau triable, offre seule, détail avec l'analyse IA et « Créer une candidature »
- `/profil` : sections, compétences en puces modifiables, barre d'enregistrement
- `/competences` : compétences à apprendre, classées
- Dialogue « Nouvelle candidature » (barre haute, palette `Ctrl`/`⌘` + `K`) : création en une étape avec analyse IA

## Architecture

- `src/styles` : système de conception (jetons, base, composants). Voir [docs/design-system.md](docs/design-system.md)
- `src/app/core` : authentification, HTTP, coquille (barre latérale, barre haute, fil d'Ariane, titres), palette de commandes, thème, notifications, modèles et services de l'API
- `src/app/features/<fonctionnalité>` : pages chargées à la demande (`loadComponent`)
- `src/app/shared` : composants de présentation (`ui/`), libellés français, dates relatives, recherche, transitions de statut

Conventions : composants autonomes en `OnPush`, signaux, `input()` / `output()`, `inject()`, `@if` / `@for`, formulaires réactifs typés.

## Commandes

```bash
npm start          # serveur de développement avec proxy
npm run test:ci    # contrastes des jetons + tests unitaires (Vitest), une seule exécution
npm run check:contrast  # contrastes WCAG des jetons seulement
npm test           # tests en mode surveillance
npm run build      # build de production → dist/frontend
```
