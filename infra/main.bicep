// Infrastructure Azure de JobTracker-AI (déploiement manuel, voir docs/deploiement-azure.md).
//
//   - Plan App Service Linux (F1 gratuit par défaut) et application web .NET 10 (API + frontend Angular) ;
//   - serveur logique Azure SQL et base de données (offre gratuite serverless par défaut).
//
// Déploiement : az deployment group create --resource-group <groupe> --parameters infra/main.bicepparam
// Rien n'est créé automatiquement : ce fichier n'est utilisé que par ce déploiement manuel.

targetScope = 'resourceGroup'

// ---------------------------------------------------------------------------
// Paramètres
// ---------------------------------------------------------------------------

@description('Région Azure des ressources (par défaut : celle du groupe de ressources).')
param location string = resourceGroup().location

@description('Nom de l\'application web, unique dans tout Azure : il forme l\'adresse https://<nom>.azurewebsites.net.')
@minLength(2)
@maxLength(60)
param nomWebApp string

@description('SKU du plan App Service : F1 (gratuit), B1, B2, B3, S1, P0v3 ou P1v3.')
param skuPlan string = 'F1'

@description('Fournisseur d\'IA de l\'application : Fake (hors ligne, aucune clé) ou Claude.')
param iaFournisseur string = 'Fake'

@description('Émetteur (iss) des jetons JWT.')
param jwtEmetteur string = 'JobTracker-AI'

@description('Audience (aud) des jetons JWT.')
param jwtAudience string = 'JobTracker-AI'

@description('Clé de signature des jetons JWT (au moins 32 caractères aléatoires).')
@secure()
@minLength(32)
param jwtCle string

@description('Nom d\'utilisateur du compte unique de l\'application.')
@secure()
param compteNomUtilisateur string

@description('Hachage du mot de passe du compte (format ASP.NET Core Identity, jamais le mot de passe en clair).')
@secure()
param compteMotDePasseHache string

@description('Clé de l\'API Claude (facultative ; seulement avec iaFournisseur = Claude).')
@secure()
param iaCleApi string = ''

@description('Identifiant de l\'administrateur SQL (authentification SQL).')
param sqlNomAdmin string = 'jobtrackeradmin'

@description('Mot de passe de l\'administrateur SQL (au moins 8 caractères, trois catégories parmi majuscules, minuscules, chiffres, symboles ; sans « ; »).')
@secure()
@minLength(12)
param sqlMotDePasseAdmin string

@description('Nom de la base de données.')
param nomBaseSql string = 'jobtracker'

@description('true : base serverless avec l\'offre gratuite Azure SQL (nombre de bases gratuites limité par abonnement ; mise en pause quand le quota mensuel est épuisé). false : base Basic (environ 5 $ US par mois).')
param utiliserOffreGratuiteSql bool = true

// ---------------------------------------------------------------------------
// Variables
// ---------------------------------------------------------------------------

var suffixe = uniqueString(resourceGroup().id)
var nomPlan = 'plan-${nomWebApp}'
var nomServeurSql = 'sql-jobtracker-${suffixe}'
var estPlanGratuit = toUpper(skuPlan) == 'F1'

var niveauxPlan = {
  F1: 'Free'
  B1: 'Basic'
  B2: 'Basic'
  B3: 'Basic'
  S1: 'Standard'
  P0v3: 'PremiumV3'
  P1v3: 'PremiumV3'
}

// Offre gratuite : General Purpose serverless Gen5 (1 vCore au plus, 0,5 au moins), pause automatique.
var skuBaseGratuite = {
  name: 'GP_S_Gen5'
  tier: 'GeneralPurpose'
  family: 'Gen5'
  capacity: 1
}

var skuBaseBasic = {
  name: 'Basic'
  tier: 'Basic'
  capacity: 5
}

var proprietesBaseGratuite = {
  useFreeLimit: true
  freeLimitExhaustionBehavior: 'AutoPause'
  autoPauseDelay: 60
  minCapacity: json('0.5')
  requestedBackupStorageRedundancy: 'Local'
  zoneRedundant: false
}

var proprietesBaseBasic = {
  requestedBackupStorageRedundancy: 'Local'
  zoneRedundant: false
}

// ---------------------------------------------------------------------------
// Azure SQL
// ---------------------------------------------------------------------------

