import { Candidature, OffreSuggeree } from '../../core/models/api.models';
import { StatutCandidature } from '../../core/models/enums';
import { SOURCE_MANUELLE, calculerIndicateurs, statistiquesParSource } from './indicateurs';

const TERMINAUX: StatutCandidature[] = ['Acceptee', 'Refusee', 'Abandonnee'];

function candidature(
  statut: StatutCandidature,
  score: number | null = null,
  relanceDue = false,
): Candidature {
  return {
    statut,
    estTerminee: TERMINAUX.includes(statut),
    relanceEstDue: relanceDue,
    score:
      score === null ? null : { valeur: score, pointsForts: [], manques: [], calculeLeUtc: '' },
  } as Candidature;
}

describe('calculerIndicateurs', () => {
  it('renvoie des valeurs nulles pour un nouvel utilisateur', () => {
    const ind = calculerIndicateurs([]);
    expect(ind.actives).toBe(0);
    expect(ind.scoreMoyen).toBeNull();
    expect(ind.tauxReponse).toBeNull();
  });

  it('calcule actives, entrevues, relances, score moyen et taux de réponse', () => {
    const ind = calculerIndicateurs([
      candidature('Brouillon', 30),
      candidature('Postulee', 70, true),
      candidature('Postulee'),
      candidature('Entrevue', 80),
      candidature('Offre'),
      candidature('Refusee', 41),
      candidature('Abandonnee'),
    ]);
    expect(ind.actives).toBe(5); // Brouillon, 2 × Postulée, Entrevue, Offre
    expect(ind.brouillons).toBe(1);
    expect(ind.entrevues).toBe(1);
    expect(ind.relancesDues).toBe(1);
    expect(ind.scoreMoyen).toBe(55); // (30 + 70 + 80 + 41) / 4 = 55,25
    // (Entrevue + Offre + Acceptée + Refusée) / non-brouillons = 3 / 6
    expect(ind.envoyees).toBe(6);
    expect(ind.tauxReponse).toBe(50);
    expect(ind.parStatut.Postulee).toBe(2);
  });
});

describe('statistiques par source', () => {
  const c = (id: string, statut: Candidature['statut'], dateCandidature: string | null = '2026-11-20') =>
    ({ id, statut, dateCandidature }) as Candidature;
  const s = (candidatureId: string, source: string) => ({ candidatureId, source }) as OffreSuggeree;

  it('compte les envois et les réponses par source, brouillons exclus', () => {
    const stats = statistiquesParSource(
      [c('a', 'Entrevue'), c('b', 'Postulee'), c('c', 'Refusee'), c('d', 'Brouillon'), c('e', 'Postulee')],
      [s('a', 'Adzuna'), s('b', 'Adzuna'), s('d', 'Jooble')],
    );
    expect(stats).toEqual([
      { source: 'Adzuna', envoyees: 2, reponses: 1, taux: 50 },
      { source: SOURCE_MANUELLE, envoyees: 2, reponses: 1, taux: 50 },
    ]);
  });
});

describe('statistiques par source : abandons', () => {
  it('ignore un brouillon abandonné sans date de candidature', () => {
    const stats = statistiquesParSource(
      [{ id: 'a', statut: 'Postulee', dateCandidature: '2026-11-20' } as Candidature, { id: 'b', statut: 'Abandonnee', dateCandidature: null } as Candidature],
      [],
    );
    expect(stats).toEqual([{ source: SOURCE_MANUELLE, envoyees: 1, reponses: 0, taux: 0 }]);
  });
});
