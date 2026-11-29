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
  const [annee, mois, jour] = valeur.split('-').map(Number);
  return new Date(annee, mois - 1, jour);
}
