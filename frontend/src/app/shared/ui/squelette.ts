import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

/**
 * Squelette de chargement. Annonce « Chargement… » une fois (role="status") ; les barres sont décoratives.
 * Le reflet animé est coupé si l'utilisateur préfère réduire les animations.
 */
@Component({
  selector: 'app-squelette',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { role: 'status' },
  template: `
    <span class="visuellement-masque">{{ libelle() }}</span>
    @for (largeur of largeurs(); track $index) {
      <span class="barre" aria-hidden="true" [style.width]="largeur" [style.height.px]="hauteur()"></span>
    }
  `,
  styles: `
    :host { display: flex; flex-direction: column; gap: var(--espace-2); }
    .barre {
      display: block; border-radius: var(--rayon-sm);
      background: linear-gradient(90deg, var(--squelette-fond) 0%, var(--squelette-reflet) 50%, var(--squelette-fond) 100%);
      background-size: 200% 100%;
      animation: reflet 1.4s ease-in-out infinite;
    }
    @keyframes reflet { from { background-position: 100% 0; } to { background-position: -100% 0; } }
    @media (prefers-reduced-motion: reduce) { .barre { animation: none; background: var(--squelette-fond); } }
  `,
})
export class Squelette {
  /** Nombre de barres. */
  readonly lignes = input(3);
  /** Hauteur de chaque barre, en pixels. */
  readonly hauteur = input(12);
  /** Texte annoncé aux lecteurs d'écran ; à préciser quand plusieurs zones chargent en même temps. */
  readonly libelle = input('Chargement…');
  /**
   * Largeurs variées (100 %, 88 %, 76 %…) et dernière ligne à 60 % : l'aspect d'un vrai paragraphe
   * plutôt qu'un bloc uniforme. Une ligne unique reste pleine largeur.
   */
  protected readonly largeurs = computed(() =>
    Array.from({ length: this.lignes() }, (_, i) => (i === this.lignes() - 1 && i > 0 ? '60%' : `${100 - (i % 3) * 12}%`)),
  );
}
