import { dateIsoDans, dateRelative, versDateIso } from './dates';

describe('dateRelative', () => {
  const maintenant = new Date('2026-11-28T15:00:00Z');
  const avant = (ms: number) => new Date(maintenant.getTime() - ms);

  it('formule les écarts courts à la manière de Linear', () => {
    expect(dateRelative(avant(20_000), maintenant)).toBe('à l’instant');
    expect(dateRelative(avant(5 * 60_000), maintenant)).toBe('il y a 5 min');
    expect(dateRelative(avant(3 * 3_600_000), maintenant)).toBe('il y a 3 h');
    expect(dateRelative(avant(30 * 3_600_000), maintenant)).toBe('hier');
    expect(dateRelative(avant(3 * 86_400_000), maintenant)).toBe('il y a 3 j');
  });

  it('affiche la date au-delà de 30 jours, avec l’année si elle diffère', () => {
    expect(dateRelative(new Date(2026, 8, 12), maintenant)).toMatch(/12 sept/);
    expect(dateRelative(new Date(2025, 8, 12), maintenant)).toMatch(/2025/);
  });

  it('accepte une chaîne ISO et ignore une date invalide', () => {
    expect(dateRelative('2026-11-28T14:00:00Z', maintenant)).toBe('il y a 1 h');
    expect(dateRelative('pas une date', maintenant)).toBe('');
  });
});

describe('dateIsoDans', () => {
  it('ajoute des jours sans décalage de fuseau', () => {
    expect(dateIsoDans(1, new Date(2026, 11, 31))).toBe('2027-01-01');
    expect(versDateIso(new Date(2026, 0, 5))).toBe('2026-01-05');
  });
});
