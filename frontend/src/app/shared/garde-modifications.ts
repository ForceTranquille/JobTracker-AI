import { inject } from '@angular/core';
import { CanDeactivateFn } from '@angular/router';
import { Observable } from 'rxjs';

import { ServiceConfirmation } from './ui/service-confirmation';

/** Composant dont les modifications peuvent être perdues en quittant la page. */
export interface AvecModificationsNonEnregistrees {
  aDesModificationsNonEnregistrees(): boolean;
}

/** Demande confirmation avant de quitter une page aux modifications non enregistrées. */
export const gardeModificationsNonEnregistrees: CanDeactivateFn<AvecModificationsNonEnregistrees> = (
  composant,
): Observable<boolean> | boolean => {
  if (!composant?.aDesModificationsNonEnregistrees?.()) {
    return true;
  }
  return inject(ServiceConfirmation).confirmer({
    titre: 'Quitter sans enregistrer ?',
    message: 'Vos modifications du profil seront perdues.',
    libelleConfirmer: 'Quitter sans enregistrer',
    libelleAnnuler: 'Rester sur la page',
    danger: true,
  });
};
