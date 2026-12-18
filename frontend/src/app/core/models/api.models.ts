import {
  EtapeRadar,
  ImportanceCompetence,
  ManqueDossierDiplome,
  ModeTravail,
  NiveauScolaire,
  SourceOffrePublique,
  StatutCandidature,
  StatutOffrePublique,
  StatutRadar,
  StatutSuggestion,
  TypeEmploi,
  TypePieceDiplome,
  VerdictAdmissibilite,
} from './enums';

// Contrats de l'API (DTO C# sérialisés en camelCase). Les identifiants sont des Guid en chaîne ;
// les dates gardent leur forme texte (DateIso, DateHeureUtc) et ne sont converties qu'à l'affichage.

/** Date sans heure (DateOnly côté API) au format « yyyy-MM-dd ». */
export type DateIso = string;
/** Date et heure UTC (DateTime côté API) au format ISO 8601. */
export type DateHeureUtc = string;

// ---------- Authentification ----------

/** Corps de POST /api/auth/connexion. */
export interface RequeteConnexion {
  nomUtilisateur: string;
  motDePasse: string;
}

/** Réponse de connexion : jeton JWT à envoyer en « Authorization: Bearer ». */
export interface ReponseConnexion {
  jeton: string;
  /** Fin de validité du jeton ; la session est effacée côté client à ce moment-là. */
  expireLeUtc: DateHeureUtc;
}

// ---------- Réponses communes ----------

/** Corps des réponses 201 (et du PUT /api/profil). */
export interface IdentifiantRessource {
  id: string;
}

/** Erreur au format application/problem+json (RFC 9457). */
export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  instance?: string;
  /** Erreurs de validation (400), regroupées par propriété. */
  errors?: Record<string, string[]>;
}

// ---------- Entreprises ----------

/** Employeur auquel se rattachent les offres d'emploi. */
export interface Entreprise {
  id: string;
  nom: string;
  ville: string | null;
  secteur: string | null;
  /** URL absolue (http ou https), si connue. */
  siteWeb: string | null;
  createdAtUtc: DateHeureUtc;
  /** Null tant que l'entreprise n'a jamais été modifiée. */
  updatedAtUtc: DateHeureUtc | null;
}

/** Corps de POST /api/entreprises ; seul le nom est obligatoire. */
export interface CreerEntrepriseRequete {
  nom: string;
  ville?: string | null;
  secteur?: string | null;
  siteWeb?: string | null;
}

// ---------- Offres d'emploi ----------

/** Fourchette salariale annoncée ; une borne inconnue vaut null. */
export interface Salaire {
  minimum: number | null;
  maximum: number | null;
  /** Code ISO 4217 de trois lettres (ex. « CAD »). */
  devise: string;
}

/** Compétence demandée par une offre, saisie à la main ou extraite par l'IA. */
export interface CompetenceRequise {
  nom: string;
  /** Une compétence obligatoire pèse plus lourd dans le score qu'une compétence souhaitée. */
  importance: ImportanceCompetence;
  /** Années d'expérience exigées ; null si l'offre n'en précise pas. */
  anneesMinimum: number | null;
}

/** Offre d'emploi suivie (saisie à la main ou créée depuis une offre suggérée). */
export interface OffreEmploi {
  id: string;
  titre: string;
  /** Texte complet de l'annonce, analysé par l'IA pour en extraire les compétences. */
  description: string;
  /** Lien vers l'annonce d'origine, si connu. */
  url: string | null;
  entrepriseId: string;
  /** Lieu de travail (ville, région), si connu. */
  localisation: string | null;
  typeEmploi: TypeEmploi;
  modeTravail: ModeTravail;
  salaire: Salaire | null;
  datePublication: DateIso | null;
  /** Vide tant que l'offre n'a pas été analysée (ou si rien n'a été saisi). */
  competences: CompetenceRequise[];
  createdAtUtc: DateHeureUtc;
  updatedAtUtc: DateHeureUtc | null;
}

/** Corps de POST /api/offres-emploi ; les champs facultatifs prennent la valeur par défaut de l'API. */
export interface CreerOffreEmploiRequete {
  titre: string;
  description: string;
  entrepriseId: string;
  typeEmploi?: TypeEmploi;
  modeTravail?: ModeTravail;
  url?: string | null;
  localisation?: string | null;
  salaire?: Salaire | null;
  datePublication?: DateIso | null;
  competences?: CompetenceRequise[] | null;
}

