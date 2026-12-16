import { offreSuggereeTest } from './donnees-test';
import {
  filtrerParScore,
  libelleNavigation,
  libelleSalaire,
  manquesPrincipaux,
  messageCollecte,
  offresVisibles,
  pointsFortsPrincipaux,
  trierOffres,
} from './offres-suggerees';

const score = (valeur: number) => ({ valeur, pointsForts: [], manques: [], calculeLeUtc: '2026-11-29T12:00:00Z' });

describe('Offres suggérées : tri, filtre et libellés', () => {
  const sansScore = offreSuggereeTest('a', { score: null, datePublication: '2026-11-29' });
  const moyenAncien = offreSuggereeTest('b', { score: score(60), datePublication: '2026-11-20' });
  const eleve = offreSuggereeTest('c', { score: score(85), datePublication: '2026-11-01' });
  const moyenRecent = offreSuggereeTest('d', { score: score(60), datePublication: '2026-11-28' });
  const sansDate = offreSuggereeTest('e', { score: score(60), datePublication: null, collecteeLeUtc: '2026-11-29T07:00:00Z' });

  it('trie par score décroissant, sans score en dernier, puis par date décroissante', () => {
    const tries = trierOffres([sansScore, moyenAncien, eleve, moyenRecent, sansDate]);
    expect(tries.map((o) => o.id)).toEqual(['c', 'e', 'd', 'b', 'a']);
  });

  it('ne modifie pas le tableau reçu', () => {
    const offres = [sansScore, eleve];
    trierOffres(offres);
    expect(offres.map((o) => o.id)).toEqual(['a', 'c']);
  });

  it('filtre par score minimal en excluant les offres sans score', () => {
    expect(filtrerParScore([sansScore, moyenAncien, eleve], null)).toHaveLength(3);
    expect(filtrerParScore([sansScore, moyenAncien, eleve], 60).map((o) => o.id)).toEqual(['b', 'c']);
    expect(filtrerParScore([sansScore, moyenAncien, eleve], 70).map((o) => o.id)).toEqual(['c']);
    expect(offresVisibles([moyenAncien, eleve, sansScore], 50).map((o) => o.id)).toEqual(['c', 'b']);
  });

  it('extrait au plus 3 manques et 3 points forts, nettoyés et sans doublon', () => {
    const offre = offreSuggereeTest('x', {
      score: {
        valeur: 55,
        pointsForts: ['C# (obligatoire)', 'c# (souhaitée)', '.NET (obligatoire)', 'SQL Server', 'Angular'],
        manques: ['Kafka (obligatoire)', 'Azure DevOps : peu d’expérience', 'Docker', 'AWS', 'Java'],
        calculeLeUtc: '2026-11-29T12:00:00Z',
      },
    });
    expect(manquesPrincipaux(offre)).toEqual({ visibles: ['Kafka', 'Azure DevOps', 'Docker'], reste: 2 });
    expect(pointsFortsPrincipaux(offre)).toEqual(['C#', '.NET', 'SQL Server']);
    expect(manquesPrincipaux(sansScore)).toEqual({ visibles: [], reste: 0 });
    expect(pointsFortsPrincipaux(sansScore)).toEqual([]);
  });

  it('formate le salaire en dollars canadiens', () => {
    const espaces = (texte: string | null) => texte?.replace(/\s/g, ' ');
    expect(espaces(libelleSalaire({ minimum: 85000, maximum: 105000, devise: 'CAD' }))).toBe('85 000 $ à 105 000 $');
    expect(espaces(libelleSalaire({ minimum: 85000, maximum: null, devise: 'CAD' }))).toBe('À partir de 85 000 $');
    expect(espaces(libelleSalaire({ minimum: null, maximum: 90000, devise: 'CAD' }))).toBe('Jusqu’à 90 000 $');
    expect(libelleSalaire(null)).toBeNull();
  });

  it('résume la collecte et nomme le lien de navigation', () => {
    expect(messageCollecte({ fournisseur: 'Adzuna', recherches: 36, trouvees: 12, nouvelles: 5, analysees: 5, erreurs: [] })).toBe(
      '12 offres trouvées, 5 nouvelles',
    );
    expect(messageCollecte({ fournisseur: 'Adzuna', recherches: 36, trouvees: 1, nouvelles: 1, analysees: 1, erreurs: [] })).toBe(
      '1 offre trouvée, 1 nouvelle',
    );
    expect(messageCollecte({ fournisseur: 'Adzuna', recherches: 36, trouvees: 8, nouvelles: 0, analysees: 0, erreurs: [] })).toBe(
      '8 offres trouvées, aucune nouvelle',
    );
    expect(
      messageCollecte({ fournisseur: 'Adzuna + Jooble', recherches: 72, trouvees: 20, nouvelles: 5, analysees: 5, erreurs: [], doublons: 3 }),
    ).toBe('20 offres trouvées, 5 nouvelles, 3 doublons d’une autre source écartés');
    expect(
      messageCollecte({ fournisseur: 'Adzuna + Jooble', recherches: 72, trouvees: 2, nouvelles: 1, analysees: 1, erreurs: [], doublons: 1 }),
    ).toBe('2 offres trouvées, 1 nouvelle, 1 doublon d’une autre source écarté');
    expect(libelleNavigation(12)).toBe('Offres suggérées, 12 nouvelles');
    expect(libelleNavigation(0)).toBe('Offres suggérées');
    expect(libelleNavigation(null)).toBe('Offres suggérées');
  });
});
