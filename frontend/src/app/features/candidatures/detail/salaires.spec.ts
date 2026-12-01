import { estimerSalaire, formaterFourchette, motsCles, repereMarche } from './salaires';

const cad = (minimum: number | null, maximum: number | null) => ({ minimum, maximum, devise: 'CAD' });

describe('salaires', () => {
  const offres = [
    { titre: 'Développeur .NET senior', salaire: cad(90000, 110000) },
    { titre: 'Développeur C# / .NET', salaire: cad(80000, 100000) },
    { titre: 'Analyste-programmeur .NET', salaire: cad(70000, 90000) },
    { titre: 'Développeur .NET', salaire: cad(null, 120000) },
    { titre: 'Designer graphique', salaire: cad(50000, 60000) },
    { titre: 'Développeur .NET', salaire: cad(35, 45) },
  ];

  it('garde les mots significatifs du titre', () => {
    expect([...motsCles('Développeur Full Stack C# / Angular')]).toEqual(['full', 'csharp', 'angular']);
  });

  it('calcule le repère du marché sur les offres semblables seulement', () => {
    const marche = repereMarche('Développeur .NET Core', 'CAD', offres);
    expect(marche).toEqual({ nombre: 4, bas: 88000, median: 95000, haut: 105000 });
  });

  it('ne donne pas de repère sous trois offres', () => {
    expect(repereMarche('Développeur Angular', 'CAD', offres)).toBeNull();
  });

  it('vise le haut quand la correspondance est bonne', () => {
    const e = estimerSalaire('Développeur .NET', cad(85000, 100000), offres, 85);
    expect(e.aDemander).toBe(105000);
  });

  it('vise le milieu quand la correspondance est moyenne', () => {
    const e = estimerSalaire('Développeur .NET', cad(85000, 100000), offres, 55);
    expect(e.aDemander).toBe(95000);
  });

  it('explique l’absence de données', () => {
    const e = estimerSalaire('Développeur Rust', null, offres, 80);
    expect(e.aDemander).toBeNull();
    expect(e.explication).toContain('Pas encore assez de données');
  });

  it('formate une fourchette', () => {
    expect(formaterFourchette(cad(85000, 100000)).replace(/\s/g, ' ')).toBe('85 000 $ à 100 000 $');
  });
});
