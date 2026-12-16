import { CollecteResultat, OffreSuggeree, Salaire } from '../../core/models/api.models';
import { ModeTravail, StatutSuggestion } from '../../core/models/enums';
import { pluriel } from '../../shared/texte';
import { Etiquettes, extraireEtiquettes, nettoyerManque } from '../candidatures/kanban/organisation-tableau';

/** Seuils proposés dans le filtre « Score minimal ». */
export const SEUILS_SCORE = [50, 70, 85] as const;

/** Libellés des onglets (statuts) de la page. */
export const LIBELLES_ONGLET: Record<StatutSuggestion, string> = {
  Nouvelle: 'Nouvelles',
  Ignoree: 'Ignorées',
  Ajoutee: 'Ajoutées',
};

/**
 * Ordre d'affichage (le même que l'API) : score décroissant, offres sans score en dernier, puis date de
 * publication (à défaut, de collecte) décroissante.
 */
export function trierOffres(offres: readonly OffreSuggeree[]): OffreSuggeree[] {
  const date = (o: OffreSuggeree) => o.datePublication ?? o.collecteeLeUtc.slice(0, 10);
  return [...offres].sort(
    (a, b) =>
      (b.score?.valeur ?? -1) - (a.score?.valeur ?? -1) ||
      date(b).localeCompare(date(a)) ||
      b.collecteeLeUtc.localeCompare(a.collecteeLeUtc) ||
      a.titre.localeCompare(b.titre, 'fr-CA'),
  );
}

/** Offres dont le score atteint le seuil (sans seuil : toutes ; sans score : exclues dès qu'il y a un seuil). */
export function filtrerParScore(offres: readonly OffreSuggeree[], scoreMin: number | null): OffreSuggeree[] {
  return scoreMin == null ? [...offres] : offres.filter((o) => (o.score?.valeur ?? -1) >= scoreMin);
}

/** Valeur du filtre « Mode de travail » pour les offres qui ne le précisent pas. */
export const MODE_NON_PRECISE = 'NonPrecise';
/** Choix du filtre « Mode de travail » : un mode connu, ou les offres qui n'en précisent aucun. */
export type FiltreMode = ModeTravail | typeof MODE_NON_PRECISE;

/** Compétences toujours proposées dans le filtre, même si aucune offre chargée ne les mentionne encore. */
export const COMPETENCES_COURANTES = ['C#', '.NET', 'Angular', 'Java', 'Python', 'TypeScript', 'React', 'SQL'] as const;

/** Filtres de la page (tous facultatifs ; null = pas de filtre). */
export interface FiltresOffres {
  scoreMin: number | null;
  competence: string | null;
  mode: FiltreMode | null;
  pays: string | null;
  veille: string | null;
  /** Seulement les offres des entreprises suivies. */
  suiviesSeulement: boolean;
}

/** Aucun filtre : état initial de la page et cible de « Effacer les filtres ». */
export const FILTRES_VIDES: FiltresOffres = {
  scoreMin: null,
  competence: null,
  mode: null,
  pays: null,
  veille: null,
  suiviesSeulement: false,
};

/** Nombre de filtres actifs (pour « Effacer les filtres »). */
export function nombreFiltresActifs(f: FiltresOffres): number {
  return [f.scoreMin, f.competence, f.mode, f.pays, f.veille].filter((v) => v != null).length + (f.suiviesSeulement ? 1 : 0);
}

// « + » et « # » font partie du mot : sans eux, « C# » et « C++ » se réduiraient tous deux à « c ».
const SEPARATEURS = '[^a-z0-9+#]';

/** Minuscules sans accents, pour comparer des compétences écrites de façons différentes. */
function normaliser(texte: string): string {
  return texte.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLocaleLowerCase('fr-CA').trim();
}

/**
 * Vrai si l'offre demande la compétence : dans ses compétences extraites (casse et accents ignorés), sinon
 * comme mot entier dans le titre ou l'extrait (« C# » ne correspond pas à « C++ », « Java » pas à « JavaScript »).
 */
export function offreDemande(offre: OffreSuggeree, competence: string): boolean {
  const cle = normaliser(competence);
  if (!cle) {
    return true;
  }
  if (offre.competences.some((c) => normaliser(c.nom) === cle)) {
    return true;
  }
  // Les caractères spéciaux de la compétence (« .NET », « C++ ») sont échappés avant de bâtir l'expression.
  const echappee = cle.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
  return new RegExp(`(^|${SEPARATEURS})${echappee}(?=${SEPARATEURS}|$)`).test(normaliser(`${offre.titre}\n${offre.extrait}`));
}

/** Applique tous les filtres (sans trier). */
export function filtrerOffres(offres: readonly OffreSuggeree[], f: FiltresOffres): OffreSuggeree[] {
  return filtrerParScore(offres, f.scoreMin).filter(
    (o) =>
      (f.competence == null || offreDemande(o, f.competence)) &&
      (f.mode == null || (f.mode === MODE_NON_PRECISE ? !o.modeTravail : o.modeTravail === f.mode)) &&
      // Sans pays connu, l'offre est comptée au Canada, le pays par défaut des recherches.
      (f.pays == null || (o.pays ?? 'ca') === f.pays) &&
      (f.veille == null || (o.nomVeille ?? '') === f.veille) &&
      (!f.suiviesSeulement || o.entrepriseSuivie === true),
  );
}

/** Liste affichée : filtrée puis triée (un nombre = score minimal seul). */
export function offresVisibles(offres: readonly OffreSuggeree[], filtres: FiltresOffres | number | null): OffreSuggeree[] {
  const f = typeof filtres === 'object' && filtres !== null ? filtres : { ...FILTRES_VIDES, scoreMin: filtres };
  return trierOffres(filtrerOffres(offres, f));
}

