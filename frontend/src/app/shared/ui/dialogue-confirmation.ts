import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';

import { Bouton } from './bouton';
import { Icone } from './icone';

/** Contenu du dialogue de confirmation, passé en DIALOG_DATA. */
export interface DonneesConfirmation {
  titre: string;
  message: string;
  /** Verbe d'action précis (« Quitter sans enregistrer ») plutôt qu'un « OK » ambigu. */
  libelleConfirmer: string;
  /** « Annuler » par défaut. */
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
  /** Textes et variante fournis par ServiceConfirmation. */
  protected readonly donnees = inject<DonneesConfirmation>(DIALOG_DATA);
  /** Fermé avec true (confirmer) ou false (annuler) ; Échap et le fond ferment sans valeur. */
  protected readonly reference = inject<DialogRef<boolean>>(DialogRef);
}
