import { MODES_TRAVAIL, ModeTravail, TYPES_EMPLOI, TypeEmploi } from '../../../core/models/enums';
import { FiltresTableau } from './filtrer-cartes';

/**
 * État de la page Candidatures dans l'adresse (rechargement, partage, bouton Précédent) :
 *   /candidatures?vue=liste&q=angular&entreprise=e1,e2&score=70&relance=1&type=Contrat&mode=Hybride&detail=<id>
 * Les paramètres absents valent « aucun filtre ». Les valeurs inconnues sont ignorées.
 */
export type Vue = 'tableau' | 'liste';

/** Noms des paramètres d'adresse, gardés courts pour que les liens partagés restent lisibles. */
export const PARAMS = {
  vue: 'vue',
  recherche: 'q',
  entreprises: 'entreprise',
  score: 'score',
  relance: 'relance',
  types: 'type',
  modes: 'mode',
  detail: 'detail',
} as const;

/** Paramètres d'adresse bruts (Params d'Angular : chaîne, tableau si répété, ou absent). */
export type ParamsBruts = Readonly<Record<string, string | readonly string[] | null | undefined>>;
/** Paramètres à fusionner dans l'adresse ; null retire le paramètre. */
export type ParamsAdresse = Record<string, string | null>;

/** Accepte « ?p=a,b » comme « ?p=a&p=b » : découpe sur la virgule, retire les espaces et les doublons, ignore les entrées vides. */
function valeurs(brut: string | readonly string[] | null | undefined): string[] {
  const liste = brut == null ? [] : typeof brut === 'string' ? [brut] : [...brut];
  return [
    ...new Set(
      liste
        .flatMap((v) => v.split(','))
        .map((v) => v.trim())
        .filter(Boolean),
    ),
  ];
}

/** Ne garde que les valeurs connues de l'énumération, pour qu'une adresse trafiquée ou périmée ne casse pas les filtres. */
function parmi<T extends string>(
  admis: readonly T[],
  brut: string | readonly string[] | null | undefined,
): T[] {
  return valeurs(brut).filter((v): v is T => (admis as readonly string[]).includes(v));
}

/** Le tableau est la vue par défaut : seule la valeur exacte « liste » bascule en liste. */
export function vueDepuisParams(params: ParamsBruts): Vue {
  return params[PARAMS.vue] === 'liste' ? 'liste' : 'tableau';
}

/**
 * Reconstruit les filtres à partir de l'adresse. Un score hors de 1 à 100 ou non entier est ignoré plutôt que corrigé,
 * pour ne jamais appliquer un filtre que l'utilisateur n'a pas choisi.
 */
export function filtresDepuisParams(params: ParamsBruts): FiltresTableau {
  const recherche = valeurs(params[PARAMS.recherche]).join(' ');
  const score = Number(valeurs(params[PARAMS.score])[0]);
  return {
    recherche,
    scoreMinimum: Number.isInteger(score) && score > 0 && score <= 100 ? score : null,
    relanceDue: valeurs(params[PARAMS.relance])[0] === '1',
    entreprises: valeurs(params[PARAMS.entreprises]),
    typesEmploi: parmi<TypeEmploi>(TYPES_EMPLOI, params[PARAMS.types]),
    modesTravail: parmi<ModeTravail>(MODES_TRAVAIL, params[PARAMS.modes]),
  };
}

/** Paramètres à fusionner (queryParamsHandling: 'merge') : chaque filtre vide retire son paramètre. */
export function paramsDepuisFiltres(filtres: FiltresTableau): ParamsAdresse {
  const liste = (l: readonly string[] | undefined) => (l && l.length > 0 ? l.join(',') : null);
  const recherche = filtres.recherche.trim();
  return {
    [PARAMS.recherche]: recherche || null,
    [PARAMS.entreprises]: liste(filtres.entreprises),
    [PARAMS.score]: filtres.scoreMinimum !== null ? String(filtres.scoreMinimum) : null,
    [PARAMS.relance]: filtres.relanceDue ? '1' : null,
    [PARAMS.types]: liste(filtres.typesEmploi),
    [PARAMS.modes]: liste(filtres.modesTravail),
  };
}

/** Le tableau étant la vue par défaut, il retire le paramètre au lieu d'écrire « vue=tableau ». */
export function paramsDepuisVue(vue: Vue): ParamsAdresse {
  return { [PARAMS.vue]: vue === 'liste' ? 'liste' : null };
}
