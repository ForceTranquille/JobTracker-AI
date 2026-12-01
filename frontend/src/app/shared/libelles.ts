import { ImportanceCompetence, ModeTravail, StatutCandidature, StatutRadar, TypeEmploi } from '../core/models/enums';

export const LIBELLES_STATUT: Record<StatutCandidature, string> = {
  Brouillon: 'Brouillon',
  Postulee: 'Postulée',
  Entrevue: 'Entrevue',
  Offre: 'Offre reçue',
  Acceptee: 'Acceptée',
  Refusee: 'Refusée',
  Abandonnee: 'Abandonnée',
};

export const LIBELLES_TYPE_EMPLOI: Record<TypeEmploi, string> = {
  TempsPlein: 'Temps plein',
  TempsPartiel: 'Temps partiel',
  Contrat: 'Contrat',
  Stage: 'Stage',
};

export const LIBELLES_MODE_TRAVAIL: Record<ModeTravail, string> = {
  Presentiel: 'Présentiel',
  Hybride: 'Hybride',
  Teletravail: 'Télétravail',
};

export const LIBELLES_IMPORTANCE: Record<ImportanceCompetence, string> = {
  Obligatoire: 'Obligatoire',
  Souhaitee: 'Souhaitée',
};

export const LIBELLES_STATUT_RADAR: Record<StatutRadar, string> = {
  AContacter: 'À contacter',
  Contactee: 'Contactée',
  CandidatureEnvoyee: 'Candidature envoyée',
  EnDiscussion: 'En discussion',
  PasPourMoi: 'Pas pour moi',
};
