import { Dialog, DialogRef } from '@angular/cdk/dialog';
import { Injectable, inject } from '@angular/core';

import { PaletteCommandes } from './palette-commandes';

/** Ouvre (ou referme) la palette de commandes. Un seul exemplaire à la fois. */
@Injectable({ providedIn: 'root' })
export class ServicePalette {
  private readonly dialogue = inject(Dialog);
  private reference: DialogRef<unknown, PaletteCommandes> | null = null;

  /** Ctrl/⌘ + K ouvre la palette ; le même raccourci la referme si elle est déjà ouverte. */
  basculer(): void {
    if (this.reference) {
      this.reference.close();
      return;
    }
    this.reference = this.dialogue.open(PaletteCommandes, {
      ariaLabelledBy: 'titre-palette',
      panelClass: ['dialogue-panneau', 'dialogue-panneau--palette'],
      backdropClass: 'dialogue-fond',
      width: '640px',
      autoFocus: 'input',
      restoreFocus: true,
      // Échap est géré par le champ (motif combobox) ; le CDK ferme aussi sur Échap par défaut.
    });
    this.reference.closed.subscribe(() => (this.reference = null));
  }
}
