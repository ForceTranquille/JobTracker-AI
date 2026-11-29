import { SEUIL_INTERFACE, SEUIL_TEXTE, lireHex, luminance, rapportContraste } from './contraste';

describe('rapportContraste (WCAG 2.2)', () => {
  it('donne 21:1 entre le noir et le blanc, 1:1 entre deux couleurs identiques', () => {
    expect(rapportContraste('#000000', '#ffffff')).toBeCloseTo(21, 5);
    expect(rapportContraste('#4f46e5', '#4f46e5')).toBeCloseTo(1, 5);
  });

  it('est symétrique et accepte la notation courte', () => {
    expect(rapportContraste('#fff', '#767676')).toBeCloseTo(
      rapportContraste('#767676', '#ffffff'),
      10,
    );
  });

  it('retrouve les valeurs de référence connues', () => {
    // #767676 sur blanc : le gris le plus clair conforme AA (4,54:1).
    expect(rapportContraste('#767676', '#ffffff')).toBeCloseTo(4.54, 2);
    // Accent indigo de JobTracker sur blanc.
    expect(rapportContraste('#4f46e5', '#ffffff')).toBeGreaterThanOrEqual(SEUIL_TEXTE);
    expect(rapportContraste('#777777', '#ffffff')).toBeLessThan(SEUIL_TEXTE);
  });

  it('calcule la luminance relative sRGB', () => {
    expect(luminance(lireHex('#ffffff'))).toBeCloseTo(1, 5);
    expect(luminance(lireHex('#000000'))).toBe(0);
  });

  it('refuse une couleur invalide', () => {
    expect(() => lireHex('rouge')).toThrow();
  });

  it('expose les seuils AA', () => {
    expect(SEUIL_TEXTE).toBe(4.5);
    expect(SEUIL_INTERFACE).toBe(3);
  });
});
