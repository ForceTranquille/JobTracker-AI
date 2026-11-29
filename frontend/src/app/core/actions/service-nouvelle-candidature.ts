import { Dialog } from '@angular/cdk/dialog';
import { Injectable, inject } from '@angular/core';

/**
 * Ouvre le dialogue « Nouvelle candidature » (création en une étape) depuis n'importe où :
 * barre haute, palette de commandes, Kanban, tableau de bord. Le composant est chargé à la demande.
 */
@Injectable({ providedIn: 'root' })
export class ServiceNouvelleCandidature {
  private readonly dialogue = inject(Dialog);
  private ouvert = false;

  async ouvrir(): Promise<void> {
    if (this.ouvert) {
      return;
    }
    this.ouvert = true;
    try {
      const { DialogueNouvelleCandidature } = await import(
        '../../features/candidatures/creation/dialogue-nouvelle-candidature'
      );
      const reference = this.dialogue.open(DialogueNouvelleCandidature, {
        ariaLabelledBy: 'titre-nouvelle-candidature',
        panelClass: 'dialogue-panneau',
        backdropClass: 'dialogue-fond',
        width: '640px',
        autoFocus: 'first-tabbable',
        restoreFocus: true,
      });
      reference.closed.subscribe(() => (this.ouvert = false));
    } catch {
      this.ouvert = false;
    }
  }
}
