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

describe('courriel de relance : cas limites', () => {
  it('élide « de » devant une voyelle et reste neutre', () => {
    const c = redigerCourrielRelance({ poste: 'Analyste QA', entreprise: null, nomComplet: null, statut: 'Postulee', dateCandidature: null });
    expect(c.corps).toContain('pour le poste d’Analyste QA.');
    expect(c.corps).not.toContain('heureux');
  });

  it('se passe du titre et de la date', () => {
    const c = redigerCourrielRelance({ poste: null, entreprise: null, nomComplet: null, statut: 'Offre', dateCandidature: null });
    expect(c.objet).toBe('Votre offre d’emploi');
    expect(c.corps).toContain('concernant ce poste.');
    expect(c.corps).not.toContain('null');
  });
});
