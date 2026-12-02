import { ScoreCorrespondance } from '../../../core/models/api.models';
import { CarteTableau } from './carte-tableau';

// ---------------------------------------------------------------------------
// Limite de travail en cours (WIP)
// ---------------------------------------------------------------------------

/** Ce qu'affiche l'en-tête d'une colonne quant à sa limite de travail en cours. */
export interface EtatLimite {
  /** « 2/5 », ou le simple nombre sans limite. */
  texte: string;
  /** Nombre strictement supérieur à la limite. */
  depassee: boolean;
  /** Nom accessible complet : « 6 candidatures, limite de 5 dépassée ». */
  description: string;
}

/**
 * Calcule le compteur d'une colonne. Une limite nulle ou absente (0 compris) veut dire « pas de limite ».
 * Atteindre la limite n'est pas un dépassement : seule une valeur strictement supérieure est signalée.
 */
export function etatLimite(nombre: number, limite: number | null | undefined): EtatLimite {
  const nom = `${nombre} candidature${nombre > 1 ? 's' : ''}`;
  if (!limite) {
    return { texte: String(nombre), depassee: false, description: nom };
  }
  const depassee = nombre > limite;
  return {
    texte: `${nombre}/${limite}`,
    depassee,
    description: depassee
      ? `${nom}, limite de ${limite} dépassée`
      : `${nom} sur une limite de ${limite}`,
  };
}

// ---------------------------------------------------------------------------
// Couloirs (swimlanes)
// ---------------------------------------------------------------------------

/** Rangée horizontale du tableau quand l'option « Couloirs » est activée. */
export interface Couloir {
  id: 'a-relancer' | 'autres';
  libelle: string;
  cartes: CarteTableau[];
}

/** Deux couloirs dérivés : « À relancer » (relance due) puis « Autres ». L'ordre d'origine est conservé. */
export function grouperParCouloir(cartes: readonly CarteTableau[]): Couloir[] {
  return [
    {
      id: 'a-relancer',
      libelle: 'À relancer',
      cartes: cartes.filter((c) => c.candidature.relanceEstDue),
    },
    { id: 'autres', libelle: 'Autres', cartes: cartes.filter((c) => !c.candidature.relanceEstDue) },
  ];
}

// ---------------------------------------------------------------------------
// Étiquettes : compétences manquantes du score
// ---------------------------------------------------------------------------

/** Étiquettes affichées sur une carte, tronquées pour ne pas allonger la carte. */
export interface Etiquettes {
  visibles: string[];
  /** Nombre d'étiquettes masquées (« +N »). */
  reste: number;
}

/**
 * Nettoie un manque du score pour en faire une étiquette courte :
 * « Kafka (obligatoire) » → « Kafka », « Azure DevOps : peu d'expérience » → « Azure DevOps ».
 */
export function nettoyerManque(manque: string): string {
  return manque
    .replace(/\s*[([][^)\]]*[)\]]\s*$/u, '')
    .split(/\s+[:–—-]\s+|\s*:\s+/u)[0]
    .replace(/[.;,]+$/u, '')
    .trim();
}

/** Jusqu'à « max » étiquettes distinctes (casse ignorée), puis le nombre restant. Sans score : aucune. */
export function extraireEtiquettes(
  score: ScoreCorrespondance | null | undefined,
  max = 3,
): Etiquettes {
  if (!score) {
    return { visibles: [], reste: 0 };
  }
  const vues = new Set<string>();
  const toutes: string[] = [];
  // Une compétence présente dans les points forts mais aussi dans les manques signale un manque d'années :
  // on l'étiquette « (expérience) » pour ne pas afficher la même compétence comme acquise et manquante.
  const forts = new Set(
    (score.pointsForts ?? []).map((p) => nettoyerManque(p).toLocaleLowerCase('fr-CA')),
  );
  for (const manque of score.manques) {
    const nom = nettoyerManque(manque);
    const cle = nom.toLocaleLowerCase('fr-CA');
    if (nom && !vues.has(cle)) {
      vues.add(cle);
      toutes.push(forts.has(cle) ? `${nom} (expérience)` : nom);
    }
  }
  return { visibles: toutes.slice(0, max), reste: Math.max(0, toutes.length - max) };
}

// ---------------------------------------------------------------------------
// Numéro court et plage de score de la carte
// ---------------------------------------------------------------------------

/** « #A3F2 » : les 4 premiers caractères hexadécimaux du Guid, en majuscules. */
export function idCourt(id: string): string {
  const hex = id.replace(/[^0-9a-f]/gi, '');
  const base = hex.length >= 4 ? hex : id.replace(/[^0-9a-z]/gi, '');
  return `#${base.slice(0, 4).toUpperCase()}`;
}

/** Plage de score d'une carte ; « aucun » quand le score n'a pas encore été calculé. */
export type PlageScore = 'eleve' | 'moyen' | 'faible' | 'aucun';

/** Barre de couleur des cartes : ≥ 70 élevé, 40 à 69 moyen, < 40 faible (mêmes seuils que niveau-score), sans score neutre. */
export function plageScoreCarte(valeur: number | null | undefined): PlageScore {
  if (valeur == null) return 'aucun';
  return valeur >= 70 ? 'eleve' : valeur >= 40 ? 'moyen' : 'faible';
}

/** Libellés lus par les lecteurs d'écran : la couleur de la barre seule ne suffit pas à transmettre la plage. */
export const LIBELLES_PLAGE: Record<PlageScore, string> = {
  eleve: 'élevé',
  moyen: 'moyen',
  faible: 'faible',
  aucun: 'non calculé',
};