/** Corps de PUT /api/offres-emploi/{id} ; sans `competences`, celles de l'offre sont gardées. */
export type ModifierOffreEmploiRequete = CreerOffreEmploiRequete;

// ---------- Profil ----------

/** Compétence du profil, comparée aux compétences requises des offres. */
export interface Competence {
  nom: string;
  /** Zéro ou plus ; comparé à `anneesMinimum` de l'offre pour repérer un manque partiel. */
  anneesExperience: number;
}

/** Profil unique du chercheur d'emploi, base du score de correspondance et du CV adapté. */
export interface Profil {
  id: string;
  nomComplet: string;
  /** Titre professionnel (ex. « Développeur Full Stack .NET »). */
  titre: string;
  /** Texte du CV, utilisé par l'IA pour la lettre de motivation et le CV adapté. */
  resumeCv: string;
  /** Années d'expérience au total, toutes compétences confondues. */
  anneesExperience: number;
  competences: Competence[];
  /** Coordonnées placées sous le titre du CV adapté. */
  coordonnees: Coordonnees;
  createdAtUtc: DateHeureUtc;
  updatedAtUtc: DateHeureUtc | null;
}

/** Coordonnées du candidat ; chaque champ est facultatif (null s'il est vide). */
export interface Coordonnees {
  courriel: string | null;
  telephone: string | null;
  /** Ville et province, ex. « Sainte-Julienne, QC ». */
  localite: string | null;
  /** Adresse complète du profil LinkedIn (http ou https). */
  linkedIn: string | null;
  /** Portfolio ou GitHub (http ou https). */
  siteWeb: string | null;
}

/** Gabarit Word du CV (GET /api/profil/gabarit-cv), sans son contenu. */
export interface GabaritCv {
  nomFichier: string;
  tailleOctets: number;
  /** Date du dernier téléversement. */
  modifieLeUtc: DateHeureUtc;
}

/** Corps de PUT /api/profil : crée le profil s'il n'existe pas, sinon le remplace. */
export interface CreerOuMettreAJourProfilRequete {
  nomComplet: string;
  titre: string;
  resumeCv: string;
  anneesExperience: number;
  competences?: Competence[] | null;
  /** Remplace les coordonnées ; absent ou null les laisse inchangées. */
  coordonnees?: Coordonnees | null;
}

// ---------- Candidatures ----------

/** Correspondance entre le profil et l'offre, figée au moment du calcul. */
export interface ScoreCorrespondance {
  /** Entier de 0 à 100. */
  valeur: number;
  /** Exigences satisfaites (ex. « C# (obligatoire) »). */
  pointsForts: string[];
  /** Exigences absentes ou partielles (ex. « C# : 5 ans demandés, 3 ans au profil »). */
  manques: string[];
  /** Moment du calcul ; le profil a pu changer depuis, d'où le bouton « Recalculer ». */
  calculeLeUtc: DateHeureUtc;
}

/** Changement de statut dans l'historique d'une candidature. */
export interface EvenementCandidature {
  id: string;
  /** Null pour l'événement de création. */
  ancienStatut: StatutCandidature | null;
  nouveauStatut: StatutCandidature;
  commentaire: string | null;
  survenuLeUtc: DateHeureUtc;
}

/** Candidature à une offre d'emploi (racine d'agrégat côté domaine). */
export interface Candidature {
  id: string;
  offreEmploiId: string;
  statut: StatutCandidature;
  /** Date d'envoi, renseignée par l'API au passage au statut Postulée. */
  dateCandidature: DateIso | null;
  /** Null tant que le score n'a jamais été calculé. */
  score: ScoreCorrespondance | null;
  notes: string | null;
  /** Dernière lettre générée par l'IA, s'il y en a une. */
  lettreMotivation: string | null;
  /** CV adapté à l'offre (« # » nom, « ## » sections, « - » puces), s'il a été généré. */
  cvAdapte?: string | null;
  /** Relance planifiée ; annulée par l'API quand la candidature atteint un statut final. */
  dateRelance: DateIso | null;
  /** Vrai dans un statut final (Acceptée, Refusée, Abandonnée). */
  estTerminee: boolean;
  /** Calculé par l'API avec la date du jour du serveur. */
  relanceEstDue: boolean;
  historique: EvenementCandidature[];
  createdAtUtc: DateHeureUtc;
  updatedAtUtc: DateHeureUtc | null;
}

