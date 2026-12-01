import { EtapeRadar, ImportanceCompetence, ModeTravail, StatutCandidature, StatutRadar, StatutSuggestion, TypeEmploi } from './enums';

/** Date sans heure (DateOnly côté API) au format « yyyy-MM-dd ». */
export type DateIso = string;
/** Date et heure UTC (DateTime côté API) au format ISO 8601. */
export type DateHeureUtc = string;

// ---------- Authentification ----------

export interface RequeteConnexion {
  nomUtilisateur: string;
  motDePasse: string;
}

export interface ReponseConnexion {
  jeton: string;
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

export interface Entreprise {
  id: string;
  nom: string;
  ville: string | null;
  secteur: string | null;
  siteWeb: string | null;
  createdAtUtc: DateHeureUtc;
  updatedAtUtc: DateHeureUtc | null;
}

export interface CreerEntrepriseRequete {
  nom: string;
  ville?: string | null;
  secteur?: string | null;
  siteWeb?: string | null;
}

// ---------- Offres d'emploi ----------

export interface Salaire {
  minimum: number | null;
  maximum: number | null;
  devise: string;
}

export interface CompetenceRequise {
  nom: string;
  importance: ImportanceCompetence;
  anneesMinimum: number | null;
}

export interface OffreEmploi {
  id: string;
  titre: string;
  description: string;
  url: string | null;
  entrepriseId: string;
  localisation: string | null;
  typeEmploi: TypeEmploi;
  modeTravail: ModeTravail;
  salaire: Salaire | null;
  datePublication: DateIso | null;
  competences: CompetenceRequise[];
  createdAtUtc: DateHeureUtc;
  updatedAtUtc: DateHeureUtc | null;
}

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

// ---------- Profil ----------

export interface Competence {
  nom: string;
  anneesExperience: number;
}

export interface Profil {
  id: string;
  nomComplet: string;
  titre: string;
  resumeCv: string;
  anneesExperience: number;
  competences: Competence[];
  createdAtUtc: DateHeureUtc;
  updatedAtUtc: DateHeureUtc | null;
}

/** Gabarit Word du CV (GET /api/profil/gabarit-cv), sans son contenu. */
export interface GabaritCv {
  nomFichier: string;
  tailleOctets: number;
  modifieLeUtc: DateHeureUtc;
}

export interface CreerOuMettreAJourProfilRequete {
  nomComplet: string;
  titre: string;
  resumeCv: string;
  anneesExperience: number;
  competences?: Competence[] | null;
}

// ---------- Candidatures ----------

export interface ScoreCorrespondance {
  valeur: number;
  pointsForts: string[];
  manques: string[];
  calculeLeUtc: DateHeureUtc;
}

export interface EvenementCandidature {
  id: string;
  ancienStatut: StatutCandidature | null;
  nouveauStatut: StatutCandidature;
  commentaire: string | null;
  survenuLeUtc: DateHeureUtc;
}

export interface Candidature {
  id: string;
  offreEmploiId: string;
  statut: StatutCandidature;
  dateCandidature: DateIso | null;
  score: ScoreCorrespondance | null;
  notes: string | null;
  lettreMotivation: string | null;
  /** CV adapté à l'offre (« # » nom, « ## » sections, « - » puces), s'il a été généré. */
  cvAdapte?: string | null;
  dateRelance: DateIso | null;
  estTerminee: boolean;
  relanceEstDue: boolean;
  historique: EvenementCandidature[];
  createdAtUtc: DateHeureUtc;
  updatedAtUtc: DateHeureUtc | null;
}

export interface CreerCandidatureRequete {
  offreEmploiId: string;
  notes?: string | null;
}

export interface ChangerStatutRequete {
  nouveauStatut: StatutCandidature;
  commentaire?: string | null;
}

export interface PlanifierRelanceRequete {
  date: DateIso;
}

export interface ModifierNotesRequete {
  notes: string | null;
}

export interface GenererLettreMotivationRequete {
  ton: string | null;
}

export interface LettreMotivationReponse {
  lettre: string;
}

// ---------- Compétences à apprendre ----------

export interface CompetenceAApprendre {
  nom: string;
  nombreOffres: number;
}

// ---------- Offres suggérées ----------

/** Offre collectée automatiquement (Adzuna, Jooble ou offres d'exemple), notée par rapport au profil. */
export interface OffreSuggeree {
  id: string;
  /** « Adzuna », « Exemple »… : à citer à l'affichage. */
  source: string;
  idExterne: string;
  titre: string;
  nomEntreprise: string;
  lieu: string | null;
  url: string;
  extrait: string;
  datePublication: DateIso | null;
  salaire: Salaire | null;
  score: ScoreCorrespondance | null;
  competences: CompetenceRequise[];
  statut: StatutSuggestion;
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
  fournisseur: string;
  recherches: number;
  trouvees: number;
  nouvelles: number;
  analysees: number;
  erreurs: string[];
}

/** Réponse 201 de POST /api/offres-suggerees/{id}/ajouter. */
export interface OffreSuggereeAjoutee {
  candidatureId: string;
  offreEmploiId: string;
}

/** GET /api/offres-suggerees/resume : pastille de navigation et carte du tableau de bord. */
export interface ResumeOffresSuggerees {
  fournisseur: string;
  nombreNouvelles: number;
  meilleurScore: number | null;
  derniereCollecteUtc: DateHeureUtc | null;
}

// ---------- Veilles et entreprises suivies ----------

/** Veille personnalisée : mots-clés, pays et villes exécutés par la collecte. */
export interface Veille {
  id: string;
  nom: string;
  motsCles: string;
  pays: string;
  /** Vide : tout le pays. */
  lieux: string[];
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

export type RegionPays = 'AmeriqueDuNord' | 'Europe' | 'Maghreb' | 'Golfe';

/** GET /api/veilles/pays : pays proposés et sources configurées qui les couvrent. */
export interface PaysRecherche {
  code: string;
  libelle: string;
  region: RegionPays;
  sources: string[];
}

export interface EntrepriseSuivie {
  id: string;
  nom: string;
  createdAtUtc: DateHeureUtc;
}

/** Réponse de POST /api/candidatures/{id}/cv-adapte. */
export interface CvAdapteReponse {
  cv: string;
}

// --- Radar d'embauche ---

/** Code CNP proposé dans la recherche du radar. */
export interface CodeCnp {
  code: string;
  titre: string;
}

/** Critère de recherche du radar (tous les champs sont facultatifs). */
export interface RechercheRadarRequete {
  lieu: string | null;
  pays: string | null;
  secteur: string | null;
  codeCnp: string | null;
}

/** Entreprise trouvée par le radar. */
export interface ResultatRadar {
  nom: string;
  nombreOffres: number;
  postes: string[];
  lieux: string[];
  sources: string[];
  derniereOffre: DateIso | null;
  urlOffre: string | null;
  favoriId: string | null;
  statut: StatutRadar | null;
  tendance: number | null;
}

export interface RechercheRadar {
  entreprises: ResultatRadar[];
  motsCles: string[];
  nombreOffres: number;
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
  siteCarrieres: string | null;
  statut: StatutRadar;
  contactNom: string | null;
  contactPoste: string | null;
  contactCourriel: string | null;
  contactLinkedIn: string | null;
  notes: string | null;
  offresActives: number | null;
  tendance: number | null;
  offresVuesLeUtc: DateHeureUtc | null;
  createdAtUtc: DateHeureUtc;
  updatedAtUtc: DateHeureUtc | null;
  /** Chronologie, la plus récente d'abord (absente d'un favori pas encore relu). */
  evenements?: EvenementRadar[];
  /** Prochaine étape prévue (« Relancer Julie ») et sa date. */
  prochaineAction?: string | null;
  prochaineActionLe?: DateIso | null;
}

/** Étape de la chronologie d'un favori. */
export interface EvenementRadar {
  id: string;
  etape: EtapeRadar;
  /** Détail facultatif (obligatoire pour une note) ; pour un changement de statut : « À contacter → Contactée ». */
  description: string | null;
  automatique: boolean;
  survenuLeUtc: DateHeureUtc;
}

export interface NoterEtapeRadarRequete {
  etape: EtapeRadar;
  description: string | null;
  survenuLeUtc: DateHeureUtc | null;
}

export interface ProchaineEtapeRadar {
  action: string | null;
  le: DateIso | null;
}

/** Relation LinkedIn qui travaille dans une entreprise. */
export interface ContactLinkedIn {
  nomComplet: string;
  poste: string | null;
  url: string | null;
  /** Entreprise telle qu'écrite sur LinkedIn (peut différer du nom de la carte : « Groupe CGI » pour « CGI »). */
  entreprise: string | null;
}

export interface ContactsEntreprise {
  nom: string;
  contacts: ContactLinkedIn[];
}

export interface ResumeContacts {
  nombre: number;
  importeLeUtc: DateHeureUtc | null;
}

export interface ImportContacts {
  nombreImportes: number;
  nombreIgnores: number;
}

export interface ContratPublic {
  fournisseur: string;
  acheteur: string | null;
  titre: string | null;
  montant: number | null;
  date: DateIso | null;
}

export interface SignalContrats {
  entreprises: { nom: string; contrats: ContratPublic[] }[];
  source: string | null;
  erreur: string | null;
  /** Signal désactivé par la configuration : aucun message à afficher. */
  desactive: boolean;
}

export interface CourrielSpontane {
  objet: string;
  corps: string;
  destinataire: string | null;
}

export interface AjouterFavoriRadarRequete {
  nom: string;
  ville: string | null;
  secteur: string | null;
  offresActives: number | null;
  criteres: string | null;
}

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
  relancesDues: CandidatureRecap[];
  etapesRadar: EtapeRadarRecap[];
  candidaturesAEnvoyer: CandidatureRecap[];
  offresAPostuler: OffreRecap[];
  nombreOffresAPostuler: number;
  scoreMin: number;
  estVide: boolean;
}

export interface CandidatureRecap {
  id: string;
  titre: string;
  entreprise: string;
  url: string | null;
  depuis: DateIso;
  jours: number;
}

export interface EtapeRadarRecap {
  favoriId: string;
  entreprise: string;
  action: string;
  le: DateIso;
  joursDeRetard: number;
}

export interface OffreRecap {
  id: string;
  titre: string;
  entreprise: string;
  lieu: string | null;
  score: number;
  url: string;
  modeTravail: ModeTravail | null;
  joursEnAttente: number;
}

export interface EnvoiRecapitulatif {
  envoye: boolean;
  raison: string | null;
  erreurs: string[];
  recapitulatif: Recapitulatif;
}
