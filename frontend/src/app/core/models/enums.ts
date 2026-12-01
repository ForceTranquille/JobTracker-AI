/**
 * Énumérations de l'API. Les valeurs sont les noms C# exacts (JsonStringEnumConverter côté serveur).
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
export type StatutCandidature = (typeof STATUTS_CANDIDATURE)[number];

export const TYPES_EMPLOI = ['TempsPlein', 'TempsPartiel', 'Contrat', 'Stage'] as const;
export type TypeEmploi = (typeof TYPES_EMPLOI)[number];

export const MODES_TRAVAIL = ['Presentiel', 'Hybride', 'Teletravail'] as const;
export type ModeTravail = (typeof MODES_TRAVAIL)[number];

export const IMPORTANCES_COMPETENCE = ['Obligatoire', 'Souhaitee'] as const;
export type ImportanceCompetence = (typeof IMPORTANCES_COMPETENCE)[number];

export const STATUTS_SUGGESTION = ['Nouvelle', 'Ignoree', 'Ajoutee'] as const;
export type StatutSuggestion = (typeof STATUTS_SUGGESTION)[number];

export const STATUTS_RADAR = ['AContacter', 'Contactee', 'CandidatureEnvoyee', 'EnDiscussion', 'PasPourMoi'] as const;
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
export type EtapeRadar = (typeof ETAPES_RADAR)[number] | 'ChangementStatut';
