import { DateIso } from '../core/models/api.models';

/** Convertit une date locale en « yyyy-MM-dd » (format DateOnly de l'API), sans décalage UTC. */
export function versDateIso(date: Date): DateIso {
  const annee = date.getFullYear();
  const mois = String(date.getMonth() + 1).padStart(2, '0');
  const jour = String(date.getDate()).padStart(2, '0');
  return `${annee}-${mois}-${jour}`;
}

/** Convertit « yyyy-MM-dd » en date locale (minuit), ou null. */
export function depuisDateIso(valeur: DateIso | null | undefined): Date | null {
  if (!valeur) {
    return null;
  }
  // Pas de new Date(valeur) : une chaîne « yyyy-MM-dd » y est lue en UTC et donnerait la veille au Québec.
  const [annee, mois, jour] = valeur.split('-').map(Number);
  return new Date(annee, mois - 1, jour);
}

const MINUTE = 60_000;
const HEURE = 60 * MINUTE;
const JOUR = 24 * HEURE;

const FORMAT_JOUR_MOIS = new Intl.DateTimeFormat('fr-CA', { day: 'numeric', month: 'short' });
const FORMAT_JOUR_MOIS_ANNEE = new Intl.DateTimeFormat('fr-CA', { day: 'numeric', month: 'short', year: 'numeric' });

/**
 * Date relative courte, à la manière de Linear : « à l'instant », « il y a 5 min », « il y a 3 h »,
 * « hier », « il y a 3 j », puis la date (« 12 nov. », avec l'année si elle diffère).
 */
export function dateRelative(valeur: string | Date, maintenant: Date = new Date()): string {
  const date = typeof valeur === 'string' ? new Date(valeur) : valeur;
  const ecart = maintenant.getTime() - date.getTime();
  if (Number.isNaN(ecart)) {
    return '';
  }
  if (ecart < MINUTE) {
    return 'à l’instant';
  }
  if (ecart < HEURE) {
    return `il y a ${Math.floor(ecart / MINUTE)} min`;
  }
  if (ecart < JOUR) {
    return `il y a ${Math.floor(ecart / HEURE)} h`;
  }
  const jours = Math.floor(ecart / JOUR);
  if (jours === 1) {
    return 'hier';
  }
  if (jours < 30) {
    return `il y a ${jours} j`;
  }
  return date.getFullYear() === maintenant.getFullYear()
    ? FORMAT_JOUR_MOIS.format(date)
    : FORMAT_JOUR_MOIS_ANNEE.format(date);
}

/** Date du jour + n jours au format « yyyy-MM-dd » (ex. borne min d'un <input type="date">). */
export function dateIsoDans(jours: number, depuis: Date = new Date()): DateIso {
  const date = new Date(depuis.getFullYear(), depuis.getMonth(), depuis.getDate() + jours);
  return versDateIso(date);
}
