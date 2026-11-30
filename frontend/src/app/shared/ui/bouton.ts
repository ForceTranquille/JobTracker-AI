import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

import { Icone } from './icone';
import { NomIcone } from './icones';

export type VarianteBouton = 'primaire' | 'secondaire' | 'fantome' | 'danger';
export type TailleBouton = 'sm' | 'md' | 'lg';

/**
 * Bouton du système de conception, posé sur un <button> ou un <a> natif (sémantique et clavier natifs).
 *   <button appBouton variante="primaire" icone="ajouter">Nouvelle candidature</button>
 * « seuleIcone » : bouton carré ; fournir alors un aria-label.
 * « chargement » : remplace l'icône par un indicateur et pose aria-busy (désactivez le bouton vous-même).
 */
@Component({
  selector: 'button[appBouton], a[appBouton]',
  imports: [Icone],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '[class]': 'classes()',
    '[attr.aria-busy]': 'chargement() ? "true" : null',
  },
  template: `
    @if (chargement()) {
      <app-icone nom="chargement" class="tourne" [taille]="tailleIcone()" />
    } @else if (icone(); as nom) {
      <app-icone [nom]="nom" [taille]="tailleIcone()" />
    }
    <ng-content />
    @if (iconeFin(); as nom) {
      <app-icone [nom]="nom" [taille]="tailleIcone()" />
    }
  `,
})
export class Bouton {
  readonly variante = input<VarianteBouton>('secondaire');
  readonly taille = input<TailleBouton>('md');
  readonly icone = input<NomIcone | null>(null);
  readonly iconeFin = input<NomIcone | null>(null);
  readonly seuleIcone = input(false);
  readonly bloc = input(false);
  readonly chargement = input(false);

  protected readonly tailleIcone = computed(() => (this.taille() === 'lg' ? 20 : 16));
  protected readonly classes = computed(() =>
    [
      'btn',
      `btn--${this.variante()}`,
      this.taille() !== 'md' ? `btn--${this.taille()}` : '',
      this.seuleIcone() ? 'btn--icone' : '',
      this.bloc() ? 'btn--bloc' : '',
    ]
      .filter(Boolean)
      .join(' '),
  );
}
