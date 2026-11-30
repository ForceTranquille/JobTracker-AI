import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

import { LIBELLES_NIVEAU, niveauScore } from './niveau-score';

const RAYON = 52;
const CIRCONFERENCE = 2 * Math.PI * RAYON;

/**
 * Anneau de score (SVG) : arc proportionnel à la valeur, nombre en chiffres tabulaires, libellé.
 * L'ensemble est une image nommée (« Correspondance : 78 sur 100, élevée ») ; le texte interne est masqué
 * aux lecteurs d'écran pour éviter une double lecture.
 */
@Component({
  selector: 'app-anneau-score',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    role: 'img',
    '[attr.aria-label]': 'nomAccessible()',
    '[class]': '"niveau-" + niveau()',
    '[style.width.px]': 'taille()',
    '[style.height.px]': 'taille()',
  },
  template: `
    <svg viewBox="0 0 120 120" aria-hidden="true" focusable="false">
      <circle class="piste" cx="60" cy="60" [attr.r]="rayon" />
      <circle
        class="arc"
        cx="60"
        cy="60"
        [attr.r]="rayon"
        [attr.stroke-dasharray]="circonference"
        [attr.stroke-dashoffset]="decalage()"
      />
    </svg>
    <span class="centre" aria-hidden="true">
      <span class="valeur chiffres">{{ valeurBornee() }}</span>
      <span class="libelle">{{ libelle() }}</span>
    </span>
  `,
  styles: `
    :host { position: relative; display: inline-grid; place-items: center; flex: none; }
    svg { position: absolute; inset: 0; width: 100%; height: 100%; transform: rotate(-90deg); }
    circle { fill: none; stroke-width: 8; }
    .piste { stroke: var(--couleur-surface-discrete); }
    .arc { stroke-linecap: round; transition: stroke-dashoffset 700ms var(--courbe-sortie); }
    :host(.niveau-eleve) .arc { stroke: var(--succes-plein); }
    :host(.niveau-moyen) .arc { stroke: var(--avertissement-plein); }
    :host(.niveau-faible) .arc { stroke: var(--danger-plein); }
    .centre { position: relative; display: flex; flex-direction: column; align-items: center; gap: 2px; }
    .valeur { font-size: var(--texte-2xl); font-weight: var(--graisse-demi); letter-spacing: var(--approche-grand-titre); line-height: 1; }
    .libelle { font-size: var(--texte-xs); color: var(--couleur-texte-secondaire); }
  `,
})
export class AnneauScore {
  readonly valeur = input.required<number>();
  readonly taille = input(132);
  readonly libelle = input('Correspondance');

  protected readonly rayon = RAYON;
  protected readonly circonference = CIRCONFERENCE;
  protected readonly valeurBornee = computed(() => Math.max(0, Math.min(100, Math.round(this.valeur()))));
  protected readonly niveau = computed(() => niveauScore(this.valeurBornee()));
  protected readonly decalage = computed(() => CIRCONFERENCE * (1 - this.valeurBornee() / 100));
  protected readonly nomAccessible = computed(
    () => `${this.libelle()} : ${this.valeurBornee()} sur 100, ${LIBELLES_NIVEAU[this.niveau()].toLowerCase()}`,
  );
}
