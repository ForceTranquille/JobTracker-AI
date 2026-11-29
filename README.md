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

## Modèle du domaine

La couche Domain est un modèle riche : les entités valident leurs données à la création (fabriques `Creer`) et protègent leurs invariants (propriétés en `private set`, collections exposées en lecture seule). Toute règle violée lève une `DomainException`. `Candidature` est la racine d'agrégat : elle contrôle les transitions de statut, les relances et l'historique. Les méthodes qui dépendent de la date reçoivent `aujourdhui` en paramètre, ce qui rend le domaine déterministe et facile à tester.

```mermaid
classDiagram
    class Entreprise {
        +string Nom
        +string? Ville
        +string? Secteur
        +string? SiteWeb
    }
    class OffreEmploi {
        +string Titre
        +string Description
        +string? Url
        +Guid EntrepriseId
        +TypeEmploi TypeEmploi
        +ModeTravail ModeTravail
        +Salaire? Salaire
        +DateOnly? DatePublication
        +AjouterCompetence(CompetenceRequise)
        +RetirerCompetence(string)
    }
    class Profil {
        +string NomComplet
        +string Titre
        +string ResumeCv
        +int AnneesExperience
        +AjouterCompetence(Competence)
        +MettreAJourCv(string)
    }
    class Candidature {
        +Guid OffreEmploiId
        +StatutCandidature Statut
        +DateOnly? DateCandidature
        +ScoreCorrespondance? Score
        +DateOnly? DateRelance
        +bool EstTerminee
        +ChangerStatut(StatutCandidature, DateOnly)
        +PlanifierRelance(DateOnly, DateOnly)
        +RelanceEstDue(DateOnly) bool
    }
    class EvenementCandidature {
        +StatutCandidature? AncienStatut
        +StatutCandidature NouveauStatut
        +string? Commentaire
        +DateTime SurvenuLeUtc
    }
    class CompetenceRequise {
        <<ObjetValeur>>
        +string Nom
        +ImportanceCompetence Importance
        +int? AnneesMinimum
    }
    class Competence {
        <<ObjetValeur>>
        +string Nom
        +int AnneesExperience
    }
    class Salaire {
        <<ObjetValeur>>
        +decimal? Minimum
        +decimal? Maximum
        +string Devise
    }
    class ScoreCorrespondance {
        <<ObjetValeur>>
        +int Valeur
        +IReadOnlyList~string~ PointsForts
        +IReadOnlyList~string~ Manques
        +DateTime CalculeLeUtc
    }
    Entreprise "1" <-- "*" OffreEmploi : EntrepriseId
    OffreEmploi "1" <-- "*" Candidature : OffreEmploiId
    OffreEmploi *-- "*" CompetenceRequise
    OffreEmploi *-- "0..1" Salaire
    Profil *-- "*" Competence
    Candidature *-- "*" EvenementCandidature : Historique
    Candidature *-- "0..1" ScoreCorrespondance
```

Transitions de statut autorisées (`Acceptee`, `Refusee` et `Abandonnee` sont des états finaux ; y entrer annule la relance planifiée) :

```mermaid
stateDiagram-v2
    [*] --> Brouillon
    Brouillon --> Postulee : fixe DateCandidature
    Brouillon --> Abandonnee
    Postulee --> Entrevue
    Postulee --> Offre
    Postulee --> Refusee
    Postulee --> Abandonnee
    Entrevue --> Entrevue : nouvelle ronde
    Entrevue --> Offre
    Entrevue --> Refusee
    Entrevue --> Abandonnee
    Offre --> Acceptee
    Offre --> Refusee
    Offre --> Abandonnee
    Acceptee --> [*]
    Refusee --> [*]
    Abandonnee --> [*]
```

## Feuille de route

- [x] 1. Squelette de la solution
- [x] 2. Domain (entités et règles métier)
- [ ] 3. Application (MediatR / CQRS)
- [ ] 4. Infrastructure (EF Core + Claude)
- [ ] 5. API (JWT, Swagger)
- [ ] 6. Score de correspondance
- [ ] 7. Frontend Angular
- [ ] 8. Tests / Docker / CI-CD / Azure
- [ ] 9. Portfolio

## Auteur

**Rabi Marhoum** — GitHub : [ForceTranquille](https://github.com/ForceTranquille)
