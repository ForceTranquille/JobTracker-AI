import { Candidature, OffreSuggeree } from '../../core/models/api.models';
import { STATUTS_CANDIDATURE, StatutCandidature } from '../../core/models/enums';

/** Chiffres clés du tableau de bord, tous calculés à partir de la liste des candidatures. */
export interface Indicateurs {
  /** Candidatures non terminées (brouillons compris). */
  actives: number;
  /** Candidatures pas encore envoyées. */
  brouillons: number;
  /** Candidatures au statut « Entrevue ». */
  entrevues: number;
  /** Candidatures dont la date de relance est atteinte. */
  relancesDues: number;
  /** Moyenne arrondie des scores calculés, ou null si aucun score. */
  scoreMoyen: number | null;
  /** Nombre de candidatures qui ont un score, pour nuancer la moyenne. */
  nombreScores: number;
  /** (Entrevue + Offre + Acceptée + Refusée) / candidatures envoyées (hors brouillons), en %, ou null. */
  tauxReponse: number | null;
  /** Candidatures sorties du brouillon : dénominateur du taux de réponse. */
  envoyees: number;
  /** Nombre de candidatures par statut, chaque statut présent même à zéro. */
  parStatut: Record<StatutCandidature, number>;
}

// Statuts qui prouvent que l'employeur a répondu, positivement ou non.
const AVEC_REPONSE: readonly StatutCandidature[] = ['Entrevue', 'Offre', 'Acceptee', 'Refusee'];

/** Source sans offre suggérée liée : candidature saisie à la main. */
export const SOURCE_MANUELLE = 'Ajout manuel';

/** Sous ce nombre d'envois, un taux (« 100 % ») ne veut pas dire grand-chose : il est signalé. */
export const MINIMUM_ENVOIS_FIABLE = 5;

/** Taux de réponse d'une source d'offres (Adzuna, Jooble, ajout manuel…). */
export interface StatistiqueSource {
  /** Nom de la source, ou SOURCE_MANUELLE. */
  source: string;
  /** Candidatures de cette source vraiment envoyées (date de candidature connue). */
  envoyees: number;
  /** Candidatures de cette source qui ont obtenu une réponse. */
  reponses: number;
  /** En %, ou null tant qu'aucune candidature n'est envoyée. */
  taux: number | null;
}

/**
 * Taux de réponse par source : la source vient de l'offre suggérée ajoutée aux candidatures (Adzuna, Jooble…),
 * sinon « Ajout manuel ». Seules les candidatures vraiment envoyées comptent (date de candidature connue) :
 * un brouillon abandonné ne fait pas baisser le taux. Tri : meilleur taux, puis plus d'envois.
 */
export function statistiquesParSource(
  candidatures: readonly Candidature[],
  suggereesAjoutees: readonly OffreSuggeree[],
): StatistiqueSource[] {
  // Candidature → source, à partir des offres suggérées qui ont mené à une candidature.
  const sourceDe = new Map(
    suggereesAjoutees.filter((s) => s.candidatureId).map((s) => [s.candidatureId as string, s.source]),
  );
  const parSource = new Map<string, StatistiqueSource>();
  for (const c of candidatures) {
    if (c.statut === 'Brouillon' || !c.dateCandidature) continue;
    const source = sourceDe.get(c.id) ?? SOURCE_MANUELLE;
    const stat = parSource.get(source) ?? { source, envoyees: 0, reponses: 0, taux: null };
    stat.envoyees += 1;
    if (AVEC_REPONSE.includes(c.statut)) stat.reponses += 1;
    parSource.set(source, stat);
  }
  return [...parSource.values()]
    .map((s) => ({ ...s, taux: Math.round((s.reponses / s.envoyees) * 100) }))
    .sort((a, b) => (b.taux ?? 0) - (a.taux ?? 0) || b.envoyees - a.envoyees);
}

/** Indicateurs du tableau de bord, calculés côté client à partir de GET /api/candidatures. */
export function calculerIndicateurs(candidatures: readonly Candidature[]): Indicateurs {
  const parStatut = Object.fromEntries(STATUTS_CANDIDATURE.map((s) => [s, 0])) as Record<
    StatutCandidature,
    number
  >;
  for (const c of candidatures) {
    parStatut[c.statut] += 1;
  }
  const scores = candidatures
    .map((c) => c.score?.valeur)
    .filter((v): v is number => typeof v === 'number');
  const envoyees = candidatures.length - parStatut.Brouillon;
  const reponses = AVEC_REPONSE.reduce((total, s) => total + parStatut[s], 0);

  return {
    actives: candidatures.filter((c) => !c.estTerminee).length,
    brouillons: parStatut.Brouillon,
    entrevues: parStatut.Entrevue,
    relancesDues: candidatures.filter((c) => c.relanceEstDue).length,
    scoreMoyen:
      scores.length > 0 ? Math.round(scores.reduce((a, b) => a + b, 0) / scores.length) : null,
    nombreScores: scores.length,
    tauxReponse: envoyees > 0 ? Math.round((reponses / envoyees) * 100) : null,
    envoyees,
    parStatut,
  };
}
