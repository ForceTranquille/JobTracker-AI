# Déploiement sur Azure

Ce guide met JobTracker-AI en ligne sur **Azure App Service** (API .NET 10 qui sert aussi le frontend Angular) avec une base **Azure SQL**, en visant un coût de **0 $**.

> **Rien n'est déployé automatiquement.** Le workflow `.github/workflows/deploy-azure.yml` ne se lance qu'à la main (onglet *Actions* → *Déploiement Azure* → *Run workflow*) et s'arrête dès la première étape tant que les variables Azure du dépôt ne sont pas définies. Les fichiers `infra/main.bicep` et `infra/main.bicepparam` ne créent rien tant qu'on ne les déploie pas.

## Ce qui est créé

| Ressource | Nom | Détail |
|---|---|---|
| Plan App Service Linux | `plan-<nomWebApp>` | SKU `F1` (gratuit) par défaut |
| Application web | `<nomWebApp>` | Runtime `DOTNETCORE\|10.0`, HTTPS seulement, TLS 1.2 minimum, FTP désactivé, identité managée système |
| Serveur Azure SQL | `sql-jobtracker-<suffixe>` | Authentification SQL, TLS 1.2 minimum, règle de pare-feu « services Azure » (`0.0.0.0`) |
| Base Azure SQL | `jobtracker` | Serverless `GP_S_Gen5` avec l'offre gratuite (`useFreeLimit`), pause automatique quand le quota est épuisé |

L'application reçoit sa configuration par les paramètres d'application d'App Service : `ASPNETCORE_ENVIRONMENT=Production`, `Database__AppliquerMigrationsAuDemarrage=true` (les migrations EF Core sont appliquées au démarrage), `Ia__Fournisseur`, `Jwt__*`, `Compte__*`, et la chaîne de connexion `DefaultConnection` (type `SQLAzure`).

## Coûts : rester à 0 $

