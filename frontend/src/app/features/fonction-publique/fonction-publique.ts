import { OffreFonctionPublique } from '../../core/models/api.models';
import { VerdictAdmissibilite } from '../../core/models/enums';
import { depuisDateIso } from '../../shared/dates';
import { TonBadge } from '../../shared/ui/badge';

/** Onglets de la page : ce qui reste à faire, les candidatures envoyées, puis l'archive. */
export type Onglet = 'aFaire' | 'envoyees' | 'archives';

/** Couleur du badge d'admissibilité : vert, jaune ou gris (le libellé est toujours écrit). */
export function tonVerdict(verdict: VerdictAdmissibilite): TonBadge {
  return verdict === 'Admissible' ? 'succes' : verdict === 'AVerifier' ? 'avertissement' : 'neutre';
}

/** Onglet d'une offre : expirée ou écartée = archive, même si elle n'a jamais été envoyée. */
export function ongletDe(offre: OffreFonctionPublique): Onglet {
  if (offre.statut === 'CandidatureEnvoyee') return 'envoyees';
  if (offre.statut === 'Ecartee' || offre.expiree) return 'archives';
  return 'aFaire';
}

/** Date courte en français du Québec : « 11 janv. 2027 ». */
export function dateCourte(iso: string): string {
  const date = depuisDateIso(iso);
  return date ? date.toLocaleDateString('fr-CA', { day: 'numeric', month: 'short', year: 'numeric' }) : iso;
}

/** Ton et texte du compte à rebours. */
export function echeance(offre: OffreFonctionPublique): { ton: TonBadge; texte: string } {
  if (offre.expiree && offre.finInscription) return { ton: 'neutre', texte: `Terminée le ${dateCourte(offre.finInscription)}` };
  if (offre.joursRestants === null) return { ton: 'info', texte: 'Sans date limite' };
  if (offre.joursRestants === 0) return { ton: 'danger', texte: 'Dernier jour aujourd’hui' };
  if (offre.joursRestants === 1) return { ton: 'danger', texte: 'Plus qu’un jour' };
  const ton: TonBadge = offre.joursRestants <= 7 ? 'avertissement' : 'neutre';
  return { ton, texte: `Plus que ${offre.joursRestants} jours` };
}
