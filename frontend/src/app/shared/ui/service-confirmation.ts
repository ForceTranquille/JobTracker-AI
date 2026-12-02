import { Dialog } from '@angular/cdk/dialog';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';

import { DialogueConfirmation, DonneesConfirmation } from './dialogue-confirmation';

/** Demande une confirmation ; émet true si l'utilisateur confirme, false sinon (Annuler, Échap, clic hors). */
@Injectable({ providedIn: 'root' })
export class ServiceConfirmation {
  private readonly dialogue = inject(Dialog);

  /**
   * Le dialogue s'ouvre dès l'appel, même sans abonné ; l'observable émet une seule fois, à la fermeture.
   * Le focus initial va sur « Annuler » et revient à l'élément d'origine ensuite.
   */
  confirmer(donnees: DonneesConfirmation): Observable<boolean> {
    return this.dialogue
      .open<boolean, DonneesConfirmation>(DialogueConfirmation, {
        data: donnees,
        role: 'alertdialog',
        ariaLabelledBy: 'titre-confirmation',
        ariaDescribedBy: 'message-confirmation',
        panelClass: 'dialogue-panneau',
        backdropClass: 'dialogue-fond',
        width: '440px',
        autoFocus: '[data-annuler]',
        restoreFocus: true,
      })
      // Échap et le clic hors du dialogue ferment avec undefined : ramené à false.
      .closed.pipe(map((resultat) => resultat === true));
  }
}
