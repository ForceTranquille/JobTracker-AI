import { libelleContacts, libelleContrat, lienCarrieres, lienRecruteur, lienRelations, lienRh, libelleOffres, tendance } from './liens-radar';

describe('liens du radar', () => {
  it('cherche le recruteur et les RH de l’entreprise sur LinkedIn', () => {
    expect(lienRecruteur(' Desjardins ')).toBe(
      'https://www.linkedin.com/search/results/people/?keywords=recruteur%20Desjardins',
    );
    expect(lienRh('Banque Nationale & Cie')).toBe(
      'https://www.linkedin.com/search/results/people/?keywords=ressources%20humaines%20Banque%20Nationale%20%26%20Cie',
    );
  });

  it('utilise la page carrières notée, sinon une recherche web', () => {
    expect(lienCarrieres('CGI', 'https://www.cgi.com/fr/carrieres')).toBe('https://www.cgi.com/fr/carrieres');
    expect(lienCarrieres('CGI', 'javascript:alert(1)')).toContain('duckduckgo.com/?q=CGI%20carri%C3%A8res');
    expect(lienCarrieres('CGI')).toContain('duckduckgo.com');
  });

  it('accorde le nombre d’offres', () => {
    expect(libelleOffres(0)).toBe('Aucune offre active');
    expect(libelleOffres(1)).toBe('1 offre active');
    expect(libelleOffres(7)).toBe('7 offres actives');
    expect(libelleOffres(null)).toBe('Offres non vérifiées');
  });

  it('décrit la tendance des offres', () => {
    expect(tendance(3)).toEqual({ court: '+3', texte: '3 offres de plus depuis la dernière recherche', ton: 'hausse' });
    expect(tendance(-1)).toEqual({ court: '-1', texte: '1 offre de moins depuis la dernière recherche', ton: 'baisse' });
    expect(tendance(0)?.court).toBe('Stable');
    expect(tendance(null)).toBeNull();
  });
});

describe('signaux du radar', () => {
  const contact = (nomComplet: string, entreprise: string | null = null) => ({ nomComplet, poste: null, url: null, entreprise });

  it('résume les relations connues', () => {
    expect(libelleContacts([])).toBeNull();
    expect(libelleContacts([contact('Julie Roy')])).toBe('Vous connaissez Julie Roy');
    expect(libelleContacts([contact('Julie Roy'), contact('Marc Tremblay')])).toBe('Vous connaissez Julie Roy et Marc Tremblay');
    expect(libelleContacts([contact('A'), contact('B'), contact('C'), contact('D')])).toBe('Vous connaissez A, B et 2 autres');
  });

  it('cherche sur LinkedIn ses relations directes liées à l’entreprise', () => {
    expect(lienRelations(' Banque Nationale ')).toBe(
      'https://www.linkedin.com/search/results/people/?keywords=Banque%20Nationale&network=%5B%22F%22%5D',
    );
  });

  it('décrit un contrat public', () => {
    const texte = libelleContrat({ fournisseur: 'CGI', acheteur: 'Hydro-Québec', titre: 'x', montant: 450000, date: '2026-11-20' });
    expect(texte).toMatch(/^Contrat public de 450\s000\s\$ avec Hydro-Québec, le 20 nov\.?$/);
    expect(libelleContrat({ fournisseur: 'CGI', acheteur: null, titre: null, montant: null, date: null })).toBe('Contrat public');
  });

  it('précise le nom trouvé quand il s’écrit autrement que celui de la carte', () => {
    expect(libelleContacts([contact('Julie Roy', 'Groupe CGI')], 'CGI')).toBe('Vous connaissez Julie Roy (chez Groupe CGI)');
    expect(libelleContacts([contact('Julie Roy', 'cgi')], 'CGI')).toBe('Vous connaissez Julie Roy');
    const contrat = { fournisseur: 'CGI inc.', acheteur: null, titre: null, montant: null, date: null };
    expect(libelleContrat(contrat, 'CGI')).toBe('Contrat public (attribué à CGI inc.)');
    expect(libelleContrat({ ...contrat, fournisseur: 'Québecor' }, 'Quebecor')).toBe('Contrat public');
  });
});
