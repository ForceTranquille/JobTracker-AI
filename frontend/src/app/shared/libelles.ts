import {
  ImportanceCompetence,
  ManqueDossierDiplome,
  ModeTravail,
  NiveauScolaire,
  StatutCandidature,
  StatutRadar,
  TypeEmploi,
  TypePieceDiplome,
  VerdictAdmissibilite,
} from '../core/models/enums';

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

/** Libellés courts des niveaux scolaires (badges). */
export const LIBELLES_NIVEAU_SCOLAIRE: Record<NiveauScolaire, string> = {
  Secondaire: 'DES',
  Aec: 'AEC',
  Dec: 'DEC',
  CertificatUniversitaire: 'Certificat',
  Baccalaureat: 'Baccalauréat',
  Maitrise: 'Maîtrise',
  Doctorat: 'Doctorat',
};

/** Libellés complets des niveaux scolaires (listes déroulantes). */
export const LIBELLES_NIVEAU_SCOLAIRE_COMPLET: Record<NiveauScolaire, string> = {
  Secondaire: 'Secondaire (DES)',
  Aec: 'Attestation d’études collégiales (AEC)',
  Dec: 'Diplôme d’études collégiales (DEC)',
  CertificatUniversitaire: 'Certificat universitaire',
  Baccalaureat: 'Baccalauréat',
  Maitrise: 'Maîtrise ou DESS',
  Doctorat: 'Doctorat',
};

/** Libellés des pièces jointes à un diplôme. */
export const LIBELLES_TYPE_PIECE: Record<TypePieceDiplome, string> = {
  Diplome: 'Diplôme',
  Equivalence: 'Équivalence',
  ReleveNotes: 'Relevé de notes',
  Autre: 'Autre document',
};

/** Ce qui manque au dossier d'un diplôme, tel qu'affiché sur la pastille. */
export const LIBELLES_MANQUE_DIPLOME: Record<ManqueDossierDiplome, string> = {
  PieceDiplome: 'Copie du diplôme manquante',
  Equivalence: 'Équivalence manquante',
  NiveauEquivalence: 'Repère québécois à saisir',
  ReleveNotes: 'Relevé de notes manquant',
};

/** Libellés du verdict d'admissibilité. */
export const LIBELLES_VERDICT: Record<VerdictAdmissibilite, string> = {
  Admissible: 'Admissible',
  AVerifier: 'À vérifier',
  NonAdmissible: 'Non admissible',
};