- **App Service F1** : gratuit. Limites : 60 minutes de CPU par jour, 1 Go de mémoire, 1 Go de stockage, pas d'*Always On* (l'application s'endort après une période d'inactivité ; le premier appel suivant prend quelques secondes de plus).
- **Azure SQL, offre gratuite** : chaque mois, 100 000 secondes de vCore, 32 Go de données et 32 Go de stockage de sauvegarde par base gratuite. Le nombre de bases gratuites par abonnement est limité (voir la [documentation de l'offre](https://learn.microsoft.com/azure/azure-sql/database/free-offer)). Avec `freeLimitExhaustionBehavior: 'AutoPause'`, la base se met en pause quand le quota est épuisé, jusqu'au mois suivant, **au lieu de facturer le dépassement**.
- **Collecte du matin sur F1** : sans *Always On*, l'application endormie ne lance pas la collecte de 7 h 30, ni les alertes et le récapitulatif. Le workflow [`reveil-azure.yml`](../.github/workflows/reveil-azure.yml) appelle `/health` toutes les dix minutes, de 6 h 05 à 9 h 05 l'été et de 5 h 05 à 8 h 05 l'hiver (heure de Montréal), pour la garder éveillée avant et pendant la collecte. Il ne fait rien tant que la variable `AZURE_WEBAPP_NAME` n'existe pas. GitHub désactive les workflows planifiés d'un dépôt public après 60 jours sans activité dans le dépôt (les exécutions du workflow ne comptent pas) : GitHub prévient par courriel, et le bouton *Enable workflow* de l'onglet *Actions* le réactive. Sur un plan B1 ou plus, activer plutôt *Always On* et supprimer ce workflow.
- La base serverless se met aussi en pause après 60 minutes sans activité ; le premier accès suivant la réveille (jusqu'à une minute). L'API réessaie automatiquement les erreurs transitoires (`EnableRetryOnFailure`).
- Pour rester à 0 $ : garder `skuPlan = 'F1'` et `utiliserOffreGratuiteSql = true`, ne pas changer le niveau de la base dans le portail, et créer une alerte de budget (portail Azure → *Cost Management* → *Budgets*, par exemple 1 $).
- `utiliserOffreGratuiteSql = false` crée une base **Basic** (environ 5 $ US par mois).

### Tout supprimer

```bash
az group delete --name rg-jobtracker --yes --no-wait
az ad app delete --id "$APP_ID"   # inscription d'application créée à l'étape 2
```

Supprimer le groupe de ressources supprime l'application, le plan, le serveur et la base.

## Prérequis

- Un abonnement Azure et les droits *Propriétaire* (ou *Administrateur de l'accès utilisateur*) sur le groupe de ressources, pour l'attribution de rôle de l'étape 2.
- [Azure CLI](https://learn.microsoft.com/cli/azure/install-azure-cli) (`az`), et [GitHub CLI](https://cli.github.com/) (`gh`) pour l'étape 3 (facultatif : tout se fait aussi dans l'interface web de GitHub).
- Le SDK .NET 10 pour générer le hachage du mot de passe (`dotnet run --project src/JobTracker.Api -- hacher-mot-de-passe "<motdepasse>"`).

## Étape 1 : groupe de ressources

```bash
az login
az account set --subscription "<id ou nom de l'abonnement>"

az group create --name rg-jobtracker --location canadacentral
```

## Étape 2 : identité de GitHub Actions (OIDC, sans secret Azure)

GitHub Actions se connecte à Azure par **fédération d'identité** (OpenID Connect) : aucun mot de passe ni secret client n'est stocké dans GitHub. L'identité n'a le rôle *Contributeur* que sur le groupe `rg-jobtracker`.

```bash
SUB_ID=$(az account show --query id --output tsv)
TENANT_ID=$(az account show --query tenantId --output tsv)

# Inscription d'application et principal de service
APP_ID=$(az ad app create --display-name github-jobtracker-ai --query appId --output tsv)
az ad sp create --id "$APP_ID"

# Rôle Contributeur limité au groupe de ressources
az role assignment create \
  --assignee "$APP_ID" \
  --role Contributor \
  --scope "/subscriptions/$SUB_ID/resourceGroups/rg-jobtracker"

# Informations d'identification fédérées : seules les tâches de l'environnement GitHub « production »
# du dépôt ForceTranquille/JobTracker-AI peuvent obtenir un jeton.
az ad app federated-credential create --id "$APP_ID" --parameters '{
  "name": "github-jobtracker-production",
  "issuer": "https://token.actions.githubusercontent.com",
  "subject": "repo:ForceTranquille/JobTracker-AI:environment:production",
  "audiences": ["api://AzureADTokenExchange"]
}'

echo "AZURE_CLIENT_ID=$APP_ID  AZURE_TENANT_ID=$TENANT_ID  AZURE_SUBSCRIPTION_ID=$SUB_ID"
```

(Ces trois identifiants ne sont pas des secrets.)

## Étape 3 : variables et secrets du dépôt GitHub

1. Créer l'environnement **`production`** : *Settings* → *Environments* → *New environment*. Facultatif : ajouter une approbation obligatoire (*Required reviewers*) avant chaque déploiement.
2. Définir les **variables** au niveau du dépôt (*Settings* → *Secrets and variables* → *Actions* → *Variables*) :

| Variable | Valeur | Obligatoire |
|---|---|---|
| `AZURE_CLIENT_ID` | `$APP_ID` de l'étape 2 | oui |
| `AZURE_TENANT_ID` | `$TENANT_ID` | oui |
| `AZURE_SUBSCRIPTION_ID` | `$SUB_ID` | oui |
| `AZURE_RESOURCE_GROUP` | `rg-jobtracker` | oui |
| `AZURE_WEBAPP_NAME` | nom unique, par ex. `jobtracker-rabi-2026` (adresse `https://<nom>.azurewebsites.net`) | oui |
| `AZURE_LOCATION` | région (par défaut `canadacentral`) | non |
| `AZURE_SKU_PLAN` | SKU du plan (par défaut `F1`) | non |
| `IA_FOURNISSEUR` | `Fake` (par défaut) ou `Claude` | non |

3. Définir les **secrets** (*Secrets* → *New repository secret*, ou secrets de l'environnement `production`) :

| Secret | Contenu | Obligatoire |
|---|---|---|
| `JWT_CLE` | au moins 32 caractères aléatoires (`openssl rand -base64 48`) | oui |
| `COMPTE_NOM_UTILISATEUR` | nom d'utilisateur de connexion | oui |
| `COMPTE_MOT_DE_PASSE_HACHE` | hachage produit par `hacher-mot-de-passe` (jamais le mot de passe en clair) | oui |
| `SQL_MOT_DE_PASSE_ADMIN` | mot de passe de l'administrateur SQL : 12 caractères ou plus, majuscules, minuscules, chiffres et symboles, **sans `;`** | oui |
| `IA_CLE_API` | clé de l'API Claude, seulement avec `IA_FOURNISSEUR=Claude` | non |

Avec GitHub CLI (`gh secret set` demande la valeur sans l'afficher ni l'écrire dans l'historique du shell) :

```bash
gh variable set AZURE_CLIENT_ID --body "$APP_ID"
gh variable set AZURE_TENANT_ID --body "$TENANT_ID"
gh variable set AZURE_SUBSCRIPTION_ID --body "$SUB_ID"
gh variable set AZURE_RESOURCE_GROUP --body rg-jobtracker
gh variable set AZURE_WEBAPP_NAME --body "jobtracker-<suffixe-unique>"

gh secret set JWT_CLE
gh secret set COMPTE_NOM_UTILISATEUR
gh secret set COMPTE_MOT_DE_PASSE_HACHE
gh secret set SQL_MOT_DE_PASSE_ADMIN
```

## Étape 4 : lancer le déploiement

*Actions* → **Déploiement Azure** → *Run workflow* :

- **Premier déploiement** : cocher `deployer_infra` **et** `deployer_application`.
- Déploiements suivants (code seulement) : `deployer_application` seul.
- Modifier l'infrastructure (paramètres, SKU, secrets) : `deployer_infra` ; les paramètres d'application d'App Service sont alors réécrits avec les valeurs des secrets.

Le workflow :

1. vérifie que les variables (et, pour l'infrastructure, les secrets) sont présentes, sans jamais afficher leur valeur ;
2. (`deployer_infra`) se connecte à Azure par OIDC et déploie `infra/main.bicep` ; `infra/main.bicepparam` lit les paramètres dans les variables d'environnement, si bien qu'aucun secret n'apparaît sur la ligne de commande ;
3. (`deployer_application`) compile le frontend (`ng build --configuration production`), publie l'API (`dotnet publish -c Release`), copie `frontend/dist/frontend/browser` dans `publish/wwwroot`, déploie le dossier avec `azure/webapps-deploy`, puis interroge `/health`.

Les tests ne sont pas relancés par ce workflow : ils sont exécutés par la CI à chaque `push`. Déployer une branche dont la CI est verte.

## Étape 5 : première connexion

1. Ouvrir `https://<AZURE_WEBAPP_NAME>.azurewebsites.net/health` : la réponse attendue est `{"status":"ok"}`. Le premier démarrage applique les migrations et peut prendre une à deux minutes (plan F1 et base en pause).
2. Ouvrir `https://<AZURE_WEBAPP_NAME>.azurewebsites.net` et se connecter avec `COMPTE_NOM_UTILISATEUR` et le mot de passe dont le hachage est dans `COMPTE_MOT_DE_PASSE_HACHE`.

## Dépannage

```bash
# Journaux de l'application en direct
az webapp log config --name "<nomWebApp>" --resource-group rg-jobtracker --application-logging filesystem --level information
az webapp log tail --name "<nomWebApp>" --resource-group rg-jobtracker

# Accès à la base depuis son poste (Azure Data Studio, SSMS) : ajouter temporairement son adresse IP
az sql server firewall-rule create --resource-group rg-jobtracker --server "<sqlServerName>" \
  --name mon-poste --start-ip-address "<mon IP>" --end-ip-address "<mon IP>"
```

- **L'API s'arrête au démarrage avec un message sur `Jwt:Cle`** : le secret `JWT_CLE` est absent ou fait moins de 32 caractères ; redéployer l'infrastructure après correction.
- **Erreur 503 « Service d'IA indisponible »** avec `IA_FOURNISSEUR=Claude` : le détail reprend le code HTTP et le message d'Anthropic (clé invalide, crédit insuffisant…).
- **Le nom de l'application est déjà pris** : `AZURE_WEBAPP_NAME` doit être unique dans tout Azure.

## Choix et pistes de durcissement

- **HTTPS** : l'application écoute en HTTP derrière le proxy d'App Service, qui termine TLS ; `httpsOnly` redirige tout appel HTTP vers HTTPS. L'API lit `X-Forwarded-Proto` / `X-Forwarded-For` (`UseForwardedHeaders`) pour connaître le schéma d'origine. La redirection HTTPS de l'API (`Https:Rediriger`) reste donc désactivée.
- **Secrets** : stockés comme paramètres d'application chiffrés d'App Service. Amélioration possible : un Azure Key Vault et des références `@Microsoft.KeyVault(...)`, lues avec l'identité managée déjà créée.
- **Base de données** : l'application se connecte avec l'administrateur SQL, pour rester simple. Amélioration possible : authentification Microsoft Entra avec l'identité managée de l'application et un utilisateur de base aux droits limités.
- **Actions GitHub** : épinglées par version majeure (`@v4`). Pour un durcissement complet, les épingler par SHA de commit et laisser Dependabot les mettre à jour.
