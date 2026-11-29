import { StatutCandidature } from '../../../core/models/enums';
import { grouperParStatut } from './grouper-par-statut';

describe('grouperParStatut', () => {
  const element = (id: string, statut: StatutCandidature) => ({ id, statut });

  it('crée une colonne pour chaque statut, dans l’ordre du cycle de vie, même vide', () => {
    const groupes = grouperParStatut([]);
    expect(Object.keys(groupes)).toEqual([
      'Brouillon',
      'Postulee',
      'Entrevue',
      'Offre',
      'Acceptee',
      'Refusee',
      'Abandonnee',
    ]);
    expect(Object.values(groupes).every((colonne) => colonne.length === 0)).toBe(true);
  });

  it('range chaque candidature dans la colonne de son statut en conservant l’ordre', () => {
    const groupes = grouperParStatut([
      element('a', 'Postulee'),
      element('b', 'Brouillon'),
      element('c', 'Postulee'),
      element('d', 'Refusee'),
    ]);
    expect(groupes.Postulee.map((e) => e.id)).toEqual(['a', 'c']);
    expect(groupes.Brouillon.map((e) => e.id)).toEqual(['b']);
    expect(groupes.Refusee.map((e) => e.id)).toEqual(['d']);
    expect(groupes.Entrevue).toEqual([]);
  });
});
