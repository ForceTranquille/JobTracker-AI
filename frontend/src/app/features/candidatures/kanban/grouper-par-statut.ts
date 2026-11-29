import { STATUTS_CANDIDATURE, StatutCandidature } from '../../../core/models/enums';

/**
 * Regroupe des éléments par statut de candidature. Toutes les colonnes sont présentes (vides au besoin),
 * dans l'ordre du cycle de vie, et l'ordre d'origine est conservé dans chaque colonne.
 */
export function grouperParStatut<T extends { statut: StatutCandidature }>(
  elements: readonly T[],
): Record<StatutCandidature, T[]> {
  const groupes = Object.fromEntries(STATUTS_CANDIDATURE.map((statut) => [statut, [] as T[]])) as Record<
    StatutCandidature,
    T[]
  >;
  for (const element of elements) {
    groupes[element.statut]?.push(element);
  }
  return groupes;
}
