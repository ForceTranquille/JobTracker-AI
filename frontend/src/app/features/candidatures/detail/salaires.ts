import { Salaire } from '../../../core/models/api.models';
import { normaliser } from '../../../shared/texte';

/** Une offre connue (enregistrée ou suggérée) qui peut servir de point de comparaison. */
export interface OffreComparable {
  titre: string;
  salaire: Salaire | null;
}

export interface RepereMarche {
  /** Nombre d'offres comparables avec un salaire. */
  nombre: number;
  bas: number;
  median: number;
  haut: number;
}

export interface EstimationSalaire {
  annonce: Salaire | null;
  marche: RepereMarche | null;
  /** Montant annuel à demander, arrondi au millier ; null faute de données. */
  aDemander: number | null;
  devise: string;
  /** Phrase qui explique d'où vient le montant à demander. */
  explication: string;
}

/** En dessous, le repère du marché n'est pas affiché : trop peu d'offres pour dire quelque chose. */
export const MINIMUM_OFFRES_MARCHE = 3;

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

function quantile(valeurs: number[], q: number): number {
  const tri = [...valeurs].sort((a, b) => a - b);
  const position = (tri.length - 1) * q;
  const bas = Math.floor(position);
  const haut = Math.ceil(position);
  return tri[bas] + (tri[haut] - tri[bas]) * (position - bas);
}

const arrondir = (montant: number) => Math.round(montant / 1000) * 1000;

/**
 * Repère du marché : offres qui partagent au moins un mot significatif du titre, dans la même devise,
 * salaires ramenés au milieu de leur fourchette. Les salaires horaires (< 1 000) sont ignorés.
 */
export function repereMarche(titre: string, devise: string, offres: OffreComparable[]): RepereMarche | null {
  const cles = motsCles(titre);
  const valeurs = offres
    .filter((o) => o.salaire?.devise === devise && [...motsCles(o.titre)].some((mot) => cles.has(mot)))
    .map((o) => milieu(o.salaire))
    .filter((v): v is number => v != null && v >= 1000);
  if (valeurs.length < MINIMUM_OFFRES_MARCHE) return null;
  return {
    nombre: valeurs.length,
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
  const bonneCorrespondance = score == null || score >= 70;

  const hautAnnonce = annonce?.maximum ?? (annonce?.minimum != null ? annonce.minimum * 1.1 : null);
  const milieuAnnonce = milieu(annonce);
  const cibleAnnonce = bonneCorrespondance ? hautAnnonce : milieuAnnonce;
  const cibleMarche = marche ? (bonneCorrespondance ? marche.haut : marche.median) : null;

  let aDemander: number | null = null;
  let explication: string;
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
  return { annonce, marche, aDemander, devise, explication };
}

/** « 95 000 $ » (fr-CA). */
export function formaterMontant(montant: number, devise = 'CAD'): string {
  return new Intl.NumberFormat('fr-CA', { style: 'currency', currency: devise, maximumFractionDigits: 0 }).format(montant);
}

/** « 85 000 $ à 100 000 $ », « à partir de 85 000 $ », « jusqu’à 100 000 $ ». */
export function formaterFourchette(salaire: Salaire): string {
  const { minimum, maximum, devise } = salaire;
  if (minimum != null && maximum != null && minimum !== maximum) {
    return `${formaterMontant(minimum, devise)} à ${formaterMontant(maximum, devise)}`;
  }
  if (minimum != null) return maximum === minimum ? formaterMontant(minimum, devise) : `à partir de ${formaterMontant(minimum, devise)}`;
  if (maximum != null) return `jusqu’à ${formaterMontant(maximum, devise)}`;
  return 'non précisé';
}