resource serveurSql 'Microsoft.Sql/servers@2023-08-01-preview' = {
  name: nomServeurSql
  location: location
  properties: {
    administratorLogin: sqlNomAdmin
    administratorLoginPassword: sqlMotDePasseAdmin
    version: '12.0'
    minimalTlsVersion: '1.2'
    publicNetworkAccess: 'Enabled'
  }
}

// Règle spéciale 0.0.0.0 : autorise les services Azure (dont App Service) à joindre le serveur.
// Aucune adresse Internet n'est autorisée ; ajouter une règle pour son poste au besoin (voir la doc).
resource regleServicesAzure 'Microsoft.Sql/servers/firewallRules@2023-08-01-preview' = {
  parent: serveurSql
  name: 'AllowAllWindowsAzureIps'
  properties: {
    startIpAddress: '0.0.0.0'
    endIpAddress: '0.0.0.0'
  }
}

resource baseSql 'Microsoft.Sql/servers/databases@2023-08-01-preview' = {
  parent: serveurSql
  name: nomBaseSql
  location: location
  sku: utiliserOffreGratuiteSql ? skuBaseGratuite : skuBaseBasic
  properties: utiliserOffreGratuiteSql ? proprietesBaseGratuite : proprietesBaseBasic
}

// ---------------------------------------------------------------------------
// App Service
// ---------------------------------------------------------------------------

resource plan 'Microsoft.Web/serverfarms@2023-12-01' = {
  name: nomPlan
  location: location
  kind: 'linux'
  sku: {
    name: skuPlan
    tier: niveauxPlan[skuPlan]
  }
  properties: {
    reserved: true // Linux
  }
}

resource webApp 'Microsoft.Web/sites@2023-12-01' = {
  name: nomWebApp
  location: location
  kind: 'app,linux'
  identity: {
    type: 'SystemAssigned'
  }
  dependsOn: [
    regleServicesAzure // la base doit être joignable dès le premier démarrage (migrations)
  ]
  properties: {
    serverFarmId: plan.id
    httpsOnly: true
    clientAffinityEnabled: false
    siteConfig: {
      linuxFxVersion: 'DOTNETCORE|10.0'
      appCommandLine: 'dotnet JobTracker.Api.dll'
      alwaysOn: !estPlanGratuit // non disponible sur F1
      ftpsState: 'Disabled'
      minTlsVersion: '1.2'
      scmMinTlsVersion: '1.2'
      http20Enabled: true
      appSettings: [
        { name: 'ASPNETCORE_ENVIRONMENT', value: 'Production' }
        { name: 'Database__AppliquerMigrationsAuDemarrage', value: 'true' }
        { name: 'Ia__Fournisseur', value: iaFournisseur }
        { name: 'Ia__CleApi', value: iaCleApi }
        { name: 'Jwt__Emetteur', value: jwtEmetteur }
        { name: 'Jwt__Audience', value: jwtAudience }
        { name: 'Jwt__Cle', value: jwtCle }
        { name: 'Compte__NomUtilisateur', value: compteNomUtilisateur }
        { name: 'Compte__MotDePasseHache', value: compteMotDePasseHache }
        // Paquet déjà compilé par le workflow : aucun build côté App Service.
        { name: 'SCM_DO_BUILD_DURING_DEPLOYMENT', value: 'false' }
      ]
      // Exposée à l'application sous ConnectionStrings:DefaultConnection (variable SQLAZURECONNSTR_DefaultConnection).
      connectionStrings: [
        {
          name: 'DefaultConnection'
          type: 'SQLAzure'
          connectionString: 'Server=tcp:${serveurSql.properties.fullyQualifiedDomainName},1433;Initial Catalog=${baseSql.name};Persist Security Info=False;User ID=${sqlNomAdmin};Password=${sqlMotDePasseAdmin};MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=60;'
        }
      ]
    }
  }
}

// ---------------------------------------------------------------------------
// Sorties (aucun secret)
// ---------------------------------------------------------------------------

@description('Nom de l\'application web (variable AZURE_WEBAPP_NAME du workflow).')
output webAppName string = webApp.name

@description('Adresse publique de l\'application.')
output url string = 'https://${webApp.properties.defaultHostName}'

@description('Nom du serveur Azure SQL.')
output sqlServerName string = serveurSql.name