/** Corps de POST /api/candidatures ; la candidature naît au statut Brouillon. */
export interface CreerCandidatureRequete {
  offreEmploiId: string;
  notes?: string | null;
}

/** Corps de PUT /api/candidatures/{id}/statut ; une transition interdite répond 422. */
export interface ChangerStatutRequete {
  nouveauStatut: StatutCandidature;
  /** Conservé dans l'historique. */
  commentaire?: string | null;
}

/** Corps de PUT /api/candidatures/{id}/relance. */
export interface PlanifierRelanceRequete {
  date: DateIso;
}

/** Corps de PUT /api/candidatures/{id}/notes ; null efface les notes. */
export interface ModifierNotesRequete {
  notes: string | null;
}

/** Corps de POST /api/candidatures/{id}/lettre-motivation. */
export interface GenererLettreMotivationRequete {
  /** Ton souhaité (ex. « formel », « chaleureux ») ; null : ton par défaut de l'API. */
  ton: string | null;
}

/** Réponse de POST /api/candidatures/{id}/lettre-motivation. */
export interface LettreMotivationReponse {
  lettre: string;
}

// ---------- Compétences à apprendre ----------

/** Compétence absente du profil et demandée par des offres visées par des candidatures en cours. */
export interface CompetenceAApprendre {
  /** Nom tel qu'écrit dans la première offre rencontrée (les variantes sont regroupées). */
  nom: string;
  /** Nombre d'offres distinctes qui la demandent. */
  nombreOffres: number;
}

// ---------- Offres suggérées ----------

/** Offre collectée automatiquement (Adzuna, Jooble ou offres d'exemple), notée par rapport au profil. */
export interface OffreSuggeree {
  id: string;
  /** « Adzuna », « Exemple »… : à citer à l'affichage. */
  source: string;
  /** Identifiant chez la source ; sert à ne pas enregistrer deux fois la même offre. */
  idExterne: string;
  titre: string;
  nomEntreprise: string;
  lieu: string | null;
  url: string;
  /** Extrait de la description ; peut être vide si la source n'en fournit pas. */
  extrait: string;
  datePublication: DateIso | null;
  salaire: Salaire | null;
  score: ScoreCorrespondance | null;
  competences: CompetenceRequise[];
  statut: StatutSuggestion;
  /** Candidature créée, si l'offre a été ajoutée. */
  candidatureId: string | null;
  collecteeLeUtc: DateHeureUtc;
  /** Code du pays de la recherche (« ca », « ma »…). */
  pays?: string | null;
  /** Veille qui a trouvé l'offre ; « Entreprise suivie » pour une recherche d'employeur. */
  nomVeille?: string | null;
  /** Mode de travail déduit de l'annonce, s'il est mentionné. */
  modeTravail?: ModeTravail | null;
  /** L'employeur fait partie des entreprises suivies. */
  entrepriseSuivie?: boolean;
}

/** Bilan de POST /api/offres-suggerees/actualiser. */
export interface CollecteResultat {
  /** Sources interrogées (« Adzuna », « Adzuna + Jooble » ou « Exemple »). */
  fournisseur: string;
  /** Recherches lancées : mots-clés × lieux × sources. */
  recherches: number;
  /** Offres renvoyées par les sources, doublons compris. */
  trouvees: number;
  /** Offres jamais vues, enregistrées comme suggestions. */
  nouvelles: number;
  /** Nouvelles offres dont l'IA a extrait les compétences. */
  analysees: number;
  /** Messages en français des recherches ou analyses en échec ; vide si tout a réussi. */
  erreurs: string[];
  /** Annonces écartées parce qu'une autre source avait déjà la même offre. */
  doublons?: number;
}

/** Réponse 201 de POST /api/offres-suggerees/{id}/ajouter. */
export interface OffreSuggereeAjoutee {
  /** Candidature créée au statut Brouillon. */
  candidatureId: string;
  /** Offre d'emploi créée à partir de la suggestion. */
  offreEmploiId: string;
}

/** GET /api/offres-suggerees/resume : pastille de navigation et carte du tableau de bord. */
export interface ResumeOffresSuggerees {
  /** Sources configurées (« Adzuna », « Adzuna + Jooble » ou « Exemple »). */
  fournisseur: string;
  /** Offres au statut Nouvelle. */
  nombreNouvelles: number;
  /** Meilleur score parmi les nouvelles offres, s'il y en a. */
  meilleurScore: number | null;
  /** Moment de la dernière offre collectée, s'il y en a une. */
  derniereCollecteUtc: DateHeureUtc | null;
}

