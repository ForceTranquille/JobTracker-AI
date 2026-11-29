# JobTracker-AI

JobTracker-AI est une application de suivi des candidatures qui aide les chercheurs d'emploi à centraliser leurs offres, leurs démarches et leurs relances, tout en calculant un **score de correspondance IA** entre leur CV et chaque offre. Le backend repose sur **.NET 10** en Clean Architecture, le frontend sur **Angular 21**, et l'analyse intelligente sur l'**API Claude** d'Anthropic.

## Architecture

Les dépendances pointent uniquement vers l'intérieur : la couche Domain ne dépend de rien.

```mermaid
graph TD
    Api[JobTracker.Api] --> Application[JobTracker.Application]
    Api --> Infrastructure[JobTracker.Infrastructure]
    Infrastructure --> Application
    Application --> Domain[JobTracker.Domain]
```

| Projet | Rôle |
|---|---|
| `src/JobTracker.Domain` | Cœur métier : entités, objets valeur, règles et événements du domaine. Aucune dépendance externe. |
| `src/JobTracker.Application` | Cas d'utilisation (CQRS avec MediatR), interfaces (ports), DTO et validation. |
| `src/JobTracker.Infrastructure` | Implémentations techniques : persistance EF Core / SQL Server, intégration de l'API Claude, services externes. |
| `src/JobTracker.Api` | Point d'entrée HTTP : contrôleurs, configuration, OpenAPI, authentification. |
| `tests/JobTracker.Domain.Tests` | Tests unitaires xUnit de la couche Domain. |

## Démarrage rapide

Prérequis : [SDK .NET 10](https://dotnet.microsoft.com/download).

```bash
dotnet restore
dotnet build
dotnet test
dotnet run --project src/JobTracker.Api
```

Ouvrir ensuite <http://localhost:5080/health> : la réponse attendue est `{"status":"ok"}`.

## Feuille de route

- [x] 1. Squelette de la solution
- [ ] 2. Domain (entités et règles métier)
- [ ] 3. Application (MediatR / CQRS)
- [ ] 4. Infrastructure (EF Core + Claude)
- [ ] 5. API (JWT, Swagger)
- [ ] 6. Score de correspondance
- [ ] 7. Frontend Angular
- [ ] 8. Tests / Docker / CI-CD / Azure
- [ ] 9. Portfolio

## Auteur

**Rabi Marhoum** — GitHub : [ForceTranquille](https://github.com/ForceTranquille)
