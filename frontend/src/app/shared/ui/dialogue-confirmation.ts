import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';

import { Bouton } from './bouton';
import { Icone } from './icone';

export interface DonneesConfirmation {
  titre: string;
  message: string;
  libelleConfirmer: string;
  libelleAnnuler?: string;
  /** Action destructive ou irréversible : bouton rouge, icône d'avertissement. */
  danger?: boolean;
}

/**
 * Confirmation (role="alertdialog"). Le focus initial va sur « Annuler » : une validation
 * involontaire au clavier ne déclenche jamais l'action. Échap ferme et vaut « Annuler ».
 */
@Component({
  selector: 'app-dialogue-confirmation',
  imports: [Bouton, Icone],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="dialogue__entete">
      <div class="titres">
        @if (donnees.danger) {
          <span class="icone-danger" aria-hidden="true"><app-icone nom="avertissement" [taille]="20" /></span>
        }
        <div>
          <h2 id="titre-confirmation">{{ donnees.titre }}</h2>
          <p id="message-confirmation">{{ donnees.message }}</p>
        </div>
      </div>
    </div>
    <div class="dialogue__pied">
      <button appBouton type="button" (click)="reference.close(false)" data-annuler>{{ donnees.libelleAnnuler ?? 'Annuler' }}</button>
      <button appBouton type="button" [variante]="donnees.danger ? 'danger' : 'primaire'" (click)="reference.close(true)">
        {{ donnees.libelleConfirmer }}
      </button>
    </div>
  `,
  styles: `
    .titres { display: flex; gap: var(--espace-3); }
    .icone-danger {
      display: grid; place-items: center; flex: none; width: 36px; height: 36px;
      border-radius: var(--rayon-md); background: var(--danger-fond); color: var(--danger-texte);
    }
  `,
})
export class DialogueConfirmation {
  protected readonly donnees = inject<DonneesConfirmation>(DIALOG_DATA);
  protected readonly reference = inject<DialogRef<boolean>>(DialogRef);
}