// ---------- Veilles et entreprises suivies ----------

/** Veille personnalisée : mots-clés, pays et villes exécutés par la collecte. */
export interface Veille {
  id: string;
  nom: string;
  motsCles: string;
  /** Code ISO du pays en minuscules (ex. « ca »). */
  pays: string;
  /** Vide : tout le pays. */
  lieux: string[];
  /** Seules les veilles actives sont exécutées par la collecte du matin. */
  active: boolean;
  createdAtUtc: DateHeureUtc;
  updatedAtUtc: DateHeureUtc | null;
}

/** Corps de POST /api/veilles et de PUT /api/veilles/{id}. */
export interface VeilleRequete {
  nom: string;
  motsCles: string;
  pays: string;
  lieux: string[];
  active: boolean;
}

/** Regroupement des pays dans le sélecteur de la page Veilles. */
export type RegionPays = 'AmeriqueDuNord' | 'Europe' | 'Maghreb' | 'Golfe';

/** GET /api/veilles/pays : pays proposés et sources configurées qui les couvrent. */
export interface PaysRecherche {
  /** Code ISO en minuscules (ex. « ma »). */
  code: string;
  /** Nom du pays en français. */
  libelle: string;
  region: RegionPays;
  /** Vide : aucune source ne couvre ce pays, une veille n'y trouvera rien. */
  sources: string[];
}

/** Employeur dont les offres sont cherchées à chaque collecte. */
export interface EntrepriseSuivie {
  id: string;
  nom: string;
  createdAtUtc: DateHeureUtc;
}

/** Réponse de POST /api/candidatures/{id}/cv-adapte. */
export interface CvAdapteReponse {
  /** Même format que `Candidature.cvAdapte`. */
  cv: string;
}

// --- Radar d'embauche ---

/** Code CNP proposé dans la recherche du radar. */
export interface CodeCnp {
  /** Code de la Classification nationale des professions (ex. « 21232 »). */
  code: string;
  titre: string;
}

/** Critères de GET /api/postes : un métier ou des mots-clés au moins. */
export interface CriteresPostes {
  /** Code de la province (« ON ») ; null pour toutes. */
  province: string | null;
  codeCnp: string | null;
  motsCles: string | null;
}

/** Réponse de GET /api/postes. */
export interface RecherchePostes {
  /** Du plus récent au plus ancien. */
  postes: PosteTrouve[];
  /** Intitulés réellement cherchés. */
  motsCles: string[];
  /** Sources en échec, une fois chacune. */
  erreurs: string[];
}

/** Poste trouvé, pas encore enregistré dans JobTracker. */
export interface PosteTrouve {
  /** Unique dans les résultats (source et identifiant). */
  cle: string;
  titre: string;
  entreprise: string | null;
  lieu: string | null;
  /** Code de la province (« QC »). */
  province: string;
  url: string;
  extrait: string;
  datePublication: DateIso | null;
  salaireMin: number | null;
  salaireMax: number | null;
  modeTravail: ModeTravail | null;
  source: string;
}

/** Critère de recherche du radar (tous les champs sont facultatifs). */
export interface RechercheRadarRequete {
  /** Ville ; null pour tout le pays. */
  lieu: string | null;
  pays: string | null;
  /** Secteur ou mots-clés ajoutés aux intitulés déduits du code CNP. */
  secteur: string | null;
  codeCnp: string | null;
}

/** Entreprise trouvée par le radar. */
export interface ResultatRadar {
  nom: string;
  /** Offres actives trouvées pour cette recherche. */
  nombreOffres: number;
  /** Jusqu'à trois intitulés de poste ouverts. */
  postes: string[];
  /** Jusqu'à trois lieux de travail. */
  lieux: string[];
  sources: string[];
  derniereOffre: DateIso | null;
  /** Lien vers l'offre la plus récente. */
  urlOffre: string | null;
  /** Renseigné si l'entreprise est déjà sous le radar. */
  favoriId: string | null;
  statut: StatutRadar | null;
  /** Écart d'offres actives avec l'observation précédente du favori (positif : elle recrute davantage). */
  tendance: number | null;
}

