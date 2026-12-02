import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

import { StatutCandidature } from '../../core/models/enums';
import { LIBELLES_STATUT } from '../libelles';

/** Statut de candidature : point de couleur + libellé (la couleur n'est jamais seule porteuse du sens). */
@Component({
  selector: 'app-pastille-statut',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '[class]': 'classes()' },
  template: `<span class="point" aria-hidden="true"></span>{{ libelle() }}`,
  styles: `
    :host {
      display: inline-flex; align-items: center; gap: var(--espace-1-5);
      height: 22px; padding: 0 var(--espace-2); border-radius: var(--rayon-plein);
      font-size: var(--texte-xs); font-weight: var(--graisse-moyenne); line-height: 1; white-space: nowrap;
      background: var(--fond); color: var(--texte);
    }
    :host(.nu) { height: auto; padding: 0; background: none; color: inherit; font-size: inherit; }
    .point { width: 8px; height: 8px; border-radius: 50%; background: var(--point); flex: none; }
  `,
})
export class PastilleStatut {
  /** Statut à afficher. */
  readonly statut = input.required<StatutCandidature>();
  /** « nu » : point + texte sans fond (en-têtes de colonnes). */
  readonly nu = input(false);

  /** Libellé français du statut. */
  protected readonly libelle = computed(() => LIBELLES_STATUT[this.statut()]);
  /** « statut--<valeur> » choisit les jetons --fond, --texte et --point définis dans les styles globaux. */
  protected readonly classes = computed(() => `statut statut--${this.statut().toLowerCase()}${this.nu() ? ' nu' : ''}`);
}
