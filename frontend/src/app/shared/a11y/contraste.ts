/**
 * Calcul du rapport de contraste WCAG 2.2 (critères 1.4.3 et 1.4.11).
 * Fichier sans dépendance : il est aussi importé par scripts/verifier-contrastes.ts (Node).
 */

/** Couleur sRGB, chaque canal de 0 à 255. */
export interface Rgb {
  r: number;
  g: number;
  b: number;
}

/** Lit une couleur « #rgb », « #rrggbb » (ou « #rrggbbaa », alpha ignoré). */
export function lireHex(hex: string): Rgb {
  const brut = hex.trim().replace(/^#/, '');
  // Forme courte « #rgb(a) » : chaque chiffre est doublé (« #0af » → « #00aaff »).
  const complet =
    brut.length === 3 || brut.length === 4
      ? brut
          .slice(0, 3)
          .split('')
          .map((c) => c + c)
          .join('')
      : brut.slice(0, 6);
  if (!/^[0-9a-f]{6}$/i.test(complet)) {
    throw new Error(`Couleur hexadécimale invalide : ${hex}`);
  }
  return {
    r: parseInt(complet.slice(0, 2), 16),
    g: parseInt(complet.slice(2, 4), 16),
    b: parseInt(complet.slice(4, 6), 16),
  };
}

/** Luminance relative (WCAG 2.x, sRGB). */
export function luminance({ r, g, b }: Rgb): number {
  // Linéarisation sRGB : on retire la correction gamma avant de pondérer les canaux.
  const canal = (valeur: number): number => {
    const c = valeur / 255;
    return c <= 0.04045 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4;
  };
  return 0.2126 * canal(r) + 0.7152 * canal(g) + 0.0722 * canal(b);
}

/** Rapport de contraste entre deux couleurs hexadécimales, de 1 à 21. */
export function rapportContraste(premier: string, second: string): number {
  const l1 = luminance(lireHex(premier));
  const l2 = luminance(lireHex(second));
  const [clair, fonce] = l1 >= l2 ? [l1, l2] : [l2, l1];
  return (clair + 0.05) / (fonce + 0.05);
}

/** Seuils AA : 4,5:1 pour le texte courant, 3:1 pour le grand texte et les composants d'interface. */
export const SEUIL_TEXTE = 4.5;
/** Grand texte (18 pt, ou 14 pt gras) et contours de composants : bordures de champ, anneau de focus, icônes. */
export const SEUIL_INTERFACE = 3;
