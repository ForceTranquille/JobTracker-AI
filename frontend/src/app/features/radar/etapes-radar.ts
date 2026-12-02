import { DateIso, EvenementRadar } from '../../core/models/api.models';
import { EtapeRadar } from '../../core/models/enums';
import { depuisDateIso, versDateIso } from '../../shared/dates';
import { NomIcone } from '../../shared/ui/icones';

/**
 * Famille visuelle d'une étape dans la timeline : la couleur du jalon dit où en est l'échange avec l'entreprise.
 * « envoi » ce que vous avez envoyé, « echange » ce qui revient, « entretien » et « offre » les moments forts,
 * « refus » la fin, « note » et « statut » le reste.
 */
export type FamilleEtape = 'envoi' | 'echange' | 'entretien' | 'offre' | 'refus' | 'note' | 'statut';

/** Comment une étape s'affiche : libellé complet, libellé court du sélecteur, icône et famille de couleur. */
interface DefinitionEtape {
  libelle: string;
  /** Libellé court du sélecteur. */
  court: string;
  icone: NomIcone;
  famille: FamilleEtape;
}

/**
 * Définition d'affichage de chaque étape du radar. Une relance compte comme un envoi : c'est vous qui écrivez,
 * comme pour le CV ou la lettre.
 */
export const ETAPES: Readonly<Record<EtapeRadar, DefinitionEtape>> = {
  LettreEnvoyee: { libelle: 'Lettre de motivation envoyée', court: 'Lettre', icone: 'envoi', famille: 'envoi' },
  CvEnvoye: { libelle: 'CV envoyé', court: 'CV', icone: 'document', famille: 'envoi' },
  CourrielEnvoye: { libelle: 'Courriel envoyé', court: 'Courriel', icone: 'courriel', famille: 'envoi' },
  Appel: { libelle: 'Appel', court: 'Appel', icone: 'appel', famille: 'echange' },
  Relance: { libelle: 'Relance', court: 'Relance', icone: 'relance', famille: 'envoi' },
  ReponseRecue: { libelle: 'Réponse reçue', court: 'Réponse', icone: 'reponse', famille: 'echange' },
  Entretien: { libelle: 'Entretien', court: 'Entretien', icone: 'calendrier', famille: 'entretien' },
  OffreRecue: { libelle: 'Offre reçue', court: 'Offre', icone: 'offreRecue', famille: 'offre' },
  Refus: { libelle: 'Refus', court: 'Refus', icone: 'refus', famille: 'refus' },
  Note: { libelle: 'Note', court: 'Note', icone: 'note', famille: 'note' },
  ChangementStatut: { libelle: 'Statut', court: 'Statut', icone: 'deplacer', famille: 'statut' },
};

/** Une journée de la timeline : sa date et ses étapes, de la plus récente à la plus ancienne. */
export interface JourChronologie {
  cle: string;
  /** « 2 déc. », avec l'année si elle n'est pas l'année en cours. */
  date: string;
  /** Date complète pour les lecteurs d'écran (« mardi 2 décembre 2026 »). */
  dateLongue: string;
  evenements: EvenementRadar[];
}

