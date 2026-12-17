import {
  Candidature,
  EntrepriseRadar,
  OffreEmploi,
  OffreFonctionPublique,
} from '../../core/models/api.models';
import { StatutCandidature } from '../../core/models/enums';
import { versDateIso } from '../../shared/dates';
import { LIBELLES_STATUT } from '../../shared/libelles';
import { NomIcone } from '../../shared/ui/icones';
import { ETAPES } from '../radar/etapes-radar';

/** Les trois volets de la recherche d'emploi suivis par l'historique. */
export type Volet = 'candidatures' | 'fonctionPublique' | 'radar';

export const LIBELLES_VOLET: Record<Volet, string> = {
  candidatures: 'Candidatures',
  fonctionPublique: 'Fonction publique',
  radar: 'Radar d’embauche',
};

/** Une démarche datée, quel que soit son volet. */
export interface Demarche {
  id: string;
  volet: Volet;
  /** Instant de la démarche (ISO, UTC). */
  le: string;
  /** Ce qui s'est passé (« Postulée », « CV envoyé », « Candidature déposée »). */
  action: string;
  /** Sur quoi (« Développeur .NET · Desjardins »). */
  sujet: string;
  icone: NomIcone;
  /** Lien vers la fiche, s'il y en a une. */
  lien: string | null;
}

/** Icône d'un changement de statut de candidature. */
const ICONE_STATUT: Record<StatutCandidature, NomIcone> = {
  Brouillon: 'note',
  Postulee: 'envoi',
  Entrevue: 'appel',
  Offre: 'offreRecue',
  Acceptee: 'reussi',
  Refusee: 'refus',
  Abandonnee: 'fermer',
};

/**
 * Toutes les démarches, la plus récente d'abord : changements de statut des candidatures, étapes notées au
 * radar (sans les changements de statut ajoutés par l'application, déjà visibles autrement) et offres de la
 * fonction publique ajoutées ou envoyées.
 */
export function historique(
  candidatures: readonly Candidature[],
  offres: readonly OffreEmploi[],
  entreprises: ReadonlyMap<string, string>,
  favoris: readonly EntrepriseRadar[],
  offresPubliques: readonly OffreFonctionPublique[],
): Demarche[] {
  const parOffre = new Map(offres.map((o) => [o.id, o]));
  const demarches: Demarche[] = [];

  for (const c of candidatures) {
    const offre = parOffre.get(c.offreEmploiId);
    const sujet = [offre?.titre ?? 'Offre inconnue', offre ? entreprises.get(offre.entrepriseId) : null]
      .filter(Boolean)
      .join(' · ');
    for (const e of c.historique) {
      demarches.push({
        id: `c-${c.id}-${e.survenuLeUtc}-${e.nouveauStatut}`,
        volet: 'candidatures',
        le: e.survenuLeUtc,
        action: e.ancienStatut === null ? 'Candidature créée' : LIBELLES_STATUT[e.nouveauStatut],
        sujet,
        icone: e.ancienStatut === null ? 'ajouter' : ICONE_STATUT[e.nouveauStatut],
        lien: `/candidatures/${c.id}`,
      });
    }
  }

  for (const f of favoris) {
    for (const e of f.evenements ?? []) {
      if (e.automatique) continue;
      demarches.push({
        id: `r-${e.id}`,
        volet: 'radar',
        le: e.survenuLeUtc,
        action: ETAPES[e.etape].libelle,
        sujet: f.nom,
        icone: ETAPES[e.etape].icone,
        lien: '/radar',
      });
    }
  }

  for (const o of offresPubliques) {
    const sujet = `${o.titre} · ${o.organisme}`;
    demarches.push({
      id: `p-${o.id}-ajout`,
      volet: 'fonctionPublique',
      le: o.ajouteeLeUtc,
      action: o.source === 'AlerteCourriel' ? 'Reçue par alerte' : 'Offre ajoutée',
      sujet,
      icone: o.source === 'AlerteCourriel' ? 'courriel' : 'ajouter',
      lien: '/fonction-publique',
    });
    if (o.dateCandidature) {
      demarches.push({
        id: `p-${o.id}-envoi`,
        volet: 'fonctionPublique',
        // Midi local : la date seule ne dit pas l'heure, et midi reste le même jour dans tous les fuseaux du Québec.
        le: `${o.dateCandidature}T17:00:00Z`,
        action: 'Candidature déposée',
        sujet,
        icone: 'envoi',
        lien: '/fonction-publique',
      });
    }
  }

  return demarches.sort((a, b) => b.le.localeCompare(a.le));
}

