import { inject } from '@angular/core';
import { CanDeactivateFn } from '@angular/router';
import { Observable } from 'rxjs';

import { ServiceConfirmation } from './ui/service-confirmation';

/** Composant dont les modifications peuvent être perdues en quittant la page. */
export interface AvecModificationsNonEnregistrees {
  /** Vrai si le formulaire diffère de ce qui a été chargé ou enregistré en dernier. */
  aDesModificationsNonEnregistrees(): boolean;
}

/**
 * Demande confirmation avant de quitter une page aux modifications non enregistrées.
 * Seule la page Profil l'utilise pour l'instant, d'où le message qui parle du profil.
 */
export const gardeModificationsNonEnregistrees: CanDeactivateFn<AvecModificationsNonEnregistrees> = (
  composant,
): Observable<boolean> | boolean => {
  // Chaînage optionnel : le composant peut être null si la page n'a jamais fini de se charger.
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
