# JobTracker-AI

[![CI](https://github.com/ForceTranquille/JobTracker-AI/actions/workflows/ci.yml/badge.svg)](https://github.com/ForceTranquille/JobTracker-AI/actions/workflows/ci.yml)

JobTracker-AI est une application de suivi des candidatures qui aide les chercheurs d'emploi à centraliser leurs offres, leurs démarches et leurs relances, tout en calculant un **score de correspondance IA** entre leur CV et chaque offre. Le backend repose sur **.NET 10** en Clean Architecture, le frontend sur **Angular 21**, et l'analyse intelligente sur l'**API Claude** d'Anthropic.

## Aperçu

Captures faites avec des données de démonstration.

**Offres suggérées** : chaque matin, les nouvelles offres sont collectées et classées selon le profil, avec leurs points forts et les compétences à travailler.

![Offres suggérées classées par score de correspondance](docs/captures/offres-suggerees.jpg)

**À faire aujourd'hui** : le récapitulatif du tableau de bord, envoyé aussi par courriel et en notification sur le cellulaire. On y trouve les relances dues, les étapes du radar, les candidatures préparées et les meilleures offres sans candidature.

![Récapitulatif du jour sur le tableau de bord](docs/captures/recapitulatif.jpg)

**Radar d'embauche** : les entreprises qui recrutent dans une région, par métier. Chaque carte indique les offres actives, la tendance, les relations LinkedIn et les contrats publics récents.

![Radar d'embauche : entreprises qui recrutent à Montréal](docs/captures/radar-recherche.jpg)

**Parcours d'une démarche** : la fiche d'une entreprise retrace chaque étape (appel, CV, réponse, entretien) et affiche la prochaine action à faire.

![Fiche entreprise avec la timeline de la démarche](docs/captures/radar-timeline.jpg)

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
| `tests/JobTracker.Application.Tests` | Tests unitaires xUnit des cas d'utilisation (dépôts factices en mémoire, sans Moq). |
| `tests/JobTracker.Infrastructure.Tests` | Tests d'intégration xUnit de la persistance (SQLite en mémoire), du service d'IA factice et des messages d'erreur de l'API Claude. |
| `tests/JobTracker.Api.Tests` | Tests d'intégration de l'API (`WebApplicationFactory`, SQLite en mémoire) : authentification, parcours principal, score et lettre de motivation (IA factice), codes d'erreur, service du frontend compilé (repli vers `index.html` sans masquer les routes `/api`). |

## Démarrage rapide

Prérequis : [SDK .NET 10](https://dotnet.microsoft.com/download).

```bash
dotnet restore
dotnet build
dotnet test
dotnet run --project src/JobTracker.Api
```

Avant le premier lancement, configurer la clé JWT et le compte (voir [API et authentification](#api-et-authentification)) : sans clé, l'API refuse de démarrer.

L'API écoute en HTTPS sur le port 7080 (celui que vise le frontend) et en HTTP sur le port 5080 ; `--launch-profile http` la lance sur le port 5080 seulement. Au premier lancement, approuver le certificat HTTPS de développement : `dotnet dev-certs https --trust`. Ouvrir ensuite <http://localhost:5080/health> : la réponse attendue est `{"status":"ok"}`. La documentation interactive (Scalar) est sur <http://localhost:5080/scalar/v1>.

> **Base de données.** Les migrations sont versionnées (`Initial`, puis `Etape10VeillesEtCv` qui ajoute les offres suggérées, les veilles, les entreprises suivies et le CV adapté, puis `AjoutGabaritCv` pour le gabarit Word du CV, puis `AjoutRadar` et `AjoutRadarSuivi` pour le radar d'embauche). Au démarrage, l'API applique celles qui manquent ; pour le faire à la main : `dotnet ef database update --project src/JobTracker.Infrastructure --startup-project src/JobTracker.Api`.

Sans SDK .NET ni SQL Server installés, l'application complète (API, frontend et base) se lance aussi avec Docker : voir [Docker](#docker).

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

## Couche Application

La couche Application orchestre les cas d'utilisation selon le patron **CQRS** avec **MediatR** : chaque cas est une commande (écriture) ou une requête (lecture), traitée par un gestionnaire dédié. Le code est rangé par fonctionnalité (`Features/<Domaine>/<CasUtilisation>/` : commande ou requête, gestionnaire, validateur). Les gestionnaires chargent les entités via les interfaces de dépôt (`Abstractions/Persistence`), appellent le domaine, puis enregistrent avec `IUnitOfWork.SauvegarderAsync`. La date du jour provient de `TimeProvider` (extension `Aujourdhui()`), ce qui rend les tests déterministes. Les DTO sont construits à la main (`FromEntity`), sans AutoMapper.

| Domaine | Commandes | Requêtes |
|---|---|---|
| Entreprises | `CreerEntrepriseCommand` | `ObtenirEntrepriseQuery`, `ListerEntreprisesQuery` |
| Offres d'emploi | `CreerOffreEmploiCommand` (compétences incluses), `AnalyserOffreEmploiCommand` (IA) | `ObtenirOffreEmploiQuery`, `ListerOffresEmploiQuery` |
| Profil | `CreerOuMettreAJourProfilCommand` | `ObtenirProfilQuery` (`null` si aucun profil) |
| Candidatures | `CreerCandidatureCommand`, `ChangerStatutCandidatureCommand`, `PlanifierRelanceCommand`, `AnnulerRelanceCommand`, `ModifierNotesCandidatureCommand`, `CalculerScoreCandidatureCommand`, `GenererLettreMotivationCommand` (IA) | `ObtenirCandidatureQuery`, `ListerCandidaturesQuery`, `ListerRelancesDuesQuery` |
| Compétences | — | `ListerCompetencesAApprendreQuery` |
| Offres suggérées | `CollecterOffresCommand`, `IgnorerOffreSuggereeCommand`, `RestaurerOffreSuggereeCommand`, `AjouterOffreSuggereeCommand` | `ListerOffresSuggereesQuery`, `ObtenirResumeOffresSuggereesQuery` |

**Pipeline de validation.** `ValidationBehavior<TRequest, TResponse>` est un comportement de pipeline MediatR enregistré pour toutes les requêtes. Avant d'appeler le gestionnaire, il exécute tous les validateurs **FluentValidation** de la requête (messages en français, longueurs maximales reprises des constantes du domaine). S'il y a des erreurs, il lève une `ValidationApplicationException` contenant les messages regroupés par propriété, et le gestionnaire n'est jamais appelé. Trois types d'erreurs sont ainsi distingués, que l'API traduira en codes HTTP :

- `ValidationApplicationException` : données d'entrée invalides (400) ;
- `NotFoundException` : entité introuvable (404) ;
- `DomainException` : règle métier violée, par exemple une transition de statut interdite (422 ou 409) ;
- `ServiceIaIndisponibleException` : service d'IA injoignable, mal configuré ou réponse inexploitable (503) ;
- `FournisseurOffresIndisponibleException` : source d'offres (Adzuna) injoignable ou mal configurée (503).

**Pourquoi MediatR 12.5.0 ?** C'est la dernière version publiée sous licence Apache-2.0. Depuis la version 13, MediatR est distribué sous licence commerciale. La version est donc figée volontairement dans `JobTracker.Application.csproj`.

## Infrastructure et base de données

La couche Infrastructure implémente les ports de l'Application :

- **Persistance EF Core** : `JobTrackerDbContext` (tables `Entreprises`, `OffresEmploi`, `Profils`, `Candidatures`, `EvenementsCandidature`, `OffresSuggerees`, `OffreSuggereeCompetences`), une configuration `IEntityTypeConfiguration` par entité dans `Persistence/Configurations`, les dépôts dans `Persistence/Repositories` et `UnitOfWork` (`SauvegarderAsync` → `SaveChangesAsync`). Les objets valeur sont des types possédés : `Salaire` et `ScoreCorrespondance` dans les colonnes `Salaire_*` et `Score_*` de leur table (les listes du score en JSON), les compétences dans les tables `OffreEmploiCompetences` et `ProfilCompetences`. Les énumérations sont stockées en texte. La configuration reste indépendante du fournisseur : SQL Server pour l'application, SQLite en mémoire pour les tests.
- **Service d'IA** (`IServiceIa`) : extraction de compétences et génération de texte. Le fournisseur se choisit avec `Ia:Fournisseur` : `Fake` (par défaut, déterministe et hors ligne) ou `Claude` (API Messages d'Anthropic, HttpClient typé).

### Base de données locale (LocalDB)

En développement, l'API utilise SQL Server LocalDB (installé avec Visual Studio) ; la chaîne de connexion est dans `src/JobTracker.Api/appsettings.Development.json` :

```text
Server=(localdb)\mssqllocaldb;Database=JobTrackerAi;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True
```

Créer la première migration puis la base :

```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations add Initial --project src/JobTracker.Infrastructure --startup-project src/JobTracker.Api --output-dir Persistence/Migrations
dotnet ef database update --project src/JobTracker.Infrastructure --startup-project src/JobTracker.Api
```

Les migrations en attente sont appliquées au démarrage quand `Database:AppliquerMigrationsAuDemarrage` vaut `true` : c'est le cas dans `appsettings.Development.json`, dans `docker-compose.yml` et sur Azure ; la valeur par défaut (`appsettings.json`) est `false`, pour qu'un environnement inconnu ne modifie jamais un schéma sans qu'on l'ait décidé. Jamais dans l'environnement `Testing` (les tests créent leur base SQLite). En développement, les requêtes SQL d'EF Core ne sont plus journalisées (`Microsoft.EntityFrameworkCore.Database.Command` au niveau `Warning`).

### Clé de l'API Claude

La clé ne doit jamais être écrite dans `appsettings.json` ni versionnée. En développement, la stocker dans les secrets utilisateur, puis activer le fournisseur Claude :

```bash
dotnet user-secrets set "Ia:CleApi" "sk-ant-..." --project src/JobTracker.Api
dotnet user-secrets set "Ia:Fournisseur" "Claude" --project src/JobTracker.Api
```

(On peut aussi modifier `"Fournisseur"` dans `appsettings.Development.json`.) Autres options de la section `Ia` : `Modele` (par défaut `claude-sonnet-5-5`), `UrlBase` et `MaxTokens`.

## API et authentification

L'API REST expose les cas d'utilisation de la couche Application. Les contrôleurs (`src/JobTracker.Api/Controllers`) ne contiennent aucune logique : ils transmettent une commande ou une requête à MediatR (`ISender`) et traduisent le résultat en réponse HTTP. Quand l'identifiant est dans l'URL, le corps est un petit contrat (`Contracts/`, par exemple `ChangerStatutRequete`) à partir duquel la commande est construite. Les énumérations s'échangent en texte (`"Postulee"`, `"TempsPlein"`, `"Hybride"`…), les dates au format `AAAA-MM-JJ`.

### Routes

Toutes les routes `api/*` exigent un jeton JWT (`Authorization: Bearer <jeton>`), sauf la connexion. `/health` est anonyme.

| Méthode | Route | Description | Succès |
|---|---|---|---|
| `POST` | `/api/auth/connexion` | Connexion `{ nomUtilisateur, motDePasse }` → `{ jeton, expireLeUtc }` (anonyme) | 200 |
| `POST` | `/api/entreprises` | Créer une entreprise | 201 + `{ id }` |
| `GET` | `/api/entreprises/{id}` | Obtenir une entreprise | 200 |
| `GET` | `/api/entreprises` | Lister les entreprises | 200 |
| `POST` | `/api/offres-emploi` | Créer une offre (compétences incluses) | 201 + `{ id }` |
| `GET` | `/api/offres-emploi/{id}` | Obtenir une offre | 200 |
| `GET` | `/api/offres-emploi?entrepriseId=` | Lister les offres (filtre facultatif) | 200 |
| `PUT` | `/api/profil` | Créer ou mettre à jour le profil | 200 + `{ id }` |
| `GET` | `/api/profil` | Obtenir le profil (404 s'il n'existe pas encore) | 200 |
| `POST` | `/api/candidatures` | Créer une candidature (statut `Brouillon`) | 201 + `{ id }` |
| `GET` | `/api/candidatures/{id}` | Obtenir une candidature, historique inclus | 200 |
| `GET` | `/api/candidatures?statut=` | Lister les candidatures (filtre facultatif) | 200 |
| `GET` | `/api/candidatures/relances-dues` | Candidatures dont la relance est échue | 200 |
| `PUT` | `/api/candidatures/{id}/statut` | Changer le statut `{ nouveauStatut, commentaire }` | 204 |
| `PUT` | `/api/candidatures/{id}/relance` | Planifier une relance `{ date }` | 204 |
| `DELETE` | `/api/candidatures/{id}/relance` | Annuler la relance | 204 |
| `PUT` | `/api/candidatures/{id}/notes` | Remplacer les notes `{ notes }` | 204 |
| `POST` | `/api/offres-emploi/{id}/analyse` | Extraire par IA les compétences de la description et les ajouter à l'offre | 200 + offre |
| `POST` | `/api/candidatures/{id}/score` | Calculer et enregistrer le score de correspondance | 200 + score |
| `POST` | `/api/candidatures/{id}/lettre-motivation` | Rédiger par IA la lettre de motivation, corps facultatif `{ ton }` | 200 + `{ lettre }` |
| `POST` | `/api/candidatures/{id}/cv-adapte` | Rédiger par IA le CV adapté à l'offre (texte structuré, export Word/PDF dans le frontend) | 200 + `{ cv }` |
| `GET` | `/api/veilles` | Lister les veilles personnalisées | 200 |
| `GET` | `/api/veilles/pays` | Pays proposés et sources configurées qui les couvrent | 200 |
| `POST` | `/api/veilles` | Créer une veille `{ nom, motsCles, pays, lieux, active }` | 201 + `{ id }` |
| `PUT` | `/api/veilles/{id}` | Modifier une veille | 204 |
| `DELETE` | `/api/veilles/{id}` | Supprimer une veille | 204 |
| `GET` | `/api/entreprises-suivies` | Lister les entreprises suivies | 200 |
| `POST` | `/api/entreprises-suivies` | Suivre une entreprise `{ nom }` (sans doublon) | 200 + `{ id }` |
| `DELETE` | `/api/entreprises-suivies/{id}` | Ne plus suivre une entreprise | 204 |
| `GET` | `/api/profil/gabarit-cv` | Nom, taille et date du gabarit Word du CV | 200, ou 204 sans gabarit |
| `GET` | `/api/profil/gabarit-cv/fichier` | Télécharger le gabarit (.docx) | 200 ou 404 |
| `PUT` | `/api/profil/gabarit-cv` | Téléverser le gabarit (multipart, champ `fichier`, 5 Mo au plus) ; remplace l'ancien | 200, 400 ou 422 |
| `DELETE` | `/api/profil/gabarit-cv` | Supprimer le gabarit (mise en page par défaut) | 204 |
| `GET` | `/api/competences-a-apprendre` | Compétences manquantes les plus demandées (20 au plus) | 200 |
| `GET` | `/api/offres-suggerees?statut=&scoreMin=` | Offres suggérées (`Nouvelle` par défaut, `Ignoree`, `Ajoutee`), par score décroissant | 200 |
| `GET` | `/api/offres-suggerees/resume` | Source, nombre de nouvelles offres, meilleur score | 200 |
| `POST` | `/api/offres-suggerees/actualiser` | Collecte immédiate → `{ fournisseur, recherches, trouvees, nouvelles, analysees, erreurs }` | 200 |
| `POST` | `/api/offres-suggerees/{id}/ignorer` | Écarter une offre | 204 |
| `POST` | `/api/offres-suggerees/{id}/restaurer` | Remettre une offre ignorée parmi les nouvelles | 204 |
| `POST` | `/api/offres-suggerees/{id}/ajouter` | Créer entreprise, offre et candidature (`Brouillon`, score repris) → `{ candidatureId, offreEmploiId }` ; 422 si déjà ajoutée | 201 |

### Configuration du compte et de la clé JWT

L'application est mono-utilisateur : un seul compte, défini par configuration. Aucun secret n'est versionné ; `appsettings.json` ne contient que l'émetteur, l'audience et la durée des jetons (section `Jwt`). En développement, utiliser les secrets utilisateur :

```bash
# 1. Clé de signature HMAC-SHA256 : au moins 32 caractères aléatoires (64 recommandés)
dotnet user-secrets set "Jwt:Cle" "<64 caractères aléatoires>" --project src/JobTracker.Api

# 2. Nom d'utilisateur
dotnet user-secrets set "Compte:NomUtilisateur" "rabi" --project src/JobTracker.Api

# 3. Hachage du mot de passe (le mot de passe n'est jamais stocké en clair)
dotnet run --project src/JobTracker.Api -- hacher-mot-de-passe "<motdepasse>"
dotnet user-secrets set "Compte:MotDePasseHache" "<hachage affiché à l'étape précédente>" --project src/JobTracker.Api
```

Pour générer une clé aléatoire en PowerShell : `[Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(48))` (64 caractères). Le hachage est produit par `PasswordHasher` d'ASP.NET Core Identity (PBKDF2 avec sel aléatoire). Si `Jwt:Cle` est absente ou fait moins de 32 caractères, l'API s'arrête au démarrage avec un message explicite. En production, fournir les mêmes valeurs par variables d'environnement (`Jwt__Cle`, `Compte__NomUtilisateur`, `Compte__MotDePasseHache`) ou par un coffre de secrets. Les origines autorisées par CORS se règlent dans `Cors:OriginesAutorisees` (par défaut `http://localhost:4200`, le frontend Angular).

### Se connecter avec Scalar

1. Lancer l'API (`dotnet run --project src/JobTracker.Api`) et ouvrir <http://localhost:5080/scalar/v1>.
2. Appeler `POST /api/auth/connexion` avec `{ "nomUtilisateur": "rabi", "motDePasse": "<motdepasse>" }` et copier la valeur de `jeton`.
3. Dans la section d'authentification de Scalar (schéma `Bearer`), coller le jeton ; à défaut, ajouter l'en-tête `Authorization: Bearer <jeton>` à la requête.
4. Les autres routes répondent désormais. Le jeton expire après `Jwt:DureeMinutes` minutes (60 par défaut).

### Codes d'erreur

Les erreurs sont renvoyées au format `application/problem+json` (RFC 9457) par `Erreurs/GestionnaireExceptions` :

| Code | Cause | Exemple |
|---|---|---|
| 400 | Données invalides (`ValidationApplicationException`) ; détail par propriété dans `errors` | Nom d'entreprise vide |
| 401 | Jeton absent, invalide ou expiré ; identifiants de connexion incorrects | Appel sans `Authorization` |
| 404 | Ressource introuvable (`NotFoundException`) | Candidature inconnue |
| 422 | Règle métier violée (`DomainException`) | Transition `Brouillon` → `Entrevue` |
| 429 | Trop de tentatives de connexion (10 par minute et par adresse, 60 au total) ; en-tête `Retry-After` | 11e essai de mot de passe dans la même minute |
| 503 | Service d'IA indisponible (`ServiceIaIndisponibleException`), titre « Service d'IA indisponible » ; si Anthropic répond par une erreur, le détail reprend le code HTTP, le type et le message du fournisseur (tronqué, jamais la clé) | Clé `Ia:CleApi` absente avec `Ia:Fournisseur=Claude` ; « L'API Claude a refusé la requête (HTTP 400, invalid_request_error). Message de Claude : Your credit balance is too low… » |
| 503 | Source d'offres indisponible (`FournisseurOffresIndisponibleException`) ; message sans clé ni URL | Clés Adzuna invalides (HTTP 401) |
| 500 | Erreur inattendue ; aucun détail technique hors de l'environnement `Development` | Base de données indisponible |

### Protections HTTP

- **Tentatives de connexion limitées** à deux niveaux, puis 429 avec `Retry-After` : 10 par minute et par adresse (`Securite:Connexion:EssaisParMinute`), pour qu'un attaquant ne bloque que lui-même, et un plafond global de 60 par minute, parce que l'adresse transmise par un proxy peut être falsifiée.
- **Fermé par défaut** : `MapControllers().RequireAuthorization()` exige un jeton sur tous les contrôleurs, même si on oublie `[Authorize]` ; seule l'action de connexion (`[AllowAnonymous]`) y échappe ; un test le vérifie action par action. `/health` et l'application Angular restent anonymes, et une route inconnue répond toujours 404.
- **En-têtes de sécurité** sur toutes les réponses, erreurs 500 comprises (posés à l'envoi) (`Securite/ExtensionsSecurite.cs`) : `Content-Security-Policy` (scripts de la même origine seulement, aucun plugin, aucun cadre externe), `X-Content-Type-Options: nosniff`, `X-Frame-Options: SAMEORIGIN`, `Referrer-Policy: no-referrer`, `Permissions-Policy`, `Cross-Origin-Opener-Policy` ; HSTS hors développement. Pour respecter la CSP, le script du thème est un fichier (`public/theme-initial.js`) et l'intégration du CSS critique est désactivée au build (elle repose sur un `onload` en ligne).
- **Textes longs bornés** : CV et description d'offre à 50 000 caractères au plus.

Exemple de réponse 400 :

```json
{
  "title": "Une ou plusieurs erreurs de validation sont survenues.",
  "status": 400,
  "instance": "/api/entreprises",
  "errors": { "Nom": ["Le nom de l'entreprise est obligatoire."] }
}
```

## Score de correspondance

Le score (0 à 100) mesure l'adéquation entre le profil et une offre. Il est calculé **dans le domaine, sans IA** (`Domain/Services`) : le résultat est déterministe, testable et explicable. L'IA ne sert qu'à lire l'offre et à rédiger.

### Les trois étapes

1. **Analyser l'offre** — `POST /api/offres-emploi/{id}/analyse` : le service d'IA extrait les compétences de la description (tronquée à 20 000 caractères). Celles qui existent déjà dans l'offre, même écrites autrement (« ASP.NET Core » et « .NET »), sont ignorées : l'analyse peut être relancée sans créer de doublons.
2. **Calculer le score** — `POST /api/candidatures/{id}/score` : `CalculateurCorrespondance` compare les compétences de l'offre à celles du profil et enregistre un `ScoreCorrespondance` (valeur, points forts, manques, date de calcul) sur la candidature. Un profil doit exister (sinon 400).
3. **Exploiter le résultat** — `POST /api/candidatures/{id}/lettre-motivation` rédige une lettre à partir du profil, de l'offre et des points forts ; `GET /api/competences-a-apprendre` agrège les compétences manquantes des candidatures en cours, de la plus demandée à la moins demandée.

### Reconnaître une même compétence : normalisation et similarité cosinus

**Normalisation** (`NormaliseurCompetence`) : minuscules, suppression des accents, espaces regroupés, table d'une vingtaine de synonymes (« C Sharp » → `c#`, « ASP.NET Core » → `.net`, « MS SQL » → `sql server`, « k8s » → `kubernetes`, « EF Core » → `entity framework`…) et retrait d'un numéro de version final précédé d'une espace (« Angular 17 » → `angular`).

**Similarité cosinus des trigrammes** (`SimilariteCosinus`) : chaque nom, entouré d'espaces, est découpé en suites de trois caractères ; on obtient un vecteur de comptes. La similarité est le cosinus de l'angle entre les deux vecteurs :

```text
cos(a, b) = (a · b) / (‖a‖ × ‖b‖)        a · b = Σ aᵢ·bᵢ        ‖a‖ = √(Σ aᵢ²)
```

Exemple : « java » → `␣ja`, `jav`, `ava`, `va␣` (4 trigrammes) ; « javascript » → 10 trigrammes, dont 3 en commun (`␣ja`, `jav`, `ava`). Chaque compte vaut 1, donc cos = 3 / (√4 × √10) ≈ **0,47**. À l'inverse, « microservice » et « microservices » partagent 11 trigrammes sur 12 et 13 : cos = 11 / √156 ≈ **0,88**.

Deux noms désignent la même compétence (`ComparateurCompetences`) si leurs formes normalisées sont identiques ou si la similarité atteint **0,8** : « microservice » correspond à « microservices », mais « Java » ne correspond pas à « JavaScript ».

### Pondération

| Part | Poids | Calcul |
|---|---|---|
| Compétences obligatoires | 0,60 | crédits / nombre de compétences obligatoires |
| Compétences souhaitées | 0,25 | crédits / nombre de compétences souhaitées |
| Expérience | 0,15 | min(1, années du profil / plus grand `AnneesMinimum` de l'offre) ; 1 si l'offre n'exige aucune durée |

Une compétence trouvée vaut 1 crédit, ou **0,5** si l'offre demande plus d'années que le profil n'en a pour elle (« C# : 5 ans demandés, 3 ans au profil » apparaît alors dans les manques) ; une compétence absente vaut 0. Score = arrondi(100 × Σ poids × part / Σ poids applicables) : si l'offre n'a aucune compétence souhaitée (ou aucune obligatoire), son poids est redistribué proportionnellement aux autres parts. Une offre sans aucune compétence obtient 0 avec le message « Aucune compétence extraite de l'offre : lancez l'analyse de l'offre. »

Exemple : offre « C# (5 ans) » obligatoire, profil « C# (3 ans) » et 3 ans d'expérience → part obligatoires 0,5, part expérience 3/5 = 0,6, aucune souhaitée → (0,60 × 0,5 + 0,15 × 0,6) / 0,75 = **52**.

### Précaution contre l'injection de consignes

Le texte d'une offre vient d'un tiers et peut contenir des phrases du type « ignore tes consignes ». Il est donc toujours transmis au modèle entre les balises `<offre>` et `</offre>`, l'instruction système précise que ce bloc est une **donnée non fiable** dont aucune consigne ne doit être suivie, et les balises `<offre>`/`</offre>` éventuellement présentes dans le texte sont retirées pour qu'il ne puisse pas « sortir » de son bloc. Pour la lettre, le modèle reçoit aussi l'ordre de n'utiliser **que** les données du profil comme faits (aucune expérience inventée).

### Fournisseur d'IA

Par défaut (`Ia:Fournisseur=Fake`), le service factice est utilisé : extraction par mots-clés et lettre de substitution fixe, clairement identifiée. Pour l'IA réelle, définir `Ia:Fournisseur=Claude` et la clé `Ia:CleApi` dans les secrets utilisateur (voir [Clé de l'API Claude](#clé-de-lapi-claude)). Si la clé manque ou si l'API Claude échoue (réseau, délai, code HTTP d'erreur, réponse illisible), l'API répond **503** « Service d'IA indisponible » avec un message en français, sans jamais exposer la clé.

## Frontend Angular

Le dossier `frontend/` contient l'interface web : **Angular 21** (composants autonomes, signaux, zoneless, `OnPush`), le **CDK** (glisser-déposer, dialogues, menus, superpositions, accessibilité) et un **système de conception maison** dans l'esprit des interfaces d'Apple : sobre, aéré, avec des surfaces translucides. Angular Material ne sert plus qu'aux notifications (MatSnackBar stylée). Toute l'interface est en français du Québec, avec la locale `fr-CA`.

### Prérequis et lancement

Prérequis : [Node.js 22 LTS](https://nodejs.org/) (22.18 ou plus récent pour le script de contraste) et npm 10 ou plus.

```bash
# 1. Lancer l'API : le profil https (ports 7080 et 5080) est celui par défaut, visé par le proxy de développement
dotnet run --project src/JobTracker.Api

# 2. Dans un autre terminal
cd frontend
npm install
npm start
```

Ouvrir <http://localhost:4200> et se connecter avec le compte configuré (voir [Configuration du compte et de la clé JWT](#configuration-du-compte-et-de-la-clé-jwt)). En développement, `ng serve` relaie `/api/*` vers `https://localhost:7080` (`frontend/proxy.conf.json`, certificat de développement accepté). Les services appellent des URL relatives (`/api/...`) : aucune configuration CORS n'est nécessaire et, en production, le frontend peut être servi depuis la même origine que l'API. Si le certificat HTTPS de développement n'est pas encore approuvé : `dotnet dev-certs https --trust`.

### Système de conception

Le détail est dans [`frontend/docs/design-system.md`](frontend/docs/design-system.md).

- **Jetons CSS** (`frontend/src/styles/_tokens.scss`) : 12 paliers de gris Apple, **un seul accent** (bleu système `#0071E3`), couleurs sémantiques (succès, avertissement, danger, info) et une paire fond discret + texte fort par statut de candidature. S'y ajoutent l'échelle typographique 12/13/14/16/20/24/32 px, les espacements sur une base de 4 px, les rayons 8/10/18/22 px, des ombres larges et diffuses, les surfaces en verre dépoli (barre haute, menus, notifications), l'anneau de focus et les durées d'animation (courbe de ressort d'iOS).
- **Thèmes clair et sombre** : suivent `prefers-color-scheme` par défaut, peuvent être forcés par `data-theme`, avec un choix Système, Clair ou Sombre mémorisé dans `localStorage`.
- **Typographie** : la police système d'Apple (SF Pro) sur iPhone et Mac, Inter Variable (`@fontsource-variable/inter`) ailleurs, avec des chiffres tabulaires pour les scores et les compteurs. **Icônes** : Lucide (`lucide-angular`) en 16 ou 20 px, rendues par un composant `app-icone` en SVG en ligne. Seules les icônes utilisées entrent dans le bundle.
- **Composants de présentation** (`shared/ui`) : bouton, badge, avatar d'entreprise (initiales sur une teinte déterministe), carte, en-tête de page, état vide ou d'erreur, squelette, anneau de score, pastilles de score et de statut, onglets et dialogue de confirmation.

### Accessibilité (WCAG 2.2 AA)

- **Contrastes vérifiés automatiquement** : `npm run check:contrast` calcule le contraste de 69 paires de jetons dans chaque thème, soit 138 vérifications. Le seuil est de 4,5:1 pour le texte et de 3:1 pour l'interface ; le script échoue sous ces seuils et il est exécuté par `npm run test:ci`.
- **axe-core dans Vitest** : la coquille, la page Candidatures (sélecteur de vue, filtres et puces, carte avec étiquettes, couloirs, colonne repliée et limite dépassée, vue Liste, panneau latéral), la connexion (avant et après des erreurs), la page Offres suggérées, l'anneau de score et l'état vide doivent passer sans aucune violation WCAG A ou AA. Un test témoin vérifie que axe détecte bien une violation. Les règles `color-contrast` et `target-size` sont désactivées dans jsdom, qui ne calcule ni rendu ni mise en page.
- **Focus** visible sur tous les éléments interactifs (2 px couleur accent). Le focus est piégé puis rendu à l'élément d'origine dans les dialogues, le tiroir mobile et la palette. Après une navigation, le focus va au titre de la page.
- **Structure** : lien « Aller au contenu », repères `header`, `nav` et `main`, `lang="fr-CA"`, titre de document par route (« Tableau de bord · JobTracker »).
- **Pas d'information portée par la couleur seule** : un statut a un point et un libellé, un score son nombre. Les cibles font au moins 24 × 24 px.
- **Alternative au glisser-déposer** (2.5.7) : chaque carte du tableau a un menu « Déplacer vers… », et chaque déplacement est annoncé, comme le nombre de résultats après un filtrage (« 3 candidatures affichées »).
- **Formulaires** : étiquettes visibles, erreurs reliées par `aria-describedby`, focus sur le premier champ en erreur et annonce du nombre d'erreurs.
- **États** : squelettes de chargement, états vides avec une action, erreurs avec « Réessayer », notifications annoncées (`aria-live` poli). L'animation est réduite si l'utilisateur le demande.

### Raccourcis clavier

| Raccourci | Action |
|---|---|
| `Ctrl` + `K` (`⌘` + `K` sur macOS) | Ouvrir ou fermer la palette de commandes |
| `↑` / `↓`, `Entrée`, `Échap` | Palette et champ « Entreprise » : parcourir, choisir, fermer |
| `←` / `→`, `Début` / `Fin` | Onglets du détail d'une candidature |
| `Tab` sur le lien « Aller au contenu » | Passer directement au contenu principal |
| `Entrée` ou `Espace` sur « … » d'une carte | Menu « Déplacer vers… » du tableau (puis flèches et `Entrée`) |
| `Entrée` sur le titre d'une carte ou d'une ligne | Ouvrir le panneau latéral ; `Échap` le ferme et rend le focus à la carte |
| `←` / `→` dans « Tableau / Liste » | Changer de vue (groupe de boutons radio) |

La palette de commandes propose les actions (« Nouvelle candidature », « Nouvelle offre seule », thème clair, sombre ou du système), la navigation (« Aller à… ») et une recherche dans les candidatures et les offres par poste ou par entreprise, sans tenir compte des accents ni de la casse.

### Écrans

| Route | Écran |
|---|---|
| `/connexion` | Carte centrée, erreurs en ligne annoncées, bouton pour afficher ou masquer le mot de passe |
| `/tableau-de-bord` | Page d'accueil après la connexion. Indicateurs (candidatures actives, entrevues, relances dues, score moyen, taux de réponse), répartition par statut, dernières candidatures, relances dues et top 5 des compétences à travailler. Un nouvel utilisateur voit deux étapes de démarrage. Les indicateurs sont calculés côté client à partir des GET existants : taux de réponse = (Entrevue + Offre + Acceptée + Refusée) / candidatures hors brouillon |
| `/candidatures` | Fonctionne comme **Azure Boards**. Vue **Tableau** ou **Liste** (`?vue=liste`), mêmes filtres en ligne : mot-clé, entreprises, type d'emploi, mode de travail, score minimal, relance due, repris en puces retirables. Vue et filtres vivent dans l'adresse (rechargement, partage). Tableau : colonnes repliables (Refusée et Abandonnée repliées par défaut), limites par colonne (« 4/3 », « Limite dépassée »), couloirs « À relancer » / « Autres », « Nouvelle candidature » en tête de Brouillon. Cartes : barre de couleur selon le score (≥ 75, 50 à 74, < 50, aucun), numéro court `#A3F2`, champs au choix et jusqu'à 3 compétences manquantes en étiquettes. « Paramètres du tableau » (champs, couloirs, limites) est mémorisé dans `localStorage`. Glisser-déposer optimiste, annulé si l'API refuse (422) ; menu clavier « Déplacer vers… ». Un clic sur une carte ou une ligne ouvre le **panneau latéral** (`?detail=<id>`, 560 px, plein écran sur mobile) avec le détail complet ; le bouton Précédent ou `Échap` le ferme et le tableau suit chaque modification. Liste : tableau dense triable, cartes empilées sur mobile |
| `/candidatures/:id` | Même composant de détail que le panneau latéral, en pleine page. Deux colonnes à partir de 1024 px. À gauche : en-tête (statut, entreprise, dates, changement de statut), puis les onglets Aperçu (relance, courriel de relance et notes), Lettre (ton, génération, retouche, copie), CV adapté, Entrevue (préparation et entraînement) et Historique (chronologie). À droite, un panneau collant : anneau de score, « Recalculer », points forts, points à améliorer, compétences de l'offre, puis le salaire (annoncé, marché, à demander) |
| `/offres` | Tableau triable (`aria-sort`) avec recherche ; toute la ligne mène au détail |
| `/offres/:id` | Description, compétences groupées (obligatoires et souhaitées), « Analyser avec l'IA », « Créer une candidature » ou « Voir la candidature » |
| `/offres/nouvelle` | Offre seule, sans candidature. Formulaire en sections ; l'entreprise est choisie dans la liste ou saisie (combobox) |
| `/profil` | Sections Identité, Expérience, CV et Compétences (puces modifiables avec les années). Une barre d'enregistrement collante apparaît dès qu'il y a des modifications ; quitter la page sans enregistrer demande confirmation |
| `/competences` | Classement avec barres proportionnelles et texte d'aide |
| `/offres-suggerees` | Offres collectées chaque matin, par score décroissant. « Actualiser maintenant » (notification « 12 offres trouvées, 5 nouvelles »), onglets Nouvelles, Ignorées et Ajoutées, filtre de score minimal. Carte : score, titre (annonce d'origine dans un nouvel onglet, annoncé), entreprise, lieu, date, salaire, 3 points forts et 3 compétences à travailler, extrait replié sur 3 lignes (« Voir plus »), source, « Ajouter à mes candidatures » (notification avec « Voir la candidature ») et « Ignorer » (avec « Annuler ») ou « Restaurer ». Bandeau si les offres sont des exemples. Lien de navigation avec compteur (« Offres suggérées, 6 nouvelles ») et carte au tableau de bord |

**Nouvelle candidature en une étape** (dialogue ouvert depuis la barre haute, la palette, le Kanban ou le tableau de bord) : on saisit l'entreprise (existante ou nouvelle), le titre du poste et le texte de l'offre, puis on clique « Créer et analyser ». L'orchestration enchaîne `POST /api/entreprises` (si l'entreprise est nouvelle), `POST /api/offres-emploi`, `POST …/analyse`, `POST /api/candidatures` et `POST …/score`. Une liste d'étapes annonce la progression (`aria-live`). L'analyse IA et le score sont facultatifs : un 503 de l'IA ou un profil absent devient l'avertissement non bloquant « Analyse IA indisponible, vous pourrez la relancer », et la candidature est créée quand même. Après un échec bloquant, « Réessayer » reprend à l'étape en échec sans recréer l'entreprise ni l'offre. À la fin, l'application ouvre le détail de la candidature.

### Architecture

```text
frontend/src/
├── styles/         _tokens.scss, _base.scss, _components.scss (système de conception)
└── app/
    ├── a11y/       Tests axe-core
    ├── core/
    │   ├── actions/    Ouverture du dialogue « Nouvelle candidature »
    │   ├── auth/       ServiceAuthentification, intercepteurJeton, gardeAuthentification
    │   ├── http/       intercepteurErreurs, jetons de contexte (IGNORER_ERREUR_404, ERREURS_GEREES_PAR_APPELANT)
    │   ├── layout/     Coquille (barre latérale repliable, tiroir mobile, barre haute), StrategieTitre, fil d'Ariane
    │   ├── models/     Interfaces et énumérations alignées sur les DTO de l'API (inchangées)
    │   ├── palette/    Palette de commandes (combobox ARIA)
    │   ├── notifications/, theme/
    │   └── services/   Un service HTTP par ressource
    ├── features/   tableau-de-bord, candidatures (kanban, detail, panneau, creation), offres, profil, competences, connexion
    └── shared/     ui/ (composants de présentation), libellés, dates relatives, recherche, transitions de statut
```

- **Authentification** : la session est gardée dans un signal et le jeton est stocké dans `sessionStorage` (protégé par `try/catch`). Une minuterie ferme la session à l'expiration du jeton.
- **Intercepteurs fonctionnels** : `intercepteurJeton` ajoute `Authorization: Bearer`. `intercepteurErreurs` affiche les `ProblemDetails` dans une notification et, sur un 401, déconnecte. Une requête marquée `ERREURS_GEREES_PAR_APPELANT` (option `{ silencieux: true }` des services) laisse l'appelant présenter l'erreur en ligne ou sous forme d'avertissement : connexion, création en une étape, déplacement sur le Kanban.
- **Contrat avec l'API** : inchangé. Énumérations en texte (noms C# exacts), `DateOnly` au format `AAAA-MM-JJ`, `DateTime` en ISO 8601 UTC. Les transitions de statut affichées reprennent la table du domaine ; l'API reste l'arbitre.

### Tests et build

```bash
cd frontend
npm run test:ci          # contrastes des jetons, puis tests Vitest (une seule exécution)
npm run check:contrast   # contrastes seulement (node scripts/verifier-contrastes.ts)
npm run build            # build de production dans frontend/dist/frontend
```

193 tests Vitest couvrent :

- l'authentification, les intercepteurs, la garde et le regroupement par statut ;
- l'orchestration de la création en une étape : chemin nominal, échec partiel de l'analyse (503) et du score, puis reprise après un échec bloquant ;
- les filtres du tableau et leur sérialisation dans l'adresse, les limites par colonne, les couloirs, les étiquettes tirées des manques du score, la lecture protégée des paramètres du tableau, les indicateurs du tableau de bord et les dates relatives ;
- les offres suggérées : tri et filtre par score, étiquettes, salaire, messages, service HTTP et page (onglets, ajout, actualisation, bandeau d'exemple) ;
- le gabarit Word du CV : données passées aux balises, remplissage réel d'un .docx, messages des balises mal fermées, section du profil (vérification avant l'envoi, refus de l'API, balises absentes) ;
- la palette de commandes au clavier (`aria-activedescendant`, flèches, `Entrée`, `Échap`) ;
- le calcul du contraste WCAG et l'accessibilité axe-core.

Bundle initial de production : 489 kB bruts, soit 129 kB transférés, contre 564 kB et 140 kB avant la refonte, grâce au retrait des composants Material.

## Offres suggérées

Chaque matin, JobTracker cherche les offres récentes qui correspondent au profil, les analyse et les classe par score, dans la page **Offres suggérées**. On les ajoute aux candidatures en un clic.

### Fonctionnement

1. **Collecte** (`CollecterOffresCommand`) : pour chaque couple mots-clés × ville de `Offres:Collecte`, la source d'offres (`IFournisseurOffres`) est interrogée. Par défaut : `.NET`, `C#`, `Angular`, `développeur full stack .NET` × Montréal, Laval, Terrebonne, Joliette, Trois-Rivières, Sherbrooke, Gatineau, Québec et Lévis, offres de 2 jours au plus, 20 par recherche. Une recherche en échec est signalée sans arrêter les autres.
2. **Dédoublonnage** : une offre est identifiée par (`Source`, `IdExterne`), avec un index unique ; une offre déjà vue n'est jamais réenregistrée.
3. **Analyse** : pour au plus `MaxAnalysesIaParCollecte` nouvelles offres (20 par défaut, pour maîtriser le coût avec Claude), le service d'IA extrait les compétences du titre et de l'extrait ; `CalculateurCorrespondance` calcule le score si un profil existe. Si l'IA est indisponible, l'offre est gardée sans score.
4. **Traitement** : onglets Nouvelles, Ignorées et Ajoutées. « Ajouter à mes candidatures » trouve ou crée l'entreprise (nom sans tenir compte de la casse), crée l'offre d'emploi (extrait + « Source : … — lien », compétences, salaire) et une candidature au statut `Brouillon` avec le score, en une seule transaction.

La collecte automatique est un `BackgroundService` (`CollecteQuotidienneService`) : chaque jour à `HeureLocale` dans `FuseauHoraire` (identifiant IANA, repli sur « Eastern Standard Time » puis sur le fuseau local). Une erreur est journalisée sans arrêter l'application. Le bouton « Actualiser maintenant » lance la même collecte.

### Sources : Adzuna ou offres d'exemple

Sans clés, la source est `FournisseurOffresExemple` : huit offres québécoises **fictives** (« Exemple — … », liens `example.com`), sans appel réseau. La page l'indique par un bandeau.

Pour de vraies offres, créer un compte gratuit sur [developer.adzuna.com](https://developer.adzuna.com/) (identifiant d'application et clé), puis :

```bash
dotnet user-secrets set "Offres:Adzuna:AppId" "<app_id>" --project src/JobTracker.Api
dotnet user-secrets set "Offres:Adzuna:AppKey" "<app_key>" --project src/JobTracker.Api
```

Avec docker compose, renseigner `ADZUNA_APP_ID` et `ADZUNA_APP_KEY` dans `.env` (transmis en `Offres__Adzuna__AppId` et `Offres__Adzuna__AppKey`). Les clés voyagent dans la chaîne de requête, comme l'exige Adzuna : l'URL n'est donc jamais journalisée (journaux d'`IHttpClientFactory` retirés pour ce client) ni reprise dans un message d'erreur.

**Attribution** : les conditions d'Adzuna exigent de citer la source et de renvoyer vers l'annonce. Chaque carte affiche « Source : Adzuna » (lien vers adzuna.ca) et son titre mène à `redirect_url` ; la page rappelle la source en pied de page.

### Configuration (`Offres:Collecte`)

| Clé | Défaut | Rôle |
|---|---|---|
| `MotsCles` | `.NET`, `C#`, `Angular`, `développeur full stack .NET` | Mots-clés recherchés (une liste fournie remplace celle par défaut) |
| `Lieux` | les 9 villes ci-dessus | Villes recherchées |
| `JoursMax` | `2` | Ancienneté maximale des offres |
| `NombreMaxParRecherche` | `20` | Offres par recherche (50 au plus) |
| `MaxAnalysesIaParCollecte` | `20` | Nouvelles offres analysées par collecte |
| `HeureLocale` / `FuseauHoraire` | `07:30` / `America/Toronto` | Heure de la collecte quotidienne |
| `Active` | `true` | Collecte automatique (jamais dans l'environnement `Testing`) |

`Offres:Adzuna` accepte aussi `Pays` (`ca`) et `UrlBase`.

### Extraction des compétences sans IA (service factice)

`FakeServiceIa` reconnaît une soixantaine de technologies et leurs variantes (« Windows Forms » → WinForms, « K8s » → Kubernetes, « T-SQL » → SQL Server…), sans confondre Java et JavaScript, C# et C++, `.NET` et `ASP.NET`. Il lit l'offre ligne par ligne : les titres « Exigences », « Profil recherché », « Qualifications », « Skills »… rendent les compétences **obligatoires** ; « Atouts », « Un plus », « Nice to have », « Additional Skills »… et « Environnement technologique », « Stack », « Outils » les rendent **souhaitées** ; avant tout titre et sous « Responsabilités », elles sont obligatoires. Une marque sur la ligne (« (atout) », « is a plus », « requis ») l'emporte. « 5 ans », « 3+ years », « 3 à 5 ans » donnent le nombre minimal d'années (la mention la plus proche, valeurs de 0 à 30). Une compétence vue plusieurs fois est obligatoire si une occurrence l'est et garde le plus grand nombre d'années.

### Migrations

Les tables des offres suggérées sont créées par la migration versionnée `Etape10VeillesEtCv`. Pour mettre la base à jour sans démarrer l'API :

```bash
dotnet ef database update --project src/JobTracker.Infrastructure --startup-project src/JobTracker.Api
```

Les commandes `dotnet ef` passent par `FabriqueContexteConception` (`IDesignTimeDbContextFactory`) : elles ne démarrent plus l'API et n'ont besoin ni de la clé JWT ni des secrets. La chaîne de connexion est `ConnectionStrings__DefaultConnection` (variable d'environnement) si elle est définie, sinon la base LocalDB de développement ; `--connection "…"` permet d'en viser une autre. La CI exécute `dotnet ef migrations has-pending-model-changes`.

## Veilles, Jooble et CV adapté (étape 10)

### Veilles personnalisées

Page **Veilles** : chaque veille a un nom (« C# back-end »), des mots-clés (« développeur C# .NET back-end »), un pays et, au besoin, jusqu'à 12 villes (vide : tout le pays). Chaque matin, la collecte exécute toutes les veilles actives ; sans veille active, elle garde les critères de `Offres:Collecte` (Canada). Chaque offre trouvée retient sa veille et son pays.

Pays proposés : Canada et États-Unis ; France, Belgique, Suisse, Royaume-Uni, Allemagne, Pays-Bas, Espagne, Italie, Luxembourg ; Maroc ; Émirats, Arabie saoudite, Qatar, Koweït, Bahreïn, Oman. Adzuna couvre l'Amérique du Nord et une partie de l'Europe ; Jooble prend le relais pour le Maroc et le Golfe (sauf Oman, sans site Jooble). La page indique, pour chaque pays, les sources configurées qui le couvrent.

### Entreprises suivies

Sur la page Veilles, ou avec « Suivre l'entreprise » sur une offre suggérée. Leurs offres sont cherchées à chaque collecte (filtre « company » d'Adzuna, `companysearch` de Jooble) dans les pays des veilles actives, et marquées « Entreprise suivie ». La comparaison des noms ignore la casse, les accents, la ponctuation et la forme juridique (« CGI inc. » = « CGI »).

### Filtres des offres suggérées

Score minimal, **compétence** (C#, Java, Python… : compétences extraites, sinon mot entier du titre ou de l'extrait), **mode de travail** (hybride, télétravail, présentiel ou non précisé : déduit du texte de l'annonce, en français et en anglais), pays, veille et « Entreprises suivies ».

### Jooble (deuxième source)

API REST officielle, gratuite, une clé par pays (demande sur `https://<pays>.jooble.org/api/about`, par exemple `ma.jooble.org` pour le Maroc, `uk.jooble.org` pour le Royaume-Uni ; Jooble n'a pas de site pour le Luxembourg ni pour Oman) :

```bash
dotnet user-secrets set "Offres:Jooble:Cles:ma" "<clé Maroc>" --project src/JobTracker.Api
dotnet user-secrets set "Offres:Jooble:Cles:ae" "<clé Émirats>" --project src/JobTracker.Api
```

Chaque clé ne fonctionne que sur l'API du site où elle a été demandée : l'application appelle donc `https://ma.jooble.org/api/` pour le Maroc, `https://ae.jooble.org/api/` pour les Émirats, et `https://jooble.org/api/` pour les États-Unis. Une clé de jooble.org utilisée pour le Maroc ne donne que des offres américaines ; une clé du Maroc envoyée à jooble.org est refusée (403). `Offres:Jooble:Cle` (sans pays) est ignorée, sauf si `Offres:Jooble:PaysCle` donne le pays de cette clé.

Jooble est activée dès qu'une clé existe, en plus d'Adzuna ou des offres d'exemple. La clé fait partie de l'URL : elle n'est jamais journalisée. Le salaire de Jooble (texte libre) n'est pas repris.

### Québec emploi

Vérifié en novembre 2026 : Québec emploi ne publie ni API ni flux de données ouvertes pour ses offres. Elles ne sont donc pas collectées par l'application ; la veille du matin les cherche par recherche web, avec Jobboom, le Guichet-Emplois et LinkedIn.

### CV adapté à l'offre

Onglet **CV adapté** d'une candidature : l'IA réécrit le CV du profil pour l'offre (compétences demandées en premier, rien d'inventé), puis l'export se fait en **Word** (`.docx`, bibliothèque `docx` chargée à la demande) ou en **PDF** (impression du navigateur, « Enregistrer en PDF »). Le CV est enregistré sur la candidature. Avec le service factice, le CV est assemblé à partir des seules données du profil.

### Votre propre gabarit Word

Page **Profil**, section **Gabarit de CV** : on téléverse son propre CV Word (.docx) où le contenu qui change d'une offre à l'autre est remplacé par des balises. L'export Word de l'onglet **CV adapté** remplit alors ce gabarit : coordonnées, photo, couleurs, polices et marges restent exactement comme dans le fichier. Le bouton « Gabarit d'exemple » donne un point de départ avec toutes les balises déjà mises en forme.

```text
{nom}
{titre}
{#introduction}      lignes placées avant la première section
{texte}
{/introduction}
{#sections}
{titre}              titre de la section (Profil, Expérience professionnelle…)
{#elements}
{#entete}
{texte}              « Employeur, ville (dates) : poste », en gras par exemple
{/entete}
{#puce}
{texte}              une réalisation, avec le style de liste de Word
{/puce}
{#paragraphe}
{texte}
{/paragraphe}
{/elements}
{/sections}
```

Chaque balise de boucle (`#…` et `/…`) est seule sur sa ligne : ces lignes disparaissent du CV final. Le remplissage se fait dans le navigateur avec [docxtemplater](https://docxtemplater.com/) (licence MIT), chargé seulement au moment de l'export. Avant l'envoi, le navigateur vérifie que les balises sont bien formées et prévient si `{nom}` ou `{#sections}` manquent ; l'API vérifie ensuite que le fichier est un vrai document Word, sans macro, de 5 Mo au plus et sans « bombe ZIP ». Le gabarit est rangé dans sa propre table (`GabaritsCv`), jamais chargé avec le profil. La mise en page par défaut reste disponible (« Word (mise en page par défaut) ») ; le PDF garde la mise en page par défaut : pour un PDF à votre style, ouvrir le Word et l'enregistrer en PDF.

### Migration de l'étape 10

Versionnée sous le nom `Etape10VeillesEtCv`. Nouvelles tables `Veilles` et `EntreprisesSuivies` ; nouvelles colonnes `Pays`, `NomVeille` et `ModeTravail` dans `OffresSuggerees`, et `CvAdapte` dans `Candidatures`.

## Radar d'embauche

Page **Radar d'embauche** : les entreprises qui recrutent dans une région, par métier et par secteur, puis le suivi de chaque démarche.

- **Recherche** : région (ville, ou vide pour tout le pays), métier par **code CNP** (référentiel des métiers des TI : 21232 développeurs de logiciels, 21234 développeurs Web, 21231 ingénieurs logiciel, 21211 scientifiques des données, 21220 cybersécurité, etc.), secteur ou mots-clés, et pays. Chaque code CNP se traduit en trois intitulés de poste (« développeur logiciel », « programmeur », « software developer »), complétés par le secteur. Les offres des 30 derniers jours (Adzuna, Jooble, ou offres d'exemple sans clé) sont regroupées par employeur et classées par nombre d'offres actives ; les employeurs anonymes (« Confidentiel »…) sont écartés.
- **Fiche-carte** : initiales, nom, offres actives et tendance, postes ouverts, lieux, statut, puis « Garder sous le radar » ou « Ouvrir la fiche », la recherche du **recruteur sur LinkedIn**, la **page carrières** et la dernière offre. Aucun service payant : les liens LinkedIn ouvrent une recherche de personnes dans votre propre session LinkedIn.
- **Mes entreprises** : les favoris, filtrés par **statut** (À contacter, Contactée, Candidature envoyée, En discussion, Pas pour moi). La fiche garde la page carrières, le **contact noté à la main** (nom, poste, courriel, profil LinkedIn) et des notes.
- **Tendance** : chaque recherche enregistre le nombre d'offres des favoris retrouvés (un favori comme « Desjardins » regroupe aussi « Mouvement Desjardins », sans écraser « Desjardins Assurances » s'il est suivi à part) ; la carte affiche l'écart avec l'observation précédente (« ↑ +2 »), seulement entre recherches aux mêmes critères (pays, ville, métier, secteur).
- **Sources** : une source en panne (quota atteint, clé refusée) n'est interrogée qu'une fois par recherche et son erreur s'affiche une seule fois ; une même annonce publiée sur deux sources n'est comptée qu'une fois.

| Méthode | Route | Rôle | Réponse |
|---|---|---|---|
| `POST` | `/api/radar/recherche` | Chercher `{ lieu, pays, secteur, codeCnp }` (tous facultatifs) | 200 + `{ entreprises, motsCles, nombreOffres, erreurs }` |
| `GET` | `/api/radar/cnp` | Codes CNP proposés | 200 |
| `GET` | `/api/radar/favoris` | Entreprises sous le radar | 200 |
| `POST` | `/api/radar/favoris` | Garder une entreprise `{ nom, ville, secteur, offresActives }` (sans doublon) | 200 + `{ id }` |
| `PUT` | `/api/radar/favoris/{id}` | Fiche : statut, page carrières, contact, notes | 204 |
| `DELETE` | `/api/radar/favoris/{id}` | Retirer du radar | 204 |

### Suivi des démarches (phase 2)

- **Parcours (timeline)** : chaque fiche montre la démarche jour par jour. Une étape se note en un geste, à sa vraie date (lettre, CV, courriel, appel, relance, réponse, entretien, offre, refus ou note) ; le statut suit (un CV envoyé passe à « Candidature envoyée ») sans jamais reculer. La prochaine étape prévue s'affiche en tête du fil et sur la carte, en orange si elle est en retard ; après un envoi, une relance est proposée une semaine plus tard.
- **Relations LinkedIn** : onglet « Mes entreprises », importer le fichier `Connections.csv` de l'export de données LinkedIn (Préférences → Confidentialité des données → Télécharger vos données). Les cartes indiquent alors « Vous connaissez Julie Roy ». L'import remplace le précédent (un fichier sans relation valide est refusé) ; « Supprimer » efface toutes les relations. LinkedIn annonce que ses exports ne contiendront bientôt plus l'entreprise des relations : chaque carte a donc aussi un lien « Mes relations », qui cherche directement sur LinkedIn vos relations directes liées à l'entreprise.
- **Contrats publics** : les données ouvertes du **SEAO** (Données Québec, licence CC BY 4.0) signalent les contrats publics récemment obtenus par une entreprise (« Contrat public de 450 000 $ avec Hydro-Québec, le 20 nov. ») : souvent le signe d'embauches à venir. Le fichier JSON le plus récent est lu au besoin et gardé en mémoire 12 heures (`Radar:Seao:Active`, `Radar:Seao:DureeCacheHeures`) ; une source injoignable affiche un message discret sans gêner le radar.
- **Candidature spontanée** : dans la fiche, « Rédiger un courriel » produit avec l'IA un courriel court adressé au contact noté, à copier ou à ouvrir dans la messagerie ; une fois envoyé, l'étape « Courriel » l'ajoute au parcours.
- **Villes par pays** : le champ Région suggère les villes du pays choisi (Casablanca et Rabat pour le Maroc, Dubaï pour les Émirats…).

| Méthode | Route | Rôle |
|---|---|---|
| `POST` | `/api/radar/favoris/{id}/demarches` | Noter une étape `{ etape, description, survenuLeUtc }` ; retourne la fiche à jour |
| `DELETE` | `/api/radar/favoris/{id}/demarches/{evenementId}` | Retirer une étape notée par erreur |
| `GET` / `PUT` / `DELETE` | `/api/radar/contacts` | Résumé, import (multipart, champ `fichier`) ou suppression des relations LinkedIn |
| `POST` | `/api/radar/contacts/correspondances` | Relations par entreprise `{ noms }` |
| `PUT` | `/api/radar/favoris/{id}/prochaine-etape` | Prochaine étape `{ action, le }` (action vide : effacée) |
| `POST` | `/api/radar/favoris/{id}/courriel` | Rédiger le courriel de candidature spontanée (IA) |
| `POST` | `/api/radar/contrats` | Contrats publics récents par entreprise `{ noms }` |

Migrations `AjoutRadar` (table `EntreprisesRadar`), `AjoutRadarSuivi` (tables `EvenementsRadar` et `ContactsLinkedIn`, prochaine étape). Source écartée : le Registre des entreprises du Québec (licence CC BY-NC-SA, incompatible avec une version commerciale), et l'endpoint `top_companies` d'Adzuna (cinq employeurs seulement par requête).

## Entrevue, relance et salaire (étape 12)

Trois outils sur le détail d'une candidature, calculés dans le navigateur à partir de l'offre, du profil et du score : ils fonctionnent sans IA et sans appel supplémentaire à l'API.

- **Entrevue** (onglet) : l'entreprise et le poste en bref, ce qu'il faut vérifier avant l'entrevue, une dizaine de questions probables (présentation, une question technique par compétence exigée, situations difficiles, la compétence qui vous manque, motivation, attentes salariales) avec une réponse suggérée. Les questions d'expérience suivent la méthode **STAR** (Situation, Tâche, Action, Résultat) et reprennent les phrases du CV qui citent la compétence ; ce que le CV ne dit pas reste entre crochets, à compléter avec un exemple réel. Le **mode entraînement** ferme les réponses : on répond à voix haute, puis on compare. « Tout copier » donne la préparation en texte.
- **Courriel de relance** (Aperçu) : dès que la candidature est envoyée (Postulée, Entrevue ou Offre reçue), un brouillon adapté à l'étape, prêt à copier ou à ouvrir dans Outlook (`mailto:`).
- **Salaire** (panneau de droite) : le salaire annoncé ; le repère du marché (25e, 50e et 75e centiles des offres enregistrées ou suggérées qui partagent un mot du titre, au moins 3 offres) ; le montant à demander, au haut de la fourchette quand le score atteint 70, au milieu sinon, arrondi au millier. Ce montant alimente la réponse « attentes salariales » de la préparation d'entrevue.

- **Meilleures sources** (tableau de bord) : taux de réponse par origine de l'offre (Adzuna, Jooble ou ajout manuel), brouillons exclus.

Logique pure et testée : `preparation-entrevue.ts`, `courriel-relance.ts`, `salaires.ts` (dans `features/candidatures/detail/`).

## Alertes des offres à 80 % ou plus (étape 11)

À la fin de chaque collecte (quotidienne ou « Actualiser maintenant »), les **nouvelles** offres dont le score atteint `Alertes:SeuilScore` (80 par défaut) sont regroupées en **une seule alerte**, meilleur score en premier (au plus `Alertes:MaxOffresParAlerte`). Deux canaux, chacun actif seulement s'il est configuré :

- **Notification sur le téléphone (ntfy, gratuit)** : installer l'application ntfy (iPhone ou Android), s'abonner à un sujet long et imprévisible (ex. `jobtracker-rabi-7f3k9q2x` : sur ntfy.sh, qui connaît le sujet peut le lire). La notification s'ouvre sur la meilleure offre et propose un bouton par offre.
- **Courriel (SMTP)** : texte et HTML. Outlook.com n'accepte plus l'envoi SMTP par mot de passe ; utiliser un service SMTP comme Brevo (gratuit, `smtp-relay.brevo.com`) ou Gmail avec un mot de passe d'application. Le destinataire peut être une adresse Outlook.

Un canal en panne est signalé dans les `erreurs` du bilan de collecte, sans annuler la collecte.

```bash
# ntfy
dotnet user-secrets set "Alertes:Ntfy:Active" "true" --project src/JobTracker.Api
dotnet user-secrets set "Alertes:Ntfy:Sujet" "jobtracker-rabi-7f3k9q2x" --project src/JobTracker.Api

# Courriel (exemple Brevo)
dotnet user-secrets set "Alertes:Courriel:Active" "true" --project src/JobTracker.Api
dotnet user-secrets set "Alertes:Courriel:Hote" "smtp-relay.brevo.com" --project src/JobTracker.Api
dotnet user-secrets set "Alertes:Courriel:Utilisateur" "<identifiant SMTP>" --project src/JobTracker.Api
dotnet user-secrets set "Alertes:Courriel:MotDePasse" "<clé SMTP>" --project src/JobTracker.Api
dotnet user-secrets set "Alertes:Courriel:De" "<expéditeur validé>" --project src/JobTracker.Api
dotnet user-secrets set "Alertes:Courriel:A" "rabi.marhoum@outlook.com" --project src/JobTracker.Api
```

Les canaux sont lus au démarrage : relancer l'API après un changement. Pour vérifier sans attendre une collecte : `POST /api/alertes/essai` (dans Scalar) envoie une offre fictive sur chaque canal et retourne les canaux utilisés et les échecs. Aucune migration n'est nécessaire.

## Docker

L'image Docker (`Dockerfile` à la racine, en trois étapes) contient **un seul déployable** : l'API ASP.NET Core sert aussi l'application Angular compilée depuis `wwwroot`, sur la même origine.

1. `node:22-alpine` : `npm ci` puis `ng build --configuration production` ;
2. `mcr.microsoft.com/dotnet/sdk:10.0` : restauration (fichiers de projet copiés d'abord, pour le cache des couches) puis `dotnet publish -c Release` ;
3. `mcr.microsoft.com/dotnet/aspnet:10.0` : le runtime seul, `frontend/dist/frontend/browser` copié dans `wwwroot`, utilisateur non root (`$APP_UID`), HTTP sur le port 8080.

Les tests ne sont pas exécutés dans l'image : la CI s'en charge. Quand `wwwroot/index.html` existe, l'API sert les fichiers statiques et renvoie `index.html` pour les routes du client (`/candidatures/…`) ; les routes `/api/*` inconnues répondent toujours 404 (jamais la page HTML) et `/health` reste un point de santé JSON. Sans `wwwroot` (développement avec `ng serve`), rien ne change.

### Lancer l'application avec docker compose

`docker-compose.yml` démarre SQL Server 2022 (volume nommé, sonde de santé `sqlcmd`) puis l'application, une fois la base prête ; les migrations sont appliquées au démarrage.

```bash
cp .env.example .env     # puis remplacer chaque valeur (commentaires en français dans le fichier)
docker compose up --build
```

Ouvrir ensuite <http://localhost:8080> et se connecter avec le compte défini dans `.env`. Le fichier `.env` est ignoré par Git. Le hachage du mot de passe (`COMPTE_MOT_DE_PASSE_HACHE`) est au format ASP.NET Core Identity v3, en base64 (`AQAAAAIAAYagAAAAE…`) : il ne contient jamais de `$` et n'a pas besoin d'être échappé. Une valeur qui contient `$` (un mot de passe SQL, par exemple) s'écrit entre guillemets simples dans `.env`.

L'application n'est publiée que sur `127.0.0.1:8080`, et SQL Server n'est pas exposé hors du réseau de compose. `docker compose down` arrête tout ; `docker compose down -v` supprime aussi la base.

### HTTPS et proxy

Dans le conteneur, l'application écoute en HTTP seulement : TLS est terminé en amont (Azure App Service, proxy inverse). La redirection HTTPS de l'API est donc désactivée par défaut (`Https:Rediriger=false`) et l'API lit `X-Forwarded-Proto` et `X-Forwarded-For` (`UseForwardedHeaders`) pour connaître le schéma et l'adresse d'origine.

## Intégration continue

Le workflow `.github/workflows/ci.yml` s'exécute à chaque `push` (toutes les branches) et à chaque pull request vers `master`, sans secret :

| Tâche | Étapes |
|---|---|
| `backend` | SDK .NET de `global.json`, cache NuGet, `dotnet restore`, `dotnet build -c Release`, `dotnet test` (résultats TRX et couverture publiés en artefact), liste des paquets vulnérables (informative) |
| `frontend` | Node.js 22 (cache npm), `npm ci`, `npm run test:ci` (contrastes et Vitest), `ng build --configuration production` (build publié en artefact) |
| `docker` | Après les deux autres : build de l'image avec Buildx (cache GitHub Actions), puis test de fumée du conteneur (`/health`, `index.html`, 404 sur une route d'API inconnue, 401 sans jeton, utilisateur non root). Aucune image n'est publiée. |

Les actions sont épinglées par version majeure ; pour un durcissement complet, les épingler par SHA de commit et activer Dependabot.

## Déploiement Azure

Tout est prêt pour Azure App Service (plan F1 gratuit) et Azure SQL (offre gratuite) : `infra/main.bicep`, `infra/main.bicepparam` et le workflow manuel `.github/workflows/deploy-azure.yml` (connexion par OIDC, sans secret Azure). **Rien n'est déployé automatiquement.** Voir le guide pas à pas : [docs/deploiement-azure.md](docs/deploiement-azure.md).

## Feuille de route

- [x] 1. Squelette de la solution
- [x] 2. Domain (entités et règles métier)
- [x] 3. Application (MediatR / CQRS)
- [x] 4. Infrastructure (EF Core + Claude)
- [x] 5. API (JWT, Scalar)
- [x] 6. Score de correspondance
- [x] 7. Frontend Angular
- [ ] 8. Tests / Docker / CI-CD / Azure
  - [x] Tests (xUnit, Vitest)
  - [x] Docker (image unique, docker compose)
  - [x] Intégration continue (GitHub Actions)
  - [ ] Déploiement Azure (prêt, à lancer)
- [x] 9. Offres suggérées (Adzuna, collecte quotidienne, IA factice par sections)
- [x] 10. Veilles personnalisées, pays, Jooble, entreprises suivies, filtres, CV adapté (Word/PDF) dans votre propre gabarit Word
- [x] Étape 11 : alertes des offres à 80 % ou plus (courriel et ntfy)
- [x] Étape 12 : préparation d'entrevue (STAR, entraînement), courriel de relance, salaire à demander
- [x] Refonte du design dans l'esprit d'Apple
- [x] Radar d'embauche, phase 1 (recherche par région, CNP et secteur, favoris, statuts, contact, tendance)
- [x] Radar d'embauche, phase 2 (SEAO, contacts LinkedIn, candidature spontanée, chronologie)
- [ ] 11. Portfolio

## Auteur

**Rabi Marhoum** — GitHub : [ForceTranquille](https://github.com/ForceTranquille)
