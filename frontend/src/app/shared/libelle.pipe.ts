import { Pipe, PipeTransform } from '@angular/core';

import {
  LIBELLES_IMPORTANCE,
  LIBELLES_MODE_TRAVAIL,
  LIBELLES_STATUT,
  LIBELLES_TYPE_EMPLOI,
} from './libelles';

// Le statut radar n'y figure pas : les pages du radar lisent LIBELLES_STATUT_RADAR directement.
const TABLES = {
  statut: LIBELLES_STATUT,
  typeEmploi: LIBELLES_TYPE_EMPLOI,
  modeTravail: LIBELLES_MODE_TRAVAIL,
  importance: LIBELLES_IMPORTANCE,
} as const;

/** Table de libellés à utiliser, deuxième argument du pipe. */
export type TypeLibelle = keyof typeof TABLES;

/** Affiche le libellé français d'une valeur d'énumération : {{ statut | libelle: 'statut' }}. */
@Pipe({ name: 'libelle' })
export class LibellePipe implements PipeTransform {
  /** Chaîne vide si la valeur manque ; une valeur inconnue (ajoutée côté API) s'affiche brute plutôt que vide. */
  transform(valeur: string | null | undefined, type: TypeLibelle): string {
    if (!valeur) {
      return '';
    }
    return (TABLES[type] as Record<string, string>)[valeur] ?? valeur;
  }
}
