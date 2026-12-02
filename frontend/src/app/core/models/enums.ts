/**
 * Énumérations de l'API. Les valeurs sont les noms C# exacts (JsonStringEnumConverter côté serveur).
 */
/**
 * Statuts d'une candidature, dans l'ordre des colonnes du Kanban. Acceptée, Refusée et Abandonnée
 * sont finaux ; les transitions permises sont validées par l'API (422 sinon).
 */
export const STATUTS_CANDIDATURE = [
  'Brouillon',
  'Postulee',
  'Entrevue',
  'Offre',
  'Acceptee',
  'Refusee',
  'Abandonnee',
] as const;
/** Statut d'une candidature (nom C# sans accent ; libellé affiché dans shared/libelles.ts). */
export type StatutCandidature = (typeof STATUTS_CANDIDATURE)[number];

/** Types d'emploi proposés dans les formulaires d'offre. */
export const TYPES_EMPLOI = ['TempsPlein', 'TempsPartiel', 'Contrat', 'Stage'] as const;
/** Type d'emploi d'une offre. */
export type TypeEmploi = (typeof TYPES_EMPLOI)[number];

/** Modes de travail ; une offre suggérée peut n'en avoir aucun (non précisé dans l'annonce). */
export const MODES_TRAVAIL = ['Presentiel', 'Hybride', 'Teletravail'] as const;
/** Mode de travail d'une offre. */
export type ModeTravail = (typeof MODES_TRAVAIL)[number];

/** Importance d'une compétence requise : les obligatoires pèsent 0,60 du score, les souhaitées 0,25 et l'expérience 0,15 (poids redistribués si une catégorie est vide). */
export const IMPORTANCES_COMPETENCE = ['Obligatoire', 'Souhaitee'] as const;
/** Importance d'une compétence demandée par une offre. */
export type ImportanceCompetence = (typeof IMPORTANCES_COMPETENCE)[number];

/** Statuts d'une offre suggérée : à trier, écartée, ou transformée en candidature. */
export const STATUTS_SUGGESTION = ['Nouvelle', 'Ignoree', 'Ajoutee'] as const;
/** Statut d'une offre suggérée. */
export type StatutSuggestion = (typeof STATUTS_SUGGESTION)[number];

/** Statuts d'une entreprise sous le radar : les quatre premiers suivent la démarche, « PasPourMoi » l'écarte. */
export const STATUTS_RADAR = ['AContacter', 'Contactee', 'CandidatureEnvoyee', 'EnDiscussion', 'PasPourMoi'] as const;
/** Statut d'une entreprise sous le radar. */
export type StatutRadar = (typeof STATUTS_RADAR)[number];

/** Étapes que l'utilisateur peut noter, dans l'ordre du sélecteur ; « ChangementStatut » est ajouté par l'API. */
export const ETAPES_RADAR = [
  'LettreEnvoyee',
  'CvEnvoye',
  'CourrielEnvoye',
  'Appel',
  'Relance',
  'ReponseRecue',
  'Entretien',
  'OffreRecue',
  'Refus',
  'Note',
] as const;
/** Étape d'un parcours radar, y compris le changement de statut que seule l'API peut créer. */
export type EtapeRadar = (typeof ETAPES_RADAR)[number] | 'ChangementStatut';
