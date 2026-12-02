# Documentation de JobTracker-AI

Cette documentation est générée à partir du code source à chaque fusion dans `master`. Les commentaires du code en sont la matière première : ce que vous lisez ici est ce que lit un développeur dans son éditeur.

## Par où commencer

| Vous voulez… | Allez à |
|---|---|
| Comprendre le projet, ses modules et ses choix | le [README sur GitHub](https://github.com/ForceTranquille/JobTracker-AI#readme) |
| Lire le fonctionnement en détail : domaine, routes, score, radar, alertes, Docker, CI | le [guide technique](../docs/guide-technique.md) |
| Chercher une classe, une méthode ou une règle du backend | l'[API .NET](xref:JobTracker.Domain) |
| Explorer les composants, services et routes Angular | le [frontend Angular](https://forcetranquille.github.io/JobTracker-AI/frontend/) |
| Reprendre les couleurs, la typographie et les composants de l'interface | le [système de conception](../frontend/docs/design-system.md) |
| Mettre l'application en ligne sur Azure | le [déploiement Azure](../docs/deploiement-azure.md) |

## Comment la documentation est organisée

**Backend (.NET 10).** Quatre projets en Clean Architecture, de l'intérieur vers l'extérieur :

- `JobTracker.Domain` : les entités et leurs règles (statuts d'une candidature, score de correspondance, radar). Aucune dépendance externe.
- `JobTracker.Application` : un dossier par cas d'utilisation, avec sa commande ou sa requête, son gestionnaire MediatR et son validateur.
- `JobTracker.Infrastructure` : EF Core, le client de l'API Claude, les sources d'offres (Adzuna, Jooble), les contrats publics du SEAO, les alertes et la collecte quotidienne.
- `JobTracker.Api` : des contrôleurs minces, l'authentification JWT et la gestion des erreurs.

**Frontend (Angular 21).** Le dossier `core` réunit les services partagés, les modèles et la mise en page ; `features` contient un dossier par écran (candidatures, offres suggérées, radar, profil…) ; `shared` regroupe les composants d'interface réutilisables.

## Régénérer en local

```bash
dotnet tool install -g docfx
docfx documentation/docfx.json                  # backend et guides, dans _site/

cd frontend
npx @compodoc/compodoc@2.0.0 -p tsconfig.app.json -d ../_site/frontend --language fr-FR
```

Ouvrir ensuite `_site/index.html`, ou lancer `docfx serve _site` pour la recherche.
