import { ImportanceCompetence, ModeTravail, StatutCandidature, StatutSuggestion, TypeEmploi } from './enums';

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

/** Offre collectée automatiquement (Adzuna ou offres d'exemple), notée par rapport au profil. */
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
