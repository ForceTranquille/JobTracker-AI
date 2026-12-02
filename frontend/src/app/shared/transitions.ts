import { StatutCandidature } from '../core/models/enums';

/**
 * Transitions de statut autorisées — miroir de Candidature._transitionsAutorisees (domaine .NET).
 * Sert uniquement à proposer les bons choix dans l'interface : l'API reste l'arbitre (422 sinon).
 */
export const TRANSITIONS: Record<StatutCandidature, readonly StatutCandidature[]> = {
  Brouillon: ['Postulee', 'Abandonnee'],
  Postulee: ['Entrevue', 'Offre', 'Refusee', 'Abandonnee'],
  Entrevue: ['Entrevue', 'Offre', 'Refusee', 'Abandonnee'],
  Offre: ['Acceptee', 'Refusee', 'Abandonnee'],
  Acceptee: [],
  Refusee: [],
  Abandonnee: [],
};

/** Statuts finaux : une fois atteints, la candidature est terminée (plus de relance ni de changement). */
export const STATUTS_TERMINAUX: readonly StatutCandidature[] = ['Acceptee', 'Refusee', 'Abandonnee'];

/**
 * Statuts proposés comme destination (page de détail, menu « Déplacer vers… » du Kanban). Entrevue → Entrevue est permis par le domaine
 * (une entrevue de plus s'inscrit à l'historique) mais n'a pas sa place dans une liste de destinations.
 */
export function transitionsPossibles(statut: StatutCandidature): readonly StatutCandidature[] {
  return TRANSITIONS[statut].filter((s) => s !== statut);
}
