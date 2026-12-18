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

const MOIS: Record<string, number> = {
  janvier: 1, fevrier: 2, mars: 3, avril: 4, mai: 5, juin: 6,
  juillet: 7, aout: 8, septembre: 9, octobre: 10, novembre: 11, decembre: 12,
};

/** Date ISO (AAAA-MM-JJ) à partir d'un jour, d'un nom de mois français et d'une année ; null si invalide. */
function dateIso(jour: string, mois: string, annee: string): string | null {
  const m = MOIS[mois.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase()];
  const j = Number(jour);
  if (!m || j < 1 || j > 31) return null;
  return `${annee}-${String(m).padStart(2, '0')}-${String(j).padStart(2, '0')}`;
}

/**
 * Période d'inscription trouvée dans le texte d'une annonce d'Emplois en ligne : « Du 14 au 18 décembre 2026 »,
 * « du 7 décembre 2026 au 11 janvier 2027 » ou « jusqu'au 18 décembre 2026 ». null si rien n'est reconnu.
 */
export function trouverPeriode(texte: string): { debut: string | null; fin: string } | null {
  const mois = '(janvier|f[ée]vrier|mars|avril|mai|juin|juillet|ao[uû]t|septembre|octobre|novembre|d[ée]cembre)';
  // « du 7 décembre 2026 au 11 janvier 2027 » (mois et année de part et d'autre)
  const complet = new RegExp(`\\bdu\\s+(\\d{1,2})(?:er)?\\s+${mois}\\s+(\\d{4})\\s+au\\s+(\\d{1,2})(?:er)?\\s+${mois}\\s+(\\d{4})`, 'i').exec(texte);
  if (complet) {
    const fin = dateIso(complet[4], complet[5], complet[6]);
    return fin ? { debut: dateIso(complet[1], complet[2], complet[3]), fin } : null;
  }
  // « du 14 novembre au 18 décembre 2026 » ou « du 14 au 18 décembre 2026 »
  const court = new RegExp(`\\bdu\\s+(\\d{1,2})(?:er)?(?:\\s+${mois})?\\s+au\\s+(\\d{1,2})(?:er)?\\s+${mois}\\s+(\\d{4})`, 'i').exec(texte);
  if (court) {
    const fin = dateIso(court[3], court[4], court[5]);
    if (!fin) return null;
    const moisDebut = court[2] ?? court[4];
    // Début en décembre et fin en janvier : le début est l'année précédente.
    let anneeDebut = Number(court[5]);
    const versNombre = (m: string) => MOIS[m.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase()];
    if (versNombre(moisDebut) > versNombre(court[4])) anneeDebut -= 1;
    return { debut: dateIso(court[1], moisDebut, String(anneeDebut)), fin };
  }
  const jusqua = new RegExp(`jusqu['’]?\\s*au\\s+(\\d{1,2})(?:er)?\\s+${mois}\\s+(\\d{4})`, 'i').exec(texte);
  if (jusqua) {
    const fin = dateIso(jusqua[1], jusqua[2], jusqua[3]);
    return fin ? { debut: null, fin } : null;
  }
  return null;
}