/**
 * Compétences proposées dans le filtre : celles des offres chargées, de la plus fréquente à la moins fréquente,
 * puis les compétences courantes absentes ; sans doublon (casse et accents ignorés).
 */
export function competencesDisponibles(offres: readonly OffreSuggeree[]): string[] {
  const compte = new Map<string, { nom: string; n: number }>();
  for (const offre of offres) {
    for (const c of offre.competences) {
      const cle = normaliser(c.nom);
      const courant = compte.get(cle);
      compte.set(cle, { nom: courant?.nom ?? c.nom, n: (courant?.n ?? 0) + 1 });
    }
  }
  const tri = [...compte.values()].sort((a, b) => b.n - a.n || a.nom.localeCompare(b.nom, 'fr-CA')).map((c) => c.nom);
  for (const courante of COMPETENCES_COURANTES) {
    if (!compte.has(normaliser(courante))) {
      tri.push(courante);
    }
  }
  return tri;
}

/** Même employeur (casse, accents, ponctuation et forme juridique ignorés), comme côté API. */
export function memeEmployeur(a: string, b: string): boolean {
  const cle = (nom: string) =>
    normaliser(nom)
      .replace(/[^a-z0-9]+/g, ' ')
      .replace(/\b(inc|ltee|ltd|llc|corp|corporation|limitee|limited|sa|sas|sarl|gmbh|co|cie)\b/g, ' ')
      .replace(/\s+/g, ' ')
      .trim();
  const x = cle(a);
  const y = cle(b);
  // Un nom contenu dans l'autre suffit : « Desjardins » et « Mouvement Desjardins » vont ensemble.
  return !!x && !!y && (x === y || ` ${x} `.includes(` ${y} `) || ` ${y} `.includes(` ${x} `));
}

/** Valeurs distinctes non vides d'un champ, triées. */
export function valeursDistinctes(valeurs: readonly (string | null | undefined)[]): string[] {
  return [...new Set(valeurs.filter((v): v is string => !!v))].sort((a, b) => a.localeCompare(b, 'fr-CA'));
}

/** Jusqu'à 3 compétences manquantes, nettoyées (« Kafka (obligatoire) » → « Kafka »), puis « +N ». */
export function manquesPrincipaux(offre: OffreSuggeree, max = 3): Etiquettes {
  return extraireEtiquettes(offre.score, max);
}

/** Jusqu'à 3 points forts, nettoyés comme les manques et sans doublon. */
export function pointsFortsPrincipaux(offre: OffreSuggeree, max = 3): string[] {
  const vus = new Set<string>();
  const resultat: string[] = [];
  for (const point of offre.score?.pointsForts ?? []) {
    const nom = nettoyerManque(point);
    const cle = nom.toLocaleLowerCase('fr-CA');
    if (nom && !vus.has(cle)) {
      vus.add(cle);
      resultat.push(nom);
    }
  }
  return resultat.slice(0, max);
}

// Un formateur par devise, créé à la première utilisation : Intl.NumberFormat coûte cher à construire.
const FORMATS_MONNAIE = new Map<string, Intl.NumberFormat>();

/** Montant arrondi au dollar dans la devise de l'offre ; une devise inconnue d'Intl donne un simple nombre. */
function formaterMontant(montant: number, devise: string): string {
  let format = FORMATS_MONNAIE.get(devise);
  if (!format) {
    try {
      format = new Intl.NumberFormat('fr-CA', { style: 'currency', currency: devise, maximumFractionDigits: 0 });
    } catch {
      format = new Intl.NumberFormat('fr-CA', { maximumFractionDigits: 0 });
    }
    FORMATS_MONNAIE.set(devise, format);
  }
  return format.format(montant);
}

/** « 85 000 $ à 105 000 $ », « À partir de 85 000 $ », « Jusqu’à 105 000 $ », ou null. */
export function libelleSalaire(salaire: Salaire | null): string | null {
  if (!salaire || (salaire.minimum == null && salaire.maximum == null)) {
    return null;
  }
  const { minimum, maximum, devise } = salaire;
  if (minimum != null && maximum != null) {
    return minimum === maximum
      ? formaterMontant(minimum, devise)
      : `${formaterMontant(minimum, devise)} à ${formaterMontant(maximum, devise)}`;
  }
  return minimum != null
    ? `À partir de ${formaterMontant(minimum, devise)}`
    : `Jusqu’à ${formaterMontant(maximum!, devise)}`;
}

/**
 * Message de la notification après « Actualiser maintenant » : « 12 offres trouvées, 5 nouvelles », suivi des
 * doublons écartés s'il y en a (« , 2 doublons d'une autre source écartés »).
 */
export function messageCollecte(resultat: CollecteResultat): string {
  const trouvees = pluriel(resultat.trouvees, 'offre trouvée', 'offres trouvées');
  const nouvelles = resultat.nouvelles === 0 ? 'aucune nouvelle' : pluriel(resultat.nouvelles, 'nouvelle', 'nouvelles');
  const doublons = resultat.doublons
    ? `, ${pluriel(resultat.doublons, 'doublon d’une autre source écarté', 'doublons d’une autre source écartés')}`
    : '';
  return `${trouvees}, ${nouvelles}${doublons}`;
}

/** Nom accessible du lien de navigation : « Offres suggérées, 12 nouvelles ». */
export function libelleNavigation(nombreNouvelles: number | null | undefined): string {
  return nombreNouvelles
    ? `Offres suggérées, ${pluriel(nombreNouvelles, 'nouvelle', 'nouvelles')}`
    : 'Offres suggérées';
}
