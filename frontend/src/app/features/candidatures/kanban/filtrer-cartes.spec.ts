import { Candidature } from '../../../core/models/api.models';
import { StatutCandidature } from '../../../core/models/enums';
import { CarteTableau } from './carte-tableau';
import { FILTRES_VIDES, filtrerCartes, filtresActifs } from './filtrer-cartes';
import { grouperParStatut } from './grouper-par-statut';

function carte(
  id: string,
  statut: StatutCandidature,
  titre: string,
  entreprise: string,
  score: number | null,
  relanceDue = false,
): CarteTableau {
  const candidature = {
    id,
    statut,
    score:
      score === null
        ? null
        : { valeur: score, pointsForts: [], manques: [], calculeLeUtc: '2026-11-01T00:00:00Z' },
    relanceEstDue: relanceDue,
  } as Candidature;
  return {
    statut,
    candidature,
    titreOffre: titre,
    nomEntreprise: entreprise,
    activiteLe: '2026-11-01T00:00:00Z',
  };
}

describe('filtrerCartes', () => {
  const cartes = [
    carte('a', 'Postulee', 'Développeur .NET', 'Desjardins', 82, true),
    carte('b', 'Entrevue', 'Analyste-programmeur', 'Banque Nationale', 55),
    carte('c', 'Brouillon', 'Développeur Angular', 'Hydro-Québec', null),
    carte('d', 'Postulee', 'Développeur Java', 'Coveo', 35, true),
  ];

  it('ne filtre rien sans critère', () => {
    expect(filtrerCartes(cartes, FILTRES_VIDES).map((c) => c.candidature.id)).toEqual([
      'a',
      'b',
      'c',
      'd',
    ]);
    expect(filtresActifs(FILTRES_VIDES)).toBe(false);
  });

  it('cherche dans le titre et l’entreprise, sans accents ni casse', () => {
    const resultat = filtrerCartes(cartes, { ...FILTRES_VIDES, recherche: 'hydro quebec' });
    expect(resultat.map((c) => c.candidature.id)).toEqual(['c']);
    expect(filtrerCartes(cartes, { ...FILTRES_VIDES, recherche: 'DÉVELOPPEUR' })).toHaveLength(3);
  });

  it('applique le score minimal (inclus) et exclut les candidatures sans score', () => {
    expect(
      filtrerCartes(cartes, { ...FILTRES_VIDES, scoreMinimum: 55 }).map((c) => c.candidature.id),
    ).toEqual(['a', 'b']);
  });

  it('combine relance due et recherche', () => {
    const filtres = { recherche: 'développeur', scoreMinimum: null, relanceDue: true };
    expect(filtresActifs(filtres)).toBe(true);
    expect(filtrerCartes(cartes, filtres).map((c) => c.candidature.id)).toEqual(['a', 'd']);
  });

  it('se combine avec le regroupement par statut des colonnes', () => {
    const colonnes = grouperParStatut(
      filtrerCartes(cartes, { ...FILTRES_VIDES, relanceDue: true }),
    );
    expect(colonnes.Postulee.map((c) => c.candidature.id)).toEqual(['a', 'd']);
    expect(colonnes.Entrevue).toEqual([]);
  });
});