/** Réponse de POST /api/radar/recherche. */
export interface RechercheRadar {
  /** Par nombre d'offres décroissant. */
  entreprises: ResultatRadar[];
  /** Intitulés réellement cherchés, déduits du code CNP et du secteur. */
  motsCles: string[];
  /** Offres distinctes analysées. */
  nombreOffres: number;
  /** Sources en échec (injoignable, quota atteint…), une fois chacune. */
  erreurs: string[];
  /** Clé des critères de la recherche, renvoyée à l'ajout d'un favori (tendance comparable). */
  criteres: string;
  /** Aucune source d'offres ne couvre le pays : rien n'a pu être cherché. */
  aucuneSource?: boolean;
}

/** Entreprise gardée sous le radar. */
export interface EntrepriseRadar {
  id: string;
  nom: string;
  ville: string | null;
  secteur: string | null;
  /** Page carrières de l'entreprise. */
  siteCarrieres: string | null;
  /** Avance d'elle-même quand une étape est notée (un CV envoyé passe à CandidatureEnvoyee), jamais en arrière, et jamais depuis PasPourMoi. */
  statut: StatutRadar;
  contactNom: string | null;
  contactPoste: string | null;
  contactCourriel: string | null;
  /** URL du profil LinkedIn du contact. */
  contactLinkedIn: string | null;
  notes: string | null;
  /** Offres actives observées à la dernière recherche. */
  offresActives: number | null;
  /** Écart avec l'observation précédente (positif : l'entreprise recrute davantage). */
  tendance: number | null;
  /** Moment de la dernière observation des offres actives. */
  offresVuesLeUtc: DateHeureUtc | null;
  createdAtUtc: DateHeureUtc;
  updatedAtUtc: DateHeureUtc | null;
  /** Chronologie, la plus récente d'abord (absente d'un favori pas encore relu). */
  evenements?: EvenementRadar[];
  /** Prochaine étape prévue (« Relancer Julie ») et sa date. */
  prochaineAction?: string | null;
  /** Une date passée signale une étape en retard. */
  prochaineActionLe?: DateIso | null;
}

/** Étape de la chronologie d'un favori. */
export interface EvenementRadar {
  id: string;
  etape: EtapeRadar;
  /** Détail facultatif (obligatoire pour une note) ; pour un changement de statut : « À contacter → Contactée ». */
  description: string | null;
  /** Vrai pour un changement de statut ajouté par l'application, pas par l'utilisateur. */
  automatique: boolean;
  survenuLeUtc: DateHeureUtc;
}

/** Corps de POST /api/radar/favoris/{id}/demarches. */
export interface NoterEtapeRadarRequete {
  etape: EtapeRadar;
  description: string | null;
  /** Vraie date de l'étape, qui peut être passée ; null : maintenant. */
  survenuLeUtc: DateHeureUtc | null;
}

/** Corps de PUT /api/radar/favoris/{id}/prochaine-etape. */
export interface ProchaineEtapeRadar {
  /** Action vide ou null : la prochaine étape est effacée. */
  action: string | null;
  le: DateIso | null;
}

/** Relation LinkedIn qui travaille dans une entreprise. */
export interface ContactLinkedIn {
  nomComplet: string;
  poste: string | null;
  /** Profil LinkedIn de la relation. */
  url: string | null;
  /** Entreprise telle qu'écrite sur LinkedIn (peut différer du nom de la carte : « Groupe CGI » pour « CGI »). */
  entreprise: string | null;
}

/**
 * Relations connues dans une entreprise (réponse de POST /api/radar/contacts/correspondances).
 * Une entreprise sans aucune relation est absente de la réponse.
 */
export interface ContactsEntreprise {
  /** Nom de l'entreprise tel qu'envoyé dans la requête. */
  nom: string;
  contacts: ContactLinkedIn[];
}

/** Relations LinkedIn importées : nombre et date du dernier import. */
export interface ResumeContacts {
  nombre: number;
  /** Null si aucun import n'a encore été fait. */
  importeLeUtc: DateHeureUtc | null;
}

/** Bilan d'un import de Connections.csv. */
export interface ImportContacts {
  nombreImportes: number;
  /** Lignes ignorées faute de nom. */
  nombreIgnores: number;
}

/** Contrat public récent (SEAO) obtenu par une entreprise. */
export interface ContratPublic {
  /** Entreprise qui a obtenu le contrat. */
  fournisseur: string;
  /** Organisme public acheteur (ex. « Hydro-Québec »). */
  acheteur: string | null;
  /** Objet du contrat. */
  titre: string | null;
  /** Montant en dollars, s'il est publié. */
  montant: number | null;
  /** Date d'octroi, si elle est publiée. */
  date: DateIso | null;
}

