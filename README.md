<div align="center">

# JobTracker-AI

**Le tableau de bord de ma recherche d'emploi : offres, candidatures, relances et radar d'embauche.**

Les offres arrivent chaque matin, déjà classées selon le profil. Chaque candidature a son score, sa lettre, son CV adapté et sa relance. Le radar montre quelles entreprises embauchent dans une région, et qui on y connaît.

[![CI](https://github.com/ForceTranquille/JobTracker-AI/actions/workflows/ci.yml/badge.svg)](https://github.com/ForceTranquille/JobTracker-AI/actions/workflows/ci.yml)
[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com)
[![Angular 21](https://img.shields.io/badge/Angular-21-DD0031?logo=angular&logoColor=white)](https://angular.dev)
[![IA générative](https://img.shields.io/badge/IA-g%C3%A9n%C3%A9rative-D4A27F)](#architecture)
[![SQL Server](https://img.shields.io/badge/SQL_Server-EF_Core_10-CC2927?logo=microsoftsqlserver&logoColor=white)](https://learn.microsoft.com/ef/core/)
[![Docker](https://img.shields.io/badge/Docker-image_unique-2496ED?logo=docker&logoColor=white)](#démarrage-rapide)
[![Tests](https://img.shields.io/badge/tests-560%2B-2EA44F)](#qualité)
[![WCAG 2.2 AA](https://img.shields.io/badge/accessibilit%C3%A9-WCAG_2.2_AA-0071E3)](#qualité)

![Radar d'embauche : entreprises qui recrutent à Montréal, avec offres actives, tendance, relations LinkedIn et contrats publics](docs/captures/radar-recherche.jpg)

<sub>Captures faites avec des données de démonstration.</sub>

</div>

---

## Sommaire

- [Pourquoi ce projet](#pourquoi-ce-projet)
- [Fonctionnalités](#fonctionnalités)
- [Aperçu](#aperçu)
- [Architecture](#architecture)
- [Le cœur : un score explicable](#le-cœur--un-score-explicable)
- [Décisions techniques](#décisions-techniques)
- [Sécurité](#sécurité)
- [Qualité](#qualité)
- [Démarrage rapide](#démarrage-rapide)
- [Documentation détaillée](#documentation-détaillée)
- [Feuille de route](#feuille-de-route)

## Pourquoi ce projet

Chercher un emploi de développeur, c'est vite trois onglets de sites d'offres, un tableur de suivi, des lettres réécrites à la main et des relances oubliées. JobTracker-AI regroupe tout au même endroit. Chaque matin, l'application dit quelles offres valent la peine (collectées pendant la nuit et triées selon le profil), ce qu'il reste à faire (relances dues, étapes prévues, meilleures offres sans candidature) et où frapper ensuite : le radar d'embauche montre les entreprises qui recrutent dans une région, leur tendance, les contrats publics qu'elles viennent d'obtenir et les personnes qu'on y connaît.

J'ai conçu l'application pour ma propre recherche, au Québec et à l'étranger (Europe, Maroc, pays du Golfe). Je m'en sers tous les jours.

## Fonctionnalités

| Module | Ce qu'il fait |
|---|---|
| **Offres suggérées** | Collecte quotidienne (Adzuna, Jooble, Guichet-Emplois du Canada) selon des veilles par mots-clés, pays et villes. Une même offre publiée sur plusieurs sources n'apparaît qu'une fois, extraction des compétences, score, filtres par compétence et mode de travail. Ajout aux candidatures en un clic. |
| **Candidatures** | Tableau façon Azure Boards (glisser-déposer, couloirs, limites par colonne) ou vue liste. Statuts contrôlés par le domaine, historique, relances, notes. |
| **Score de correspondance** | Score de 0 à 100 calculé sans IA, avec les points forts et les manques. Agrégation des compétences les plus demandées qui manquent au profil. |
| **Rédaction assistée par l'IA** | Lettre de motivation selon le ton choisi, CV réécrit pour l'offre (rien d'inventé), exporté en Word dans **votre propre gabarit** ou en PDF, courriel de candidature spontanée. |
| **Radar d'embauche** | Entreprises qui recrutent par région, métier (codes CNP) et secteur, dans 18 pays. Tendance des offres, page carrières, recruteur sur LinkedIn, relations importées, contrats publics du SEAO. |
| **Parcours d'une démarche** | Chaque étape (CV, appel, entretien…) notée à sa vraie date. Le statut avance tout seul, et la prochaine action s'affiche en orange si elle est en retard. |
| **Entrevue et salaire** | Une dizaine de questions probables avec réponses au format STAR tirées du CV, un mode entraînement, et le salaire à demander d'après les centiles du marché. |
| **Extension Chrome et Edge** | Un clic sur une offre LinkedIn, Indeed, Jobboom ou d'un site carrière l'envoie dans JobTracker, avec son score. Les doublons sont reconnus même par des liens différents ([guide](extension/README.md)). |
| **Alertes** | Les nouvelles offres à 80 % ou plus arrivent en notification sur le téléphone (ntfy) et par courriel, avec le récapitulatif du jour. |
| **Diplômes** | On dépose un diplôme, une équivalence du MIFI ou un relevé de notes (PDF ou photo) : l'IA prépare la fiche, on vérifie. Chaque diplôme affiche son niveau reconnu au Québec et ce qui manque à son dossier. |
| **Fonction publique** | Les offres du gouvernement du Québec, saisies ou importées d'une alerte courriel d'Emplois en ligne. Badge d'admissibilité calculé d'après les diplômes (sans IA), raison en une ligne, compte à rebours et ordre de priorité. Une offre expirée passe seule dans l'archive. |
| **Rapports** | Activité par semaine, de l'envoi à l'offre, taux de réponse par source et historique daté de toutes les démarches : candidatures, fonction publique et radar. |

## Aperçu

**À faire aujourd'hui** : relances dues, étapes du radar, candidatures préparées et meilleures offres sans candidature.

![Récapitulatif du jour sur le tableau de bord](docs/captures/recapitulatif.jpg)

**Offres suggérées** : collectées chaque matin et classées par score, avec les points forts et les compétences à travailler.

![Offres suggérées classées par score de correspondance](docs/captures/offres-suggerees.jpg)

**Parcours d'une démarche** : la fiche d'une entreprise retrace chaque étape et affiche la prochaine action.

![Fiche entreprise avec la timeline de la démarche](docs/captures/radar-timeline.jpg)

## Architecture

Clean Architecture côté serveur : les dépendances pointent vers l'intérieur, et le domaine ne dépend de rien. En production, l'API sert aussi l'application Angular compilée, sur la même origine.

```mermaid
flowchart TB
    UI["Angular 21<br/>composants autonomes, signaux"]
    subgraph Serveur[".NET 10"]
        direction TB
        Api["Api<br/>contrôleurs, JWT, ProblemDetails"]
        App["Application<br/>CQRS MediatR, FluentValidation"]
        Dom["Domain<br/>entités, score, règles métier"]
        Infra["Infrastructure<br/>EF Core, clients HTTP, collecte quotidienne"]
        Api --> App --> Dom
        Infra --> App
        Api -. "injection des dépendances" .-> Infra
    end
    subgraph Externes["Services externes"]
        direction LR
        Db[(SQL Server)]
        Ia[Service d'IA]
        Sources[Adzuna, Jooble, Guichet-Emplois, SEAO]
        Alertes[ntfy, SMTP]
    end
    UI -- "/api, JSON" --> Api
    Infra --> Db & Ia & Sources & Alertes
```

| Projet | Rôle |
|---|---|
| `src/JobTracker.Domain` | Entités et objets valeur qui protègent leurs invariants, calcul du score, transitions de statut. Aucune dépendance externe. |
| `src/JobTracker.Application` | Un dossier par cas d'utilisation : commande ou requête, gestionnaire, validateur. Ports vers la persistance, l'IA et les sources d'offres. |
| `src/JobTracker.Infrastructure` | EF Core et migrations, client du service d'IA, fournisseurs d'offres, SEAO, alertes, collecte quotidienne (`BackgroundService`). |
| `src/JobTracker.Api` | Contrôleurs sans logique, authentification JWT, en-têtes de sécurité, documentation Scalar. |
| `frontend/` | Angular 21, composants autonomes, système de conception maison, tests Vitest et axe-core. |

## Le cœur : un score explicable

Le score n'est **pas** demandé à l'IA. Il est calculé dans le domaine : même résultat à chaque fois, couvert par des tests, sans coût d'API. Surtout, chaque point perdu correspond à un manque affiché à l'écran. L'IA sert seulement à lire l'offre et à rédiger.

| Part | Poids | Calcul |
|---|---|---|
| Compétences obligatoires | 0,60 | compétences trouvées / compétences demandées |
| Compétences souhaitées | 0,25 | même calcul |
| Expérience | 0,15 | années du profil / années exigées, plafonné à 1 |

Une compétence trouvée vaut un demi-crédit si le profil a moins d'années que l'offre n'en demande pour elle. Si l'offre n'a aucune compétence souhaitée, son poids est redistribué sur les autres parts :

```csharp
// src/JobTracker.Domain/Services/CalculateurCorrespondance.cs
var sommePonderee = PoidsExperience * partExperience;
var sommePoids = PoidsExperience;

if (partObligatoires is { } obligatoires)
{
    sommePonderee += PoidsObligatoires * obligatoires;
    sommePoids += PoidsObligatoires;
}

if (partSouhaitees is { } souhaitees)
{
    sommePonderee += PoidsSouhaitees * souhaitees;
    sommePoids += PoidsSouhaitees;
}

var valeur = (int)Math.Round(100 * sommePonderee / sommePoids, MidpointRounding.AwayFromZero);
```

Pour reconnaître une même compétence écrite de deux façons, les noms sont d'abord normalisés (accents, synonymes comme « C Sharp » → `c#` ou « k8s » → `kubernetes`, numéro de version retiré). Ils sont ensuite comparés par **similarité cosinus de trigrammes**, avec un seuil de 0,8 : « microservice » correspond à « microservices » (0,88), mais « Java » ne correspond pas à « JavaScript » (0,47). Le détail et les exemples sont dans le [guide technique](docs/guide-technique.md#score-de-correspondance).

## Décisions techniques

| Choix | Pourquoi |
|---|---|
| Score calculé dans le domaine, sans IA | Le score doit pouvoir se justifier point par point, ce qu'un modèle ne garantit pas. |
| Service d'IA factice par défaut | L'application et tous les tests tournent hors ligne et sans clé. Le fournisseur d'IA réel s'active par configuration. |
| MediatR figé en 12.5.0 | C'est la dernière version sous licence Apache-2.0 : les suivantes sont commerciales. |
| Un seul déployable | L'API sert l'application Angular : même origine, pas de CORS en production, une seule image Docker. |
| `TimeProvider` et date passée en paramètre | Les règles qui dépendent du jour (relances, retards, collecte) se testent sans horloge réelle. |
| SQLite en mémoire pour les tests d'intégration | Les vraies requêtes EF Core s'exécutent, en quelques secondes et sans serveur. |
| Système de conception maison plutôt que les composants Angular Material (seules les notifications l'utilisent encore) | Une interface sobre dans l'esprit d'Apple, et un bundle initial ramené de 564 à 489 kB. |
| Gabarit Word rempli dans le navigateur (docxtemplater) | Le CV garde exactement la mise en page de l'utilisateur : coordonnées, photo, couleurs et polices. La bibliothèque n'est chargée qu'au moment de l'export. |
| Uniquement des sources ouvertes ou officielles | Adzuna, Jooble, le flux officiel du Guichet-Emplois et le SEAO (CC BY 4.0). Le Registre des entreprises du Québec a été écarté, car sa licence interdit l'usage commercial. |

## Sécurité

- **Fermé par défaut** : tous les contrôleurs exigent un jeton JWT, même si un `[Authorize]` est oublié ; seules la connexion et la route `/health` sont anonymes, et un test le vérifie route par route.
- **Connexion protégée** : mot de passe haché (PBKDF2 d'ASP.NET Core Identity), essais limités à 10 par minute et par adresse, et à 60 par minute toutes adresses confondues, avec `Retry-After`.
- **Aucun secret versionné** : clés JWT, IA, Adzuna, Jooble et SMTP dans les secrets utilisateur ou les variables d'environnement. Les URL qui contiennent une clé ne sont jamais journalisées ni reprises dans un message d'erreur.
- **En-têtes stricts** sur toutes les réponses, erreurs comprises : Content-Security-Policy, `nosniff`, `X-Frame-Options`, `Referrer-Policy`, HSTS hors développement.
- **Injection de consignes** : le texte d'une offre est transmis au modèle comme une donnée non fiable, entre balises, et ces balises sont retirées du texte pour qu'il ne puisse pas en sortir.
- **Fichiers téléversés vérifiés** : le gabarit Word doit être un vrai `.docx`, sans macro, de 5 Mo au plus et sans bombe ZIP. Les pièces des diplômes sont reconnues par leur signature (PDF, JPEG, PNG ou WebP), jamais par leur nom, et servies avec leur type réel.
- **Erreurs propres** : réponses `application/problem+json` (RFC 9457) avec le bon code (400, 404, 422, 429, 503), et aucun détail technique hors développement.

## Qualité

| | |
|---|---|
| **Tests backend** | 336 méthodes de test xUnit (bien plus de cas avec les `[Theory]`) : domaine, cas d'utilisation, persistance (SQLite), API de bout en bout (`WebApplicationFactory`). |
| **Tests frontend** | 229 tests Vitest : services, orchestration, filtres, gabarit Word, palette de commandes. |
| **Accessibilité** | WCAG 2.2 AA : pages vérifiées par axe-core dans les tests, contrastes de 138 paires de couleurs vérifiés par script, alternative clavier au glisser-déposer. |
| **Intégration continue** | À chaque push : build et tests .NET, contrôle des migrations en attente, tests et build Angular, puis image Docker testée (santé, 401 sans jeton, utilisateur non root). |

## Démarrage rapide

**Avec Docker** (aucun SDK requis) :

```bash
cp .env.example .env        # remplir les valeurs, commentées en français
docker compose up --build   # SQL Server 2022 + l'application
```

Ouvrir <http://localhost:8080>.

**En développement** (SDK .NET 10, Node.js 22, SQL Server LocalDB) :

```bash
# 1. Secrets : clé JWT, compte et hachage du mot de passe (détail dans le guide technique)
dotnet user-secrets set "Jwt:Cle" "<64 caractères aléatoires>" --project src/JobTracker.Api
dotnet user-secrets set "Compte:NomUtilisateur" "<nom>" --project src/JobTracker.Api
dotnet run --project src/JobTracker.Api -- hacher-mot-de-passe "<motdepasse>"
dotnet user-secrets set "Compte:MotDePasseHache" "<hachage affiché>" --project src/JobTracker.Api

# 2. API (HTTPS sur le port 7080, migrations appliquées au démarrage)
dotnet dev-certs https --trust
dotnet run --project src/JobTracker.Api

# 3. Frontend, dans un autre terminal
cd frontend && npm install && npm start
```

Ouvrir <http://localhost:4200>. Sans clé, l'application fonctionne avec des offres d'exemple, le Guichet-Emplois (flux public) et une IA factice. Pour activer l'IA réelle, Adzuna, Jooble ou les alertes, voir le [guide technique](docs/guide-technique.md).

## Documentation détaillée

- [Site de documentation](https://forcetranquille.github.io/JobTracker-AI/) : généré à partir des commentaires du code à chaque fusion, avec la référence de l'API .NET (DocFX) et celle du frontend Angular (Compodoc).
- [Guide technique](docs/guide-technique.md) : modèle du domaine, routes de l'API et codes d'erreur, score, frontend et accessibilité, sources d'offres, radar, alertes, Docker, CI.
- [Système de conception](frontend/docs/design-system.md) : jetons, thèmes, composants.
- [Déploiement Azure](docs/deploiement-azure.md) : App Service et Azure SQL gratuits, Bicep, déploiement par OIDC.

## Feuille de route

- [x] Domaine, CQRS, EF Core, API JWT et score de correspondance
- [x] Frontend Angular, design dans l'esprit d'Apple, accessibilité WCAG 2.2 AA
- [x] Offres suggérées, veilles par pays, Jooble, entreprises suivies
- [x] CV adapté dans son propre gabarit Word, lettre, préparation d'entrevue, salaire
- [x] Alertes (ntfy et courriel) et récapitulatif du jour
- [x] Radar d'embauche : recherche CNP, parcours, relations LinkedIn, contrats publics
- [x] Docker et intégration continue
- [x] Extension Chrome et Edge pour capturer une offre en un clic
- [x] Détection des offres en double entre les sources
- [x] Diplômes, offres de la fonction publique avec admissibilité, alertes d'Emplois en ligne et rapports
- [ ] Lecture automatique des alertes dans Outlook (Microsoft Graph)
- [ ] Déploiement Azure (infrastructure prête, à lancer)
- [ ] Page de paramètres (clés, alertes) et interface en anglais

## Auteur

**Rabi Marhoum**, développeur Full Stack .NET / Angular, Sainte-Julienne (Québec)<br>
[GitHub](https://github.com/ForceTranquille) · [Portfolio](https://forcetranquille.github.io)
