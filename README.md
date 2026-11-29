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
| `tests/JobTracker.Application.Tests` | Tests unitaires xUnit des cas d'utilisation (dépôts factices en mémoire, sans Moq). |
| `tests/JobTracker.Infrastructure.Tests` | Tests d'intégration xUnit de la persistance (SQLite en mémoire) et du service d'IA factice. |
| `tests/JobTracker.Api.Tests` | Tests d'intégration de l'API (`WebApplicationFactory`, SQLite en mémoire) : authentification, parcours principal, score et lettre de motivation (IA factice), codes d'erreur. |

## Démarrage rapide

Prérequis : [SDK .NET 10](https://dotnet.microsoft.com/download).

```bash
dotnet restore
dotnet build
dotnet test
dotnet run --project src/JobTracker.Api
```

Avant le premier lancement, configurer la clé JWT et le compte (voir [API et authentification](#api-et-authentification)) : sans clé, l'API refuse de démarrer.

Ouvrir ensuite <http://localhost:5080/health> : la réponse attendue est `{"status":"ok"}`. La documentation interactive (Scalar) est sur <http://localhost:5080/scalar/v1>.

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

**Pipeline de validation.** `ValidationBehavior<TRequest, TResponse>` est un comportement de pipeline MediatR enregistré pour toutes les requêtes. Avant d'appeler le gestionnaire, il exécute tous les validateurs **FluentValidation** de la requête (messages en français, longueurs maximales reprises des constantes du domaine). S'il y a des erreurs, il lève une `ValidationApplicationException` contenant les messages regroupés par propriété, et le gestionnaire n'est jamais appelé. Trois types d'erreurs sont ainsi distingués, que l'API traduira en codes HTTP :

- `ValidationApplicationException` : données d'entrée invalides (400) ;
- `NotFoundException` : entité introuvable (404) ;
- `DomainException` : règle métier violée, par exemple une transition de statut interdite (422 ou 409) ;
- `ServiceIaIndisponibleException` : service d'IA injoignable, mal configuré ou réponse inexploitable (503).

**Pourquoi MediatR 12.5.0 ?** C'est la dernière version publiée sous licence Apache-2.0. Depuis la version 13, MediatR est distribué sous licence commerciale. La version est donc figée volontairement dans `JobTracker.Application.csproj`.

## Infrastructure et base de données

La couche Infrastructure implémente les ports de l'Application :

- **Persistance EF Core** : `JobTrackerDbContext` (tables `Entreprises`, `OffresEmploi`, `Profils`, `Candidatures`, `EvenementsCandidature`), une configuration `IEntityTypeConfiguration` par entité dans `Persistence/Configurations`, les dépôts dans `Persistence/Repositories` et `UnitOfWork` (`SauvegarderAsync` → `SaveChangesAsync`). Les objets valeur sont des types possédés : `Salaire` et `ScoreCorrespondance` dans les colonnes `Salaire_*` et `Score_*` de leur table (les listes du score en JSON), les compétences dans les tables `OffreEmploiCompetences` et `ProfilCompetences`. Les énumérations sont stockées en texte. La configuration reste indépendante du fournisseur : SQL Server pour l'application, SQLite en mémoire pour les tests.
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

En environnement `Development`, l'API applique aussi automatiquement les migrations en attente au démarrage (s'il en existe au moins une).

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
| `GET` | `/api/competences-a-apprendre` | Compétences manquantes les plus demandées (20 au plus) | 200 |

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
| 503 | Service d'IA indisponible (`ServiceIaIndisponibleException`), titre « Service d'IA indisponible » | Clé `Ia:CleApi` absente avec `Ia:Fournisseur=Claude` |
| 500 | Erreur inattendue ; aucun détail technique hors de l'environnement `Development` | Base de données indisponible |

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

Le dossier `frontend/` contient l'interface web : **Angular 21** (composants autonomes, signaux, zoneless), **Angular Material 21** (thème Material 3) et le **CDK** pour le glisser-déposer. Toute l'interface est en français (Québec) ; les dates sont affichées avec la locale `fr-CA`.

### Prérequis et lancement

Prérequis : [Node.js 22 LTS](https://nodejs.org/) (npm 10 ou plus).

```bash
# 1. Lancer l'API sur le profil https (port 7080), visé par le proxy de développement
dotnet run --project src/JobTracker.Api --launch-profile https

# 2. Dans un autre terminal
cd frontend
npm install
npm start
```

Ouvrir <http://localhost:4200> et se connecter avec le compte configuré (voir [Configuration du compte et de la clé JWT](#configuration-du-compte-et-de-la-clé-jwt)). En développement, `ng serve` relaie `/api/*` vers `https://localhost:7080` (`frontend/proxy.conf.json`, certificat de développement accepté) : les services appellent des URL relatives (`/api/...`), donc aucune configuration CORS n'est nécessaire et, en production, le frontend peut être servi depuis la même origine que l'API. Si le certificat HTTPS de développement n'est pas encore approuvé : `dotnet dev-certs https --trust`.

### Écrans

| Route | Écran |
|---|---|
| `/connexion` | Connexion (nom d'utilisateur et mot de passe) |
| `/tableau` | Kanban : une colonne par statut ; glisser une carte change le statut (`PUT …/statut`), avec retour en arrière si l'API refuse la transition (422). Cartes : titre de l'offre, entreprise, pastille de score, indicateur « Relance due ». Bouton « Nouvelle candidature ». |
| `/offres` | Liste des offres (tableau) et bouton « Nouvelle offre » |
| `/offres/nouvelle` | Formulaire d'offre, avec création rapide d'une entreprise sans quitter la page |
| `/offres/:id` | Détail de l'offre : compétences (obligatoires en plein, souhaitées en contour) et « Analyser avec l'IA » |
| `/candidatures/:id` | Détail : score (jauge, points forts en vert, manques en orange), « Calculer le score », lettre de motivation (ton facultatif, bouton « Copier »), changement de statut, relance (calendrier, annulation), notes et historique |
| `/profil` | Profil : nom, titre, années d'expérience, texte du CV et liste de compétences modifiable |
| `/competences` | Compétences à apprendre, classées, avec une barre proportionnelle au nombre d'offres |

### Architecture

```text
frontend/src/app/
├── core/
│   ├── auth/       ServiceAuthentification, intercepteurJeton, gardeAuthentification
│   ├── http/       intercepteurErreurs, jeton de contexte IGNORER_ERREUR_404, messageErreur
│   ├── layout/     Coquille (barre d'outils + navigation latérale adaptative)
│   ├── models/     Interfaces et énumérations TypeScript alignées sur les DTO de l'API
│   └── services/   Un service HTTP par ressource (candidatures, offres, entreprises, profil, compétences)
├── features/       connexion, tableau, offres, candidatures, profil, competences (routes chargées à la demande)
└── shared/         Libellés français des énumérations, pipe « libelle », pastille de score, dates
```

- **Authentification** : `ServiceAuthentification` garde la session dans un signal ; le jeton est stocké dans `sessionStorage` (accès protégé par `try/catch`) et `estConnecte` (signal calculé) tient compte de l'expiration — une minuterie ferme la session à l'échéance du jeton.
- **Intercepteurs fonctionnels** : `intercepteurJeton` ajoute `Authorization: Bearer <jeton>` aux appels `/api/*` (sauf la connexion) ; `intercepteurErreurs` affiche les `ProblemDetails` dans une `MatSnackBar` (pour 400, la liste des erreurs de validation ; pour 503, « Le service d'IA est indisponible : … ») et, sur 401, déconnecte puis renvoie vers `/connexion`. Une requête marquée par le jeton de contexte `IGNORER_ERREUR_404` (ex. `GET /api/profil` avant la création du profil) est laissée à l'appelant.
- **Garde** : `gardeAuthentification` (`CanActivateFn`) protège toutes les routes sauf `/connexion` et conserve l'URL demandée (`?retour=`).
- **Composants** : autonomes, `ChangeDetectionStrategy.OnPush`, `input()` / `output()`, `inject()`, nouveau flux de contrôle (`@if`, `@for`), formulaires réactifs typés ; les paramètres de route arrivent par `withComponentInputBinding`.
- **Contrat avec l'API** : énumérations échangées en texte (noms C# exacts : `Postulee`, `TempsPlein`, `Teletravail`…), `DateOnly` au format `AAAA-MM-JJ`, `DateTime` en ISO 8601 UTC.
- **Polices** : Roboto et Material Icons sont fournies par npm (`@fontsource/roboto`, `material-icons`) : aucune dépendance à un CDN.

### Tests et build

```bash
cd frontend
npm run test:ci     # tests unitaires Vitest, une seule exécution (npm test : mode surveillance)
npm run build       # build de production dans frontend/dist/frontend
```

Les tests couvrent le service d'authentification (stockage du jeton, expiration), les deux intercepteurs (en-tête `Authorization`, messages d'erreur, 401, 404 ignoré), la garde et le regroupement des candidatures par statut du Kanban (`grouperParStatut`).

## Feuille de route

- [x] 1. Squelette de la solution
- [x] 2. Domain (entités et règles métier)
- [x] 3. Application (MediatR / CQRS)
- [x] 4. Infrastructure (EF Core + Claude)
- [x] 5. API (JWT, Scalar)
- [x] 6. Score de correspondance
- [x] 7. Frontend Angular
- [ ] 8. Tests / Docker / CI-CD / Azure
- [ ] 9. Portfolio

## Auteur

**Rabi Marhoum** — GitHub : [ForceTranquille](https://github.com/ForceTranquille)