/** Signal des contrats publics pour une liste d'entreprises (POST /api/radar/contrats). */
export interface SignalContrats {
  /** Seulement les entreprises qui ont au moins un contrat récent. */
  entreprises: { nom: string; contrats: ContratPublic[] }[];
  /** Description de la source lue, pour l'attribution. */
  source: string | null;
  /** Message si la source n'a pas pu être lue ; affiché discrètement, sans bloquer le radar. */
  erreur: string | null;
  /** Signal désactivé par la configuration : aucun message à afficher. */
  desactive: boolean;
}

/** Courriel de candidature spontanée rédigé par l'IA. */
export interface CourrielSpontane {
  objet: string;
  corps: string;
  /** Courriel du contact s'il est noté dans la fiche, sinon null. */
  destinataire: string | null;
}

/** Corps de POST /api/radar/favoris ; un nom déjà suivi renvoie l'identifiant existant. */
export interface AjouterFavoriRadarRequete {
  nom: string;
  ville: string | null;
  /** Secteur ou mots-clés de la recherche. */
  secteur: string | null;
  /** Offres actives au moment de l'ajout, s'il est connu. */
  offresActives: number | null;
  /** Clé `RechercheRadar.criteres` : la tendance ne compare que des recherches identiques. */
  criteres: string | null;
}

/** Corps de PUT /api/radar/favoris/{id} : remplace tous les champs modifiables de la fiche. */
export interface ModifierFavoriRadarRequete {
  statut: StatutRadar;
  ville: string | null;
  secteur: string | null;
  siteCarrieres: string | null;
  contactNom: string | null;
  contactPoste: string | null;
  contactCourriel: string | null;
  contactLinkedIn: string | null;
  notes: string | null;
}

/** Récapitulatif du jour : ce qui attend une action, du plus urgent au moins urgent. */
export interface Recapitulatif {
  jour: DateIso;
  /** Candidatures dont la relance planifiée est arrivée. */
  relancesDues: CandidatureRecap[];
  /** Prochaines étapes du radar arrivées à échéance. */
  etapesRadar: EtapeRadarRecap[];
  /** Brouillons pas encore envoyés. */
  candidaturesAEnvoyer: CandidatureRecap[];
  /** Meilleures offres suggérées sans candidature, du meilleur score au moins bon. */
  offresAPostuler: OffreRecap[];
  /** Total des offres retenues, avant la limite d'affichage de `offresAPostuler`. */
  nombreOffresAPostuler: number;
  /** Score minimal (0 à 100) appliqué aux offres suggérées. */
  scoreMin: number;
  /** Vrai s'il n'y a rien à faire aujourd'hui. */
  estVide: boolean;
}

/** Candidature à relancer ou à envoyer. */
export interface CandidatureRecap {
  id: string;
  titre: string;
  entreprise: string;
  url: string | null;
  /** Date de référence : relance prévue, ou création du brouillon. */
  depuis: DateIso;
  /** Jours écoulés depuis `depuis` (0 = aujourd'hui). */
  jours: number;
}

/** Prochaine étape d'une entreprise du radar. */
export interface EtapeRadarRecap {
  favoriId: string;
  entreprise: string;
  /** Ce qui est prévu (« Relancer Julie »). */
  action: string;
  le: DateIso;
  /** 0 si c'est aujourd'hui. */
  joursDeRetard: number;
}

/** Offre suggérée à ne pas laisser passer. */
export interface OffreRecap {
  /** Identifiant de l'offre suggérée (pas d'une offre d'emploi). */
  id: string;
  titre: string;
  entreprise: string;
  lieu: string | null;
  /** Score de correspondance, de 0 à 100. */
  score: number;
  url: string;
  modeTravail: ModeTravail | null;
  /** Jours depuis que l'offre a été trouvée. */
  joursEnAttente: number;
}

/** Résultat de POST /api/recapitulatif/envoyer. */
export interface EnvoiRecapitulatif {
  /** Vrai si au moins un canal l'a reçu. */
  envoye: boolean;
  /** Pourquoi rien n'a été envoyé (rien à faire, aucun canal), sinon null. */
  raison: string | null;
  /** Un message par canal en échec. */
  erreurs: string[];
  recapitulatif: Recapitulatif;
}

