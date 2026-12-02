import { STATUTS_CANDIDATURE, StatutCandidature } from '../../../core/models/enums';
import { ecrireLocal, lireLocal } from '../../../core/theme/stockage-local';

/** Champs facultatifs d'une carte, choisis dans « Paramètres du tableau ». */
export const CHAMPS_CARTE = [
  'numero',
  'score',
  'relance',
  'modeTravail',
  'date',
  'etiquettes',
] as const;
/** Identifiant d'un champ facultatif de carte. */
export type ChampCarte = (typeof CHAMPS_CARTE)[number];

/** Libellés des cases à cocher du dialogue de paramètres. */
export const LIBELLES_CHAMPS: Record<ChampCarte, string> = {
  numero: 'Numéro (#A3F2)',
  score: 'Score de correspondance',
  relance: 'Date de relance',
  modeTravail: 'Mode de travail',
  date: 'Dernière activité',
  etiquettes: 'Étiquettes (compétences manquantes)',
};

/** Colonnes où une limite de travail en cours (WIP) a du sens : les statuts non terminaux. */
export const STATUTS_AVEC_LIMITE: readonly StatutCandidature[] = [
  'Brouillon',
  'Postulee',
  'Entrevue',
  'Offre',
];

/** Préférences d'affichage du tableau, propres au navigateur (stockage local, pas synchronisées avec le serveur). */
export interface ParametresTableau {
  champs: Record<ChampCarte, boolean>;
  /** Couloirs horizontaux « À relancer » / « Autres ». */
  couloirs: boolean;
  /** Limite par colonne (absente : pas de limite). */
  limites: Partial<Record<StatutCandidature, number>>;
  /** Colonnes repliées en bandeau vertical. */
  colonnesRepliees: StatutCandidature[];
  /** Couloirs repliés (identifiants). */
  couloirsReplies: string[];
}

/** Clé du stockage local. La changer ferait perdre les préférences déjà enregistrées. */
export const CLE_PARAMETRES = 'jobtracker.tableau.parametres';

/**
 * Valeurs par défaut : tous les champs visibles, sans couloirs ni limites. Les colonnes Refusée et Abandonnée
 * sont repliées d'office parce qu'elles grossissent avec le temps sans demander d'action.
 * Retourne un nouvel objet à chaque appel pour qu'aucun appelant ne modifie les valeurs partagées.
 */
export function parametresParDefaut(): ParametresTableau {
  return {
    champs: {
      numero: true,
      score: true,
      relance: true,
      modeTravail: true,
      date: true,
      etiquettes: true,
    },
    couloirs: false,
    limites: {},
    colonnesRepliees: ['Refusee', 'Abandonnee'],
    couloirsReplies: [],
  };
}

function estObjet(valeur: unknown): valeur is Record<string, unknown> {
  return typeof valeur === 'object' && valeur !== null && !Array.isArray(valeur);
}

const estStatut = (v: unknown): v is StatutCandidature =>
  typeof v === 'string' && (STATUTS_CANDIDATURE as readonly string[]).includes(v);

/** Limite valide : entier de 1 à 99. */
export function limiteValide(valeur: unknown): number | null {
  return typeof valeur === 'number' && Number.isInteger(valeur) && valeur >= 1 && valeur <= 99
    ? valeur
    : null;
}

/**
 * Valide un objet lu depuis le stockage, champ par champ : toute valeur absente, d'un mauvais type
 * ou hors bornes reprend sa valeur par défaut. Ne lève jamais d'exception.
 */
export function normaliserParametres(brut: unknown): ParametresTableau {
  const defaut = parametresParDefaut();
  if (!estObjet(brut)) {
    return defaut;
  }
  const champs = { ...defaut.champs };
  if (estObjet(brut['champs'])) {
    for (const champ of CHAMPS_CARTE) {
      const v = brut['champs'][champ];
      if (typeof v === 'boolean') champs[champ] = v;
    }
  }
  const limites: Partial<Record<StatutCandidature, number>> = {};
  if (estObjet(brut['limites'])) {
    for (const statut of STATUTS_AVEC_LIMITE) {
      const v = limiteValide(brut['limites'][statut]);
      if (v !== null) limites[statut] = v;
    }
  }
  const repliees = Array.isArray(brut['colonnesRepliees'])
    ? [...new Set(brut['colonnesRepliees'].filter(estStatut))]
    : defaut.colonnesRepliees;
  const couloirsReplies = Array.isArray(brut['couloirsReplies'])
    ? brut['couloirsReplies'].filter((v): v is string => typeof v === 'string')
    : [];
  return {
    champs,
    couloirs: typeof brut['couloirs'] === 'boolean' ? brut['couloirs'] : defaut.couloirs,
    limites,
    colonnesRepliees: repliees,
    couloirsReplies,
  };
}

/** Lit les paramètres (stockage bloqué, JSON corrompu ou ancien format : valeurs par défaut). */
export function lireParametres(
  lire: (cle: string) => string | null = lireLocal,
): ParametresTableau {
  try {
    const texte = lire(CLE_PARAMETRES);
    return normaliserParametres(texte ? JSON.parse(texte) : null);
  } catch {
    return parametresParDefaut();
  }
}

/**
 * Enregistre les paramètres. Si le stockage est plein ou bloqué (navigation privée), l'erreur est avalée :
 * les réglages restent valides pour la session en cours.
 */
export function ecrireParametres(
  parametres: ParametresTableau,
  ecrire: (cle: string, valeur: string) => void = ecrireLocal,
): void {
  try {
    ecrire(CLE_PARAMETRES, JSON.stringify(parametres));
  } catch {
    // Conservés en mémoire seulement.
  }
}
