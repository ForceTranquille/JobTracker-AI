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

  it('calcule le repère du marché sur les offres semblables seulement (designer exclu)', () => {
    const marche = repereMarche('Développeur .NET Core', 'CAD', offres);
    // Le taux horaire (35 à 45 $) compte maintenant, converti à l'année (83 200 $).
    expect(marche).toMatchObject({ nombre: 5, bas: 83000, median: 90000, haut: 100000 });
  });

  it('ne donne pas de repère sous trois offres', () => {
    expect(repereMarche('Développeur Angular', 'CAD', offres)).toBeNull();
  });

  it('vise le haut quand la correspondance est bonne', () => {
    const e = estimerSalaire('Développeur .NET', cad(85000, 100000), offres, 85);
    expect(e.aDemander).toBe(100000);
  });

  it('vise le milieu quand la correspondance est moyenne', () => {
    const e = estimerSalaire('Développeur .NET', cad(85000, 100000), offres, 55);
    expect(e.aDemander).toBe(93000);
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

describe('salaires : périodes', () => {
  it('convertit un taux horaire à l’année au lieu de demander 0', () => {
    const e = estimerSalaire('Développeur Rust', cad(45, 55), [], 85);
    expect(e.periodeAnnonce).toBe('horaire');
    expect(e.aDemander).toBe(114000);
    expect(e.explication).toContain('Taux horaire annoncé');
    expect(formaterFourchette(cad(45, 55)).replace(/\s/g, ' ')).toBe('45 $ à 55 $ / h');
  });

  it('convertit un salaire mensuel', () => {
    const e = estimerSalaire('Développeur .NET', { minimum: 15000, maximum: 20000, devise: 'MAD' }, [], 85);
    expect(e.periodeAnnonce).toBe('mensuel');
    expect(e.aDemander).toBe(240000);
  });

  it('liste les offres comparées', () => {
    const marche = repereMarche('Développeur .NET', 'CAD', [
      { titre: 'Développeur .NET A', salaire: cad(90000, 110000) },
      { titre: 'Développeur .NET B', salaire: cad(45, 55) },
      { titre: 'Développeur .NET C', salaire: cad(80000, 80000) },
    ]);
    expect(marche?.offres.map((o) => o.annuel)).toEqual([104000, 100000, 80000]);
  });
});
