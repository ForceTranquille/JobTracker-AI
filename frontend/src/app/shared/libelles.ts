import { ImportanceCompetence, ModeTravail, StatutCandidature, StatutRadar, TypeEmploi } from '../core/models/enums';

// Libellés français des énumérations de l'API. Typées Record<…> : ajouter une valeur à une
// énumération sans son libellé fait échouer la compilation.

/** Libellés des statuts de candidature (« Offre » devient « Offre reçue » pour lever l'ambiguïté avec une offre d'emploi). */
export const LIBELLES_STATUT: Record<StatutCandidature, string> = {
  Brouillon: 'Brouillon',
  Postulee: 'Postulée',
  Entrevue: 'Entrevue',
  Offre: 'Offre reçue',
  Acceptee: 'Acceptée',
  Refusee: 'Refusée',
  Abandonnee: 'Abandonnée',
};

/** Libellés des types d'emploi. */
export const LIBELLES_TYPE_EMPLOI: Record<TypeEmploi, string> = {
  TempsPlein: 'Temps plein',
  TempsPartiel: 'Temps partiel',
  Contrat: 'Contrat',
  Stage: 'Stage',
};

/** Libellés des modes de travail. */
export const LIBELLES_MODE_TRAVAIL: Record<ModeTravail, string> = {
  Presentiel: 'Présentiel',
  Hybride: 'Hybride',
  Teletravail: 'Télétravail',
};

/** Libellés de l'importance d'une compétence requise. */
export const LIBELLES_IMPORTANCE: Record<ImportanceCompetence, string> = {
  Obligatoire: 'Obligatoire',
  Souhaitee: 'Souhaitée',
};

/** Libellés des statuts d'une entreprise sous le radar. */
export const LIBELLES_STATUT_RADAR: Record<StatutRadar, string> = {
  AContacter: 'À contacter',
  Contactee: 'Contactée',
  CandidatureEnvoyee: 'Candidature envoyée',
  EnDiscussion: 'En discussion',
  PasPourMoi: 'Pas pour moi',
};
