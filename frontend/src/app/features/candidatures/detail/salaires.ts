import { Salaire } from '../../../core/models/api.models';
import { normaliser } from '../../../shared/texte';

/** Une offre connue (enregistrée ou suggérée) qui peut servir de point de comparaison. */
export interface OffreComparable {
  titre: string;
  salaire: Salaire | null;
}

/** Salaires annuels des offres semblables : 1er quartile, médiane et 3e quartile, arrondis au millier. */
export interface RepereMarche {
  /** Nombre d'offres comparables avec un salaire. */
  nombre: number;
  /** Les offres comparées (titre et salaire annuel retenu), pour que le chiffre reste vérifiable. */
  offres: { titre: string; annuel: number }[];
  bas: number;
  median: number;
  haut: number;
}

/** Période de paie déduite d'un montant. */
export type Periode = 'horaire' | 'mensuel' | 'annuel';

/** Tout ce qu'affiche le panneau Salaire, calculé d'un coup pour rester cohérent. */
export interface EstimationSalaire {
  annonce: Salaire | null;
  /** Période déduite du montant annoncé (« 45 à 55 » = horaire), null sans annonce. */
  periodeAnnonce: Periode | null;
  marche: RepereMarche | null;
  /** Montant annuel à demander, arrondi au millier ; null faute de données. */
  aDemander: number | null;
  devise: string;
  /** Phrase qui explique d'où vient le montant à demander. */
  explication: string;
}

/** En dessous, le repère du marché n'est pas affiché : trop peu d'offres pour dire quelque chose. */
export const MINIMUM_OFFRES_MARCHE = 3;

/**
 * Mots trop génériques pour rapprocher deux postes : presque tous les titres visés les contiennent.
 * Écrits sans accents, puisque le titre passe par normaliser() avant la comparaison.
 */
const MOTS_VIDES = new Set([
  'developpeur', 'developpeuse', 'programmeur', 'programmeuse', 'de', 'des', 'du', 'la', 'le', 'les', 'et', 'en', 'a',
  'h', 'f', 'hf', 'poste', 'emploi', 'stack', 'developer', 'engineer', 'ingenieur', 'ingenieure', 'logiciel', 'logiciels',
]);

