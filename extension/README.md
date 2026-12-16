# Extension JobTracker pour Chrome et Edge

Un clic sur l'icône, et l'offre ouverte dans l'onglet part dans JobTracker : elle est analysée, notée par rapport à votre profil, puis rangée dans **Offres suggérées** (source « Extension »). Depuis le popup, on peut aussi l'ajouter directement à ses candidatures.

## Installation (mode développeur)

1. Lancer l'API JobTracker (`dotnet run --project src/JobTracker.Api`, adresse par défaut `http://localhost:5080`).
2. Ouvrir `chrome://extensions` (ou `edge://extensions`).
3. Activer le **mode développeur**.
4. Cliquer sur **Charger l'extension non empaquetée** et choisir le dossier `extension` du dépôt.
5. Épingler l'icône JobTracker dans la barre d'outils.

Au premier clic, le popup demande le nom d'utilisateur et le mot de passe de JobTracker. Seul le jeton de session est gardé, pas le mot de passe. Le jeton dure `Jwt:DureeMinutes` (60 minutes par défaut) ; ensuite, le popup redemande le mot de passe.

### Avec JobTracker sur Azure

Dans **Adresses de JobTracker**, mettre l'adresse du site (ex. `https://jobtracker.azurewebsites.net`) dans les deux champs. Chrome demande alors une seule fois l'autorisation de joindre ce site. Une adresse en ligne doit être en https.

## Ce que l'extension lit sur la page

Dans cet ordre :

1. Les données structurées `JobPosting` (schema.org) que publient Guichet-Emplois, Jobboom, Jooble, Greenhouse, Lever, Workday et la plupart des sites carrière : titre, employeur, lieu, date, salaire annuel et texte complet.
2. Les blocs propres à **LinkedIn** et **Indeed** (titre, entreprise, lieu, description), y compris l'offre affichée à droite d'une page de résultats.
3. À défaut, le titre principal et le contenu de la page.

Si vous sélectionnez un passage avant de cliquer (au moins quelques lignes), ce texte sert d'annonce. Tous les champs restent modifiables avant l'envoi.

L'extension ne lit l'onglet qu'au moment du clic (permission `activeTab`) et n'envoie rien ailleurs qu'à votre propre JobTracker.

## Doublons

Le serveur ramène l'adresse de l'offre à une forme canonique (identifiant LinkedIn ou Indeed, paramètres de suivi `utm_*`, `trk`… retirés). Capturer deux fois la même annonce, même depuis deux liens différents, renvoie l'offre déjà enregistrée au lieu d'en créer une deuxième.

## API utilisée

| Appel | Rôle |
| --- | --- |
| `POST /api/auth/connexion` | Ouvre la session (jeton JWT). |
| `POST /api/offres-suggerees/capturer` | Enregistre l'offre : 201 si elle est nouvelle, 200 avec `dejaCapturee = true` sinon. |
| `POST /api/offres-suggerees/{id}/ajouter` | Crée la candidature (statut Brouillon). |

## Fichiers

- `manifest.json` : Manifest V3 (Chrome 116+ et Edge).
- `extraction.js` : lecture de la page, injectée à la demande.
- `popup.html`, `popup.css`, `popup.js` : interface (clair et sombre).
- `api.js` : appels à l'API et réglages enregistrés dans le navigateur.
