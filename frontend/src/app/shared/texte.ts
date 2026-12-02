/** Normalise un texte pour la recherche : minuscules, sans accents, espaces réduits. */
export function normaliser(texte: string): string {
  // NFD sépare chaque lettre de ses diacritiques (U+0300 à U+036F), qu'on retire ensuite.
  return texte
    .normalize('NFD')
    .replace(/[̀-ͯ]/g, '')
    .toLowerCase()
    .replace(/\s+/g, ' ')
    .trim();
}

/**
 * Vrai si chaque mot de la requête apparaît dans au moins un des champs.
 * Les champs sont réunis avant la recherche : un mot peut se trouver dans le titre, un autre dans
 * l'entreprise. Recherche par sous-chaîne (« dev » trouve « développeur ») ; une requête vide correspond à tout.
 */
export function correspond(requete: string, ...champs: (string | null | undefined)[]): boolean {
  const mots = normaliser(requete).split(' ').filter(Boolean);
  if (mots.length === 0) {
    return true;
  }
  const cible = normaliser(champs.filter(Boolean).join(' '));
  return mots.every((mot) => cible.includes(mot));
}

// Compteur partagé par tout le module : deux instances d'un même composant n'auront jamais le même id.
let compteur = 0;

/** Identifiant DOM unique (liaison label / aria-describedby). */
export function idUnique(prefixe: string): string {
  compteur += 1;
  return `${prefixe}-${compteur}`;
}

/** Accord simple : « 1 offre », « 3 offres ». */
export function pluriel(nombre: number, singulier: string, plurielForme = `${singulier}s`): string {
  return `${nombre} ${nombre > 1 ? plurielForme : singulier}`;
}

/** « de » ou « d’ » selon le mot qui suit : « d’Analyste QA », « de Développeur .NET », « d’hôpital ». */
export function de(mot: string): string {
  return /^[aeiouyhàâäéèêëîïôöùûü]/i.test(mot.trim()) ? `d’${mot.trim()}` : `de ${mot.trim()}`;
}

/**
 * Vrai si le texte cite le terme comme mot entier : « Java » ne trouve pas « JavaScript »,
 * « Go » ne trouve pas « Google », « C » ne trouve pas « chez » ; « C# », « C++ » et « .NET » restent reconnus.
 */
export function contientMot(texte: string, terme: string): boolean {
  const cle = normaliser(terme);
  if (!cle) return false;
  const motif = cle.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
  // Frontières maison plutôt que \b : « + », « # » et « . » font partie de termes comme « C++ » ou « .NET ».
  return new RegExp(`(^|[^a-z0-9+#.])${motif}(?![a-z0-9+#])`).test(normaliser(texte));
}