/** Nombre de démarches d'une semaine, par volet. */
export interface Semaine {
  /** Lundi de la semaine (AAAA-MM-JJ). */
  lundi: string;
  candidatures: number;
  fonctionPublique: number;
  radar: number;
  total: number;
}

/** Lundi (date locale) de la semaine qui contient cette date. */
export function lundiDe(date: Date): Date {
  const lundi = new Date(date.getFullYear(), date.getMonth(), date.getDate());
  lundi.setDate(lundi.getDate() - ((lundi.getDay() + 6) % 7));
  return lundi;
}

/** Démarches des dernières semaines, de la plus ancienne à la semaine en cours. */
export function activiteParSemaine(demarches: readonly Demarche[], maintenant: Date, nombre = 8): Semaine[] {
  const courant = lundiDe(maintenant);
  const semaines: Semaine[] = [];
  for (let i = nombre - 1; i >= 0; i--) {
    const lundi = new Date(courant);
    lundi.setDate(courant.getDate() - 7 * i);
    semaines.push({ lundi: versDateIso(lundi), candidatures: 0, fonctionPublique: 0, radar: 0, total: 0 });
  }
  const index = new Map(semaines.map((s, i) => [s.lundi, i]));
  for (const d of demarches) {
    const i = index.get(versDateIso(lundiDe(new Date(d.le))));
    if (i === undefined) continue;
    semaines[i][d.volet] += 1;
    semaines[i].total += 1;
  }
  return semaines;
}

/** Une marche de l'entonnoir : combien de démarches ont atteint cette étape. */
export interface Marche {
  libelle: string;
  nombre: number;
  /** Part de la première marche, en %. */
  part: number;
}

const AVEC_REPONSE: readonly StatutCandidature[] = ['Entrevue', 'Offre', 'Acceptee', 'Refusee'];
const AVEC_ENTREVUE: readonly StatutCandidature[] = ['Entrevue', 'Offre', 'Acceptee'];

/**
 * Entonnoir de la recherche : candidatures envoyées (privé et fonction publique), réponses, entrevues, offres.
 * Une candidature compte à chaque étape qu'elle a atteinte, même si elle a été refusée ensuite : on lit son
 * historique, pas seulement son statut actuel.
 */
export function entonnoir(candidatures: readonly Candidature[], offresPubliques: readonly OffreFonctionPublique[]): Marche[] {
  const atteint = (c: Candidature, statuts: readonly StatutCandidature[]) =>
    statuts.includes(c.statut) || c.historique.some((e) => statuts.includes(e.nouveauStatut));
  // Une candidature qui a reçu une réponse a forcément été envoyée, même sans date d'envoi notée.
  const envoyees = candidatures.filter((c) => c.dateCandidature || atteint(c, AVEC_REPONSE)).length
    + offresPubliques.filter((o) => o.statut === 'CandidatureEnvoyee').length;
  const reponses = candidatures.filter((c) => atteint(c, AVEC_REPONSE)).length;
  const entrevues = candidatures.filter((c) => atteint(c, AVEC_ENTREVUE)).length;
  const offres = candidatures.filter((c) => atteint(c, ['Offre', 'Acceptee'])).length;
  const part = (n: number) => (envoyees === 0 ? 0 : Math.min(100, Math.round((n / envoyees) * 100)));
  return [
    { libelle: 'Candidatures envoyées', nombre: envoyees, part: envoyees === 0 ? 0 : 100 },
    { libelle: 'Réponses reçues', nombre: reponses, part: part(reponses) },
    { libelle: 'Entrevues', nombre: entrevues, part: part(entrevues) },
    { libelle: 'Offres reçues', nombre: offres, part: part(offres) },
  ];
}

/** Libellé court d'une semaine : « 14 déc. ». */
export function libelleSemaine(lundi: string): string {
  const [a, m, j] = lundi.split('-').map(Number);
  return new Date(a, m - 1, j).toLocaleDateString('fr-CA', { day: 'numeric', month: 'short' });
}
