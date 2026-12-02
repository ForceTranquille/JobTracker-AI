import { DateIso } from '../../../core/models/api.models';
import { StatutCandidature } from '../../../core/models/enums';
import { depuisDateIso } from '../../../shared/dates';
import { de } from '../../../shared/texte';

/** Ce qu'il faut savoir pour rédiger la relance. Les champs nuls retirent simplement la phrase qui en dépend. */
export interface DonneesRelance {
  /** Titre du poste, ou null si l'offre n'est pas chargée. */
  poste: string | null;
  entreprise: string | null;
  nomComplet: string | null;
  statut: StatutCandidature;
  dateCandidature: DateIso | null;
}

/** Courriel rédigé, en texte brut (sauts de ligne compris). */
export interface CourrielRelance {
  objet: string;
  corps: string;
}

/** Statuts pour lesquels une relance a un sens : la candidature est envoyée et sans décision. */
export const STATUTS_RELANCE: readonly StatutCandidature[] = ['Postulee', 'Entrevue', 'Offre'];

/** « 12 novembre » : l'année est omise, une relance porte toujours sur une date récente. */
function dateLongue(date: DateIso | null): string | null {
  const d = depuisDateIso(date);
  return d ? new Intl.DateTimeFormat('fr-CA', { day: 'numeric', month: 'long' }).format(d) : null;
}

/**
 * Brouillon de courriel de relance, court et poli, adapté à l'étape : après l'envoi du CV,
 * après une entrevue, ou en attente d'une offre écrite.
 */
export function redigerCourrielRelance(d: DonneesRelance): CourrielRelance {
  const chez = d.entreprise ? ` chez ${d.entreprise}` : '';
  // « du poste d’Analyste QA », ou « de ce poste » quand le titre manque.
  const duPoste = d.poste ? `du poste ${de(d.poste)}` : 'de ce poste';
  const lePoste = d.poste ? `le poste ${de(d.poste)}` : 'ce poste';
  const objetPoste = d.poste ? ` – ${d.poste}` : '';
  const date = dateLongue(d.dateCandidature);
  const signature = d.nomComplet ? `\n\n${d.nomComplet}` : '';

  if (d.statut === 'Entrevue') {
    return {
      objet: `Suivi de notre entrevue${objetPoste}`,
      corps:
        `Bonjour,\n\n` +
        `Merci encore pour notre échange au sujet ${duPoste}${chez}. ` +
        `Notre discussion a confirmé mon intérêt pour le poste et pour l’équipe.\n\n` +
        `Je me permets de vous écrire pour savoir où en est le processus et s’il vous manque quelque chose de ma part ` +
        `(références, exemples de travaux, disponibilités).\n\n` +
        `Au plaisir de vous lire,${signature}`,
    };
  }

  if (d.statut === 'Offre') {
    return {
      objet: d.poste ? `Offre pour le poste ${de(d.poste)}` : 'Votre offre d’emploi',
      corps:
        `Bonjour,\n\n` +
        `Merci pour votre offre concernant ${lePoste}${chez}. ` +
        `Je l’étudie avec beaucoup d’intérêt.\n\n` +
        `Pourriez-vous me faire parvenir l’offre écrite (salaire, avantages, date d’entrée en fonction) ` +
        `afin que je puisse vous donner une réponse rapidement ?\n\n` +
        `Merci et bonne journée,${signature}`,
    };
  }

  return {
    objet: `Suivi de ma candidature${objetPoste}`,
    corps:
      `Bonjour,\n\n` +
      `J’ai soumis ma candidature pour ${lePoste}${chez}${date ? ` le ${date}` : ''}. ` +
      `Je souhaitais confirmer qu’elle vous est bien parvenue et vous redire mon intérêt pour ce poste.\n\n` +
      `Mon expérience correspond aux besoins décrits dans l’annonce, et j’aimerais beaucoup en discuter avec vous ` +
      `lors d’un appel ou d’une rencontre.\n\n` +
      `Merci de votre attention,${signature}`,
  };
}

/**
 * Lien mailto: (ouvre Outlook ou l'application de courriel par défaut, destinataire à compléter).
 * Chaque partie est encodée : un « & » ou un saut de ligne dans le texte casserait sinon le lien.
 * @param destinataire Adresse à préremplir ; vide par défaut, l'utilisateur la complète dans son client.
 */
export function lienMailto(courriel: CourrielRelance, destinataire = ''): string {
  return `mailto:${encodeURIComponent(destinataire)}?subject=${encodeURIComponent(courriel.objet)}&body=${encodeURIComponent(courriel.corps)}`;
}