/** Pièce jointe à un diplôme (sans son contenu). */
export interface PieceDiplome {
  id: string;
  type: TypePieceDiplome;
  nomFichier: string;
  /** Type réel du fichier : application/pdf ou image/…. */
  typeContenu: string;
  tailleOctets: number;
  ajouteeLeUtc: string;
}

/** Diplôme du profil, avec ses pièces et ce qui manque à son dossier. */
export interface Diplome {
  id: string;
  titre: string;
  etablissement: string;
  pays: string;
  anneeObtention: number | null;
  niveau: NiveauScolaire;
  domaine: string | null;
  /** Repère québécois de l'évaluation comparative (diplôme étranger). */
  niveauEquivalence: NiveauScolaire | null;
  estObtenuAuCanada: boolean;
  /** Niveau reconnu au Québec, ou null tant que l'équivalence n'est pas saisie. */
  niveauReconnu: NiveauScolaire | null;
  /** La plus récente d'abord. */
  pieces: PieceDiplome[];
  /** Vide si le dossier est complet. */
  manques: ManqueDossierDiplome[];
}

/** GET /api/profil/diplomes. */
export interface DossierDiplomes {
  /** Du plus récent au plus ancien. */
  diplomes: Diplome[];
  niveauLePlusEleve: NiveauScolaire | null;
  dossiersIncomplets: number;
}

/** Fiche envoyée pour créer ou modifier un diplôme. */
export interface DiplomeSaisie {
  titre: string;
  etablissement: string;
  pays: string;
  anneeObtention: number | null;
  niveau: NiveauScolaire;
  domaine: string | null;
  niveauEquivalence: NiveauScolaire | null;
}

/** Ce que l'IA a lu dans un document (POST /api/profil/diplomes/lecture) ; rien n'est enregistré. */
export interface LectureDiplome {
  typePiece: TypePieceDiplome | null;
  titre: string | null;
  etablissement: string | null;
  pays: string | null;
  anneeObtention: number | null;
  niveau: NiveauScolaire | null;
  domaine: string | null;
  niveauEquivalence: NiveauScolaire | null;
  /** Diplôme déjà enregistré auquel le document se rattache probablement. */
  diplomeCorrespondantId: string | null;
}

/** Corps d'emploi de la fonction publique et sa condition de scolarité habituelle. */
export interface CorpsEmploi {
  code: string;
  libelle: string;
  categorie: string;
  niveauMinimum: NiveauScolaire | null;
  conditions: string;
}

/** Offre de la fonction publique, évaluée pour aujourd'hui. */
export interface OffreFonctionPublique {
  id: string;
  titre: string;
  organisme: string;
  corps: CorpsEmploi;
  lieu: string | null;
  numeroOffre: string | null;
  url: string | null;
  debutInscription: DateIso | null;
  /** Dernier jour pour postuler ; null sans date limite. */
  finInscription: DateIso | null;
  anneesExperienceExigees: number | null;
  exigences: string | null;
  statut: StatutOffrePublique;
  source: SourceOffrePublique;
  dateCandidature: DateIso | null;
  ajouteeLeUtc: string;
  verdict: VerdictAdmissibilite;
  /** Pourquoi, en une phrase. */
  raison: string;
  /** 0 = dernier jour ; null sans date limite ou une fois expirée. */
  joursRestants: number | null;
  expiree: boolean;
  /** De 0 à 100 : par où commencer. */
  priorite: number;
}

/** GET /api/fonction-publique/offres. */
export interface FonctionPublique {
  /** Offres à l'étude par priorité, puis les autres. */
  offres: OffreFonctionPublique[];
  niveauReconnu: NiveauScolaire | null;
  anneesExperience: number;
  corps: CorpsEmploi[];
}

/** Fiche envoyée pour créer ou modifier une offre de la fonction publique. */
export interface OffrePubliqueSaisie {
  titre: string;
  organisme: string;
  codeCorps: string;
  lieu: string | null;
  numeroOffre: string | null;
  url: string | null;
  debutInscription: DateIso | null;
  finInscription: DateIso | null;
  anneesExperienceExigees: number | null;
  exigences: string | null;
}

/** Résultat de POST /api/fonction-publique/alertes. */
export interface ResultatImportAlerte {
  ajoutees: OffreFonctionPublique[];
  /** Offres de l'alerte déjà dans JobTracker. */
  dejaPresentes: number;
  /** Offres trouvées dans l'alerte. */
  lues: number;
}
