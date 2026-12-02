import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

import { niveauScore } from './niveau-score';

/** Score compact (« 78 ») coloré selon la plage ; le nom accessible donne « Score 78 sur 100 ». */
@Component({
  selector: 'app-pastille-score',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '[class]': '"niveau-" + niveau()' },
  template: `<span aria-hidden="true" class="chiffres">{{ valeur() }}</span><span class="visuellement-masque">Score {{ valeur() }} sur 100</span>`,
  styles: `
    :host {
      display: inline-flex; align-items: center; justify-content: center;
      min-width: 28px; height: 20px; padding: 0 var(--espace-1-5); border-radius: var(--rayon-sm);
      font-size: var(--texte-xs); font-weight: var(--graisse-demi); line-height: 1;
    }
    :host(.niveau-eleve) { background: var(--succes-fond); color: var(--succes-texte); }
    :host(.niveau-moyen) { background: var(--avertissement-fond); color: var(--avertissement-texte); }
    :host(.niveau-faible) { background: var(--danger-fond); color: var(--danger-texte); }
  `,
})
export class PastilleScore {
  /** Score de 0 à 100. */
  readonly valeur = input.required<number>();
  /** Plage du score, qui choisit la couleur ; le texte masqué garde l'information sans la couleur. */
  protected readonly niveau = computed(() => niveauScore(this.valeur()));
}
