import { lienMailto, redigerCourrielRelance } from './courriel-relance';

describe('courriel de relance', () => {
  const base = { poste: 'Développeur .NET', entreprise: 'CGI', nomComplet: 'Rabi Marhoum', dateCandidature: '2026-11-20' };

  it('relance une candidature envoyée', () => {
    const c = redigerCourrielRelance({ ...base, statut: 'Postulee' });
    expect(c.objet).toBe('Suivi de ma candidature – Développeur .NET');
    expect(c.corps).toContain('chez CGI le 20 novembre');
    expect(c.corps.endsWith('Rabi Marhoum')).toBe(true);
  });

  it('fait le suivi d’une entrevue', () => {
    expect(redigerCourrielRelance({ ...base, statut: 'Entrevue' }).objet).toBe('Suivi de notre entrevue – Développeur .NET');
  });

  it('encode le lien mailto', () => {
    expect(lienMailto({ objet: 'A & B', corps: 'x y' })).toBe('mailto:?subject=A%20%26%20B&body=x%20y');
  });
});