const COURT = new Intl.DateTimeFormat('fr-CA', { day: 'numeric', month: 'short' });
const COURT_ANNEE = new Intl.DateTimeFormat('fr-CA', { day: 'numeric', month: 'short', year: 'numeric' });
const LONG = new Intl.DateTimeFormat('fr-CA', { weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' });

/** Date courte : « 2 déc. », ou « 2 déc. 2025 » hors de l'année en cours. */
export function dateCourte(date: Date, maintenant: Date = new Date()): string {
  return (date.getFullYear() === maintenant.getFullYear() ? COURT : COURT_ANNEE).format(date);
}

/** Regroupe les étapes par jour (heure locale), du plus récent au plus ancien. */
export function grouperParJour(evenements: readonly EvenementRadar[], maintenant: Date = new Date()): JourChronologie[] {
  // Les dates UTC ISO se comparent comme des chaînes ; la clé du jour, elle, est calculée en heure locale.
  const tries = [...evenements].sort((a, b) => b.survenuLeUtc.localeCompare(a.survenuLeUtc));
  const jours: JourChronologie[] = [];
  for (const evenement of tries) {
    const date = new Date(evenement.survenuLeUtc);
    const cle = versDateIso(date);
    let jour = jours.at(-1);
    if (jour?.cle !== cle) {
      jour = { cle, date: dateCourte(date, maintenant), dateLongue: LONG.format(date), evenements: [] };
      jours.push(jour);
    }
    jour.evenements.push(evenement);
  }
  return jours;
}

/** Titre d'une étape : « CV envoyé » ; pour un changement de statut, le nouveau statut (« Contactée »). */
export function titreEtape(evenement: EvenementRadar): string {
  if (evenement.etape === 'ChangementStatut') {
    // Description de la forme « À contacter → Contactée » : on garde le nouveau statut.
    const vers = evenement.description?.split('→').at(-1)?.trim();
    return vers ? `Passée à « ${vers} »` : 'Statut modifié';
  }
  return ETAPES[evenement.etape].libelle;
}

/** Échéance de la prochaine étape : « aujourd'hui », « demain », « dans 6 jours », « en retard de 2 jours ». */
export interface Echeance {
  texte: string;
  enRetard: boolean;
}

/**
 * Calcule l'échéance par rapport à aujourd'hui, en jours calendaires (minuit local) : une étape prévue
 * aujourd'hui n'est jamais « en retard », peu importe l'heure.
 * @returns null sans date valide.
 */
export function echeance(le: DateIso | null | undefined, maintenant: Date = new Date()): Echeance | null {
  const date = depuisDateIso(le);
  if (!date) return null;
  const aujourdhui = new Date(maintenant.getFullYear(), maintenant.getMonth(), maintenant.getDate());
  const jours = Math.round((date.getTime() - aujourdhui.getTime()) / 86_400_000);
  if (jours === 0) return { texte: 'aujourd’hui', enRetard: false };
  if (jours === 1) return { texte: 'demain', enRetard: false };
  if (jours > 1) return { texte: `dans ${jours} jours`, enRetard: false };
  if (jours === -1) return { texte: 'en retard d’un jour', enRetard: true };
  return { texte: `en retard de ${-jours} jours`, enRetard: true };
}

/** Prochaine étape proposée après une étape notée (relancer une semaine après un envoi, remercier après un entretien). */
export interface Suggestion {
  action: string;
  le: DateIso;
}

/**
 * Propose la suite d'une étape notée : relance une semaine après un envoi ou une relance, remerciement le
 * lendemain d'un entretien, réponse sous deux jours. Les autres étapes n'appellent pas de suite.
 * @param contact nom du contact, repris dans l'action quand il est connu.
 */
export function suggestionApres(etape: EtapeRadar, contact: string | null, depuis: Date = new Date()): Suggestion | null {
  const dans = (jours: number) => versDateIso(new Date(depuis.getFullYear(), depuis.getMonth(), depuis.getDate() + jours));
  const qui = contact ? ` ${contact}` : '';
  switch (etape) {
    case 'LettreEnvoyee':
    case 'CvEnvoye':
    case 'CourrielEnvoye':
    case 'Relance':
      return { action: contact ? `Relancer${qui}` : 'Relancer l’entreprise', le: dans(7) };
    case 'Entretien':
      return { action: contact ? `Remercier${qui} pour l’entretien` : 'Envoyer un remerciement', le: dans(1) };
    case 'ReponseRecue':
      return { action: 'Répondre', le: dans(2) };
    default:
      return null;
  }
}

/**
 * Date à envoyer pour une étape faite le jour choisi : maintenant si c'est aujourd'hui (l'ordre de la journée est
 * gardé), sinon midi, heure locale, ce jour-là.
 */
export function dateEtape(jour: DateIso, maintenant: Date = new Date()): string {
  if (jour === versDateIso(maintenant)) return maintenant.toISOString();
  const date = depuisDateIso(jour)!;
  date.setHours(12, 0, 0, 0);
  return date.toISOString();
}
