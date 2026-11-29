import { Candidature } from '../../core/models/api.models';
import { STATUTS_CANDIDATURE, StatutCandidature } from '../../core/models/enums';

export interface Indicateurs {
  /** Candidatures non terminées (brouillons compris). */
  actives: number;
  brouillons: number;
  entrevues: number;
  relancesDues: number;
  /** Moyenne arrondie des scores calculés, ou null si aucun score. */
  scoreMoyen: number | null;
  nombreScores: number;
  /** (Entrevue + Offre + Acceptée + Refusée) / candidatures envoyées (hors brouillons), en %, ou null. */
  tauxReponse: number | null;
  envoyees: number;
  parStatut: Record<StatutCandidature, number>;
}

const AVEC_REPONSE: readonly StatutCandidature[] = ['Entrevue', 'Offre', 'Acceptee', 'Refusee'];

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
