// Paramètres du déploiement Azure. Aucune valeur réelle n'est écrite ici : tout est lu dans les variables
// d'environnement au moment du déploiement (dans GitHub Actions : variables et secrets du dépôt).
//
// En local (Bash) :
//   export AZURE_WEBAPP_NAME=jobtracker-<suffixe-unique>
//   export JWT_CLE="$(openssl rand -base64 48)"
//   export COMPTE_NOM_UTILISATEUR=rabi
//   export COMPTE_MOT_DE_PASSE_HACHE='<hachage>'
//   export SQL_MOT_DE_PASSE_ADMIN='<mot de passe fort, sans « ; »>'
//   az deployment group create --resource-group rg-jobtracker --parameters infra/main.bicepparam
//
// Une variable obligatoire absente fait échouer la compilation avant tout appel à Azure.
using 'main.bicep'

param nomWebApp = readEnvironmentVariable('AZURE_WEBAPP_NAME')
param location = readEnvironmentVariable('AZURE_LOCATION', 'canadacentral')
param skuPlan = readEnvironmentVariable('AZURE_SKU_PLAN', 'F1')
param iaFournisseur = readEnvironmentVariable('IA_FOURNISSEUR', 'Fake')

// Secrets
param jwtCle = readEnvironmentVariable('JWT_CLE')
param compteNomUtilisateur = readEnvironmentVariable('COMPTE_NOM_UTILISATEUR')
param compteMotDePasseHache = readEnvironmentVariable('COMPTE_MOT_DE_PASSE_HACHE')
param iaCleApi = readEnvironmentVariable('IA_CLE_API', '')
param sqlMotDePasseAdmin = readEnvironmentVariable('SQL_MOT_DE_PASSE_ADMIN')

// Offre gratuite Azure SQL (nombre de bases gratuites limité par abonnement). Mettre false pour une base Basic payante.
param utiliserOffreGratuiteSql = true
