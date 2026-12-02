/** Niveau d'un score de correspondance (0 à 100) : ≥ 70 élevé, 40 à 69 moyen, < 40 faible. */
export type NiveauScore = 'eleve' | 'moyen' | 'faible';

/**
 * Classe un score dans sa plage (pastille, anneau, panneau de score). plageScoreCarte du Kanban
 * reprend les mêmes seuils : les modifier aux deux endroits.
 */
export function niveauScore(valeur: number): NiveauScore {
  return valeur >= 70 ? 'eleve' : valeur >= 40 ? 'moyen' : 'faible';
}

/** Libellés des niveaux, lus par les lecteurs d'écran à la place de la couleur. */
export const LIBELLES_NIVEAU: Record<NiveauScore, string> = {
  eleve: 'Correspondance élevée',
  moyen: 'Correspondance moyenne',
  faible: 'Correspondance faible',
};
