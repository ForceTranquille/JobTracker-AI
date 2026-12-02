import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** Couleur sémantique du badge ; chaque ton a sa paire de jetons fond / texte vérifiée en contraste AA. */
export type TonBadge = 'neutre' | 'accent' | 'succes' | 'avertissement' | 'danger' | 'info';

/** Étiquette compacte (fond discret + texte fort, contraste AA). */
@Component({
  selector: 'app-badge',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '[class]': '"badge badge--" + ton()' },
  template: `<ng-content />`,
  styles: `
    :host {
      display: inline-flex; align-items: center; gap: var(--espace-1);
      height: 20px; padding: 0 var(--espace-1-5); border-radius: var(--rayon-sm);
      font-size: var(--texte-xs); font-weight: var(--graisse-moyenne); line-height: 1; white-space: nowrap;
    }
    :host(.badge--neutre) { background: var(--couleur-surface-discrete); color: var(--couleur-texte-secondaire); }
    :host(.badge--accent) { background: var(--couleur-accent-discret); color: var(--couleur-accent-texte); }
    :host(.badge--succes) { background: var(--succes-fond); color: var(--succes-texte); }
    :host(.badge--avertissement) { background: var(--avertissement-fond); color: var(--avertissement-texte); }
    :host(.badge--danger) { background: var(--danger-fond); color: var(--danger-texte); }
    :host(.badge--info) { background: var(--info-fond); color: var(--info-texte); }
  `,
})
export class Badge {
  /** Ton du badge ; « neutre » par défaut. */
  readonly ton = input<TonBadge>('neutre');
}
