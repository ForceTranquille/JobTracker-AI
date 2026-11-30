import { initiales, teinteAvatar } from './avatar';

describe('avatar d’entreprise', () => {
  it('calcule des initiales lisibles', () => {
    expect(initiales('Banque Nationale')).toBe('BN');
    expect(initiales('Desjardins')).toBe('DE');
    expect(initiales('Hydro-Québec')).toBe('HQ');
    expect(initiales('  ')).toBe('?');
  });

  it('associe toujours la même teinte (1 à 8) au même nom, sans tenir compte de la casse', () => {
    const teinte = teinteAvatar('Coveo');
    expect(teinte).toBeGreaterThanOrEqual(1);
    expect(teinte).toBeLessThanOrEqual(8);
    expect(teinteAvatar('coveo ')).toBe(teinte);
  });
});
