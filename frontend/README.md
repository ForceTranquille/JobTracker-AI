# JobTracker-AI — frontend Angular

Interface web de JobTracker-AI : **Angular 21** (composants autonomes, signaux, zoneless), **Angular Material 21** (Material 3) et **CDK** (glisser-déposer du Kanban). Interface en français (Québec), dates en locale `fr-CA`.

## Démarrage

Prérequis : Node.js 22 LTS. L'API doit tourner sur le profil `https` (port 7080) :

```bash
# À la racine du dépôt
dotnet run --project src/JobTracker.Api --launch-profile https

# Dans ce dossier
npm install
npm start          # http://localhost:4200
```

`ng serve` relaie `/api/*` vers `https://localhost:7080` (`proxy.conf.json`). Les services appellent des URL relatives : en production, le frontend peut être servi par la même origine que l'API.

## Écrans

- `/connexion` — connexion au compte unique
- `/tableau` — Kanban des candidatures par statut (glisser-déposer → `PUT /api/candidatures/{id}/statut`, retour en arrière si l'API refuse), nouvelle candidature
- `/offres`, `/offres/nouvelle`, `/offres/:id` — liste, création (avec nouvelle entreprise en ligne), détail et analyse IA des compétences
- `/candidatures/:id` — score, lettre de motivation, statut, relance, notes, historique
- `/profil` — profil et compétences
- `/competences` — compétences à apprendre

## Architecture

- `src/app/core` : authentification (`ServiceAuthentification` à base de signaux, `intercepteurJeton`, `gardeAuthentification`), HTTP (`intercepteurErreurs`, jeton de contexte `IGNORER_ERREUR_404`), mise en page, modèles et services de l'API
- `src/app/features/<fonctionnalité>` : pages chargées à la demande (`loadComponent`)
- `src/app/shared` : libellés français, pipe `libelle`, pastille de score, utilitaires de dates

Conventions : composants autonomes en `OnPush`, `input()` / `output()`, `inject()`, `@if` / `@for`, formulaires réactifs typés.

## Commandes

```bash
npm start          # serveur de développement avec proxy
npm run test:ci    # tests unitaires (Vitest), une seule exécution
npm test           # tests en mode surveillance
npm run build      # build de production → dist/frontend
```
