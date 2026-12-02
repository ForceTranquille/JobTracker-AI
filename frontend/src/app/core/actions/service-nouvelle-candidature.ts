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

  /**
   * Ouvre le dialogue, sauf s'il l'est déjà : un double clic pendant le chargement du composant
   * n'en empile pas un second.
   */
  async ouvrir(): Promise<void> {
    if (this.ouvert) {
      return;
    }
    // Le drapeau est levé avant l'import dynamique, qui peut prendre un moment sur un réseau lent.
    this.ouvert = true;
    try {
      // Import dynamique : le formulaire de création reste hors du paquet initial.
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
      // Échec du chargement (déploiement remplacé, réseau coupé) : on permet un nouvel essai.
      this.ouvert = false;
    }
  }
}
