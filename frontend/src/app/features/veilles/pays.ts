import { RegionPays } from '../../core/models/api.models';

/** Noms français des pays de recherche (mêmes codes que l'API, PaysRecherche). */
export const LIBELLES_PAYS: Readonly<Record<string, string>> = {
  ca: 'Canada',
  us: 'États-Unis',
  fr: 'France',
  be: 'Belgique',
  ch: 'Suisse',
  gb: 'Royaume-Uni',
  de: 'Allemagne',
  nl: 'Pays-Bas',
  es: 'Espagne',
  it: 'Italie',
  lu: 'Luxembourg',
  ma: 'Maroc',
  ae: 'Émirats arabes unis',
  sa: 'Arabie saoudite',
  qa: 'Qatar',
  kw: 'Koweït',
  bh: 'Bahreïn',
  om: 'Oman',
};

/** Noms français des régions qui regroupent les pays dans le sélecteur des veilles. */
export const LIBELLES_REGION: Readonly<Record<RegionPays, string>> = {
  AmeriqueDuNord: 'Amérique du Nord',
  Europe: 'Europe',
  Maghreb: 'Maghreb',
  Golfe: 'Golfe',
};

/** « Maroc » pour « ma » ; le code en majuscules s'il est inconnu. */
export function libellePays(code: string | null | undefined): string {
  // Une veille sans pays est cherchée au Canada, le pays par défaut de l'application.
  if (!code) {
    return 'Canada';
  }
  return LIBELLES_PAYS[code.toLowerCase()] ?? code.toUpperCase();
}

/** « Montréal, Laval » → ['Montréal', 'Laval'] : virgules ou points-virgules, sans doublon ni vide. */
export function analyserVilles(saisie: string): string[] {
  const vues = new Set<string>();
  const villes: string[] = [];
  for (const brute of saisie.split(/[,;\n]/)) {
    const ville = brute.trim();
    const cle = ville.toLocaleLowerCase('fr-CA');
    if (ville && !vues.has(cle)) {
      vues.add(cle);
      villes.push(ville);
    }
  }
  return villes;
}