/** Mots significatifs d'un titre (« Développeur .NET senior » → net, senior). */
export function motsCles(titre: string): Set<string> {
  return new Set(
    normaliser(titre)
      .replace(/c#/g, 'csharp')
      .split(/[^a-z0-9]+/)
      .filter((mot) => mot.length > 1 && !MOTS_VIDES.has(mot)),
  );
}

/** Milieu d'une fourchette, ou la seule borne connue. */
export function milieu(salaire: Salaire | null): number | null {
  if (!salaire) return null;
  const { minimum, maximum } = salaire;
  if (minimum != null && maximum != null) return (minimum + maximum) / 2;
  return minimum ?? maximum ?? null;
}

/** Heures payées par année (40 h × 52 semaines). */
export const HEURES_PAR_ANNEE = 2080;

/**
 * Les annonces ne disent pas la période : on la déduit du montant. Sous 1 000, c'est un taux horaire ;
 * sous 25 000, un salaire mensuel (courant au Maroc et dans le Golfe) ; au-delà, un salaire annuel.
 */
export function periode(montant: number): Periode {
  if (montant < 1000) return 'horaire';
  if (montant < 25000) return 'mensuel';
  return 'annuel';
}

/** Ramène un montant à l'année selon sa période. */
export function annualiser(montant: number): number {
  const p = periode(montant);
  return p === 'horaire' ? montant * HEURES_PAR_ANNEE : p === 'mensuel' ? montant * 12 : montant;
}

/** Quantile par interpolation linéaire entre les deux valeurs voisines (même méthode que le tableur). */
function quantile(valeurs: number[], q: number): number {
  const tri = [...valeurs].sort((a, b) => a - b);
  const position = (tri.length - 1) * q;
  const bas = Math.floor(position);
  const haut = Math.ceil(position);
  return tri[bas] + (tri[haut] - tri[bas]) * (position - bas);
}

/** Arrondi au millier : un montant à demander trop précis sonne faux en négociation. */
const arrondir = (montant: number) => Math.round(montant / 1000) * 1000;

/**
 * Repère du marché : offres qui partagent au moins un mot significatif du titre, dans la même devise,
 * salaires ramenés au milieu de leur fourchette puis à l'année (taux horaires et mensuels convertis).
 */
export function repereMarche(titre: string, devise: string, offres: OffreComparable[]): RepereMarche | null {
  const cles = motsCles(titre);
  const comparees = offres
    .filter((o) => o.salaire?.devise === devise && [...motsCles(o.titre)].some((mot) => cles.has(mot)))
    .map((o) => ({ titre: o.titre, montant: milieu(o.salaire) }))
    .filter((o): o is { titre: string; montant: number } => o.montant != null && o.montant > 0)
    .map((o) => ({ titre: o.titre, annuel: Math.round(annualiser(o.montant)) }));
  const valeurs = comparees.map((o) => o.annuel);
  if (valeurs.length < MINIMUM_OFFRES_MARCHE) return null;
  return {
    nombre: valeurs.length,
    offres: comparees.sort((a, b) => b.annuel - a.annuel),
    bas: arrondir(quantile(valeurs, 0.25)),
    median: arrondir(quantile(valeurs, 0.5)),
    haut: arrondir(quantile(valeurs, 0.75)),
  };
}

/**
 * Salaire annoncé, repère du marché et montant à demander.
 * Règle : viser le haut de la fourchette annoncée, sans descendre sous le haut du marché quand la correspondance
 * est bonne (score ≥ 70) ; avec une correspondance plus faible, viser le milieu.
 */
export function estimerSalaire(
  titre: string,
  annonce: Salaire | null,
  offres: OffreComparable[],
  score: number | null,
  deviseParDefaut = 'CAD',
): EstimationSalaire {
  const devise = annonce?.devise ?? deviseParDefaut;
  const marche = repereMarche(titre, devise, offres);
  // Sans score calculé, on ne pénalise pas l'utilisateur : on suppose une bonne correspondance.
  const bonneCorrespondance = score == null || score >= 70;

  // Tout est comparé à l'année : « 45 à 55 $ » de l'heure devient 93 600 à 114 400 $.
  const milieuBrut = milieu(annonce);
  const periodeAnnonce = milieuBrut != null && milieuBrut > 0 ? periode(milieuBrut) : null;
  const versAnnee = (montant: number | null | undefined) => (montant != null && montant > 0 ? annualiser(montant) : null);
  // Annonce « à partir de X » sans maximum : on vise 10 % au-dessus du minimum.
  const hautAnnonce = versAnnee(annonce?.maximum) ?? (annonce?.minimum != null && annonce.minimum > 0 ? annualiser(annonce.minimum) * 1.1 : null);
  const milieuAnnonce = versAnnee(milieuBrut);
  const note = periodeAnnonce === 'horaire' ? ' Taux horaire annoncé, converti sur 2 080 heures par année.'
    : periodeAnnonce === 'mensuel' ? ' Salaire mensuel annoncé, converti sur 12 mois.' : '';
  const cibleAnnonce = bonneCorrespondance ? hautAnnonce : milieuAnnonce;
  const cibleMarche = marche ? (bonneCorrespondance ? marche.haut : marche.median) : null;

  let aDemander: number | null = null;
  let explication: string;
  // Avec les deux sources, on garde la plus haute : mieux vaut négocier à la baisse qu'à la hausse.
  if (cibleAnnonce != null && cibleMarche != null) {
    aDemander = arrondir(Math.max(cibleAnnonce, cibleMarche));
    explication = bonneCorrespondance
      ? 'Haut de la fourchette annoncée, ou haut du marché s’il est plus élevé : votre profil correspond bien.'
      : 'Milieu de la fourchette annoncée et du marché : la correspondance est moyenne, restez réaliste.';
  } else if (cibleAnnonce != null) {
    aDemander = arrondir(cibleAnnonce);
    explication = bonneCorrespondance
      ? 'Haut de la fourchette annoncée : votre profil correspond bien.'
      : 'Milieu de la fourchette annoncée : la correspondance est moyenne.';
  } else if (cibleMarche != null) {
    aDemander = cibleMarche;
    explication = bonneCorrespondance
      ? 'Aucun salaire annoncé : haut du marché pour des postes semblables.'
      : 'Aucun salaire annoncé : salaire médian pour des postes semblables.';
  } else {
    explication = `Pas encore assez de données : aucun salaire annoncé et moins de ${MINIMUM_OFFRES_MARCHE} offres semblables avec un salaire.`;
  }
  return { annonce, periodeAnnonce, marche, aDemander, devise, explication: explication + note };
}

/** « 95 000 $ » (fr-CA). */
export function formaterMontant(montant: number, devise = 'CAD'): string {
  return new Intl.NumberFormat('fr-CA', { style: 'currency', currency: devise, maximumFractionDigits: 0 }).format(montant);
}

/** Suffixe de période ; rien pour l'annuel, qui est la lecture par défaut d'un salaire. */
const SUFFIXES: Record<Periode, string> = { horaire: ' / h', mensuel: ' / mois', annuel: '' };

/** « 85 000 $ à 100 000 $ », « 45 $ à 55 $ / h », « à partir de 85 000 $ », « jusqu’à 100 000 $ ». */
export function formaterFourchette(salaire: Salaire): string {
  const { minimum, maximum, devise } = salaire;
  const reference = milieu(salaire);
  const suffixe = reference != null && reference > 0 ? SUFFIXES[periode(reference)] : '';
  if (minimum != null && maximum != null && minimum !== maximum) {
    return `${formaterMontant(minimum, devise)} à ${formaterMontant(maximum, devise)}${suffixe}`;
  }
  if (minimum != null) {
    return (maximum === minimum ? formaterMontant(minimum, devise) : `à partir de ${formaterMontant(minimum, devise)}`) + suffixe;
  }
  if (maximum != null) return `jusqu’à ${formaterMontant(maximum, devise)}${suffixe}`;
  return 'non précisé';
}
