import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

import { Icone } from './icone';
import { NomIcone } from './icones';

/** « primaire » pour l'action principale, « fantome » sans fond ni bordure, « danger » pour une action destructive. */
export type VarianteBouton = 'primaire' | 'secondaire' | 'fantome' | 'danger';
/** Hauteur du bouton ; « lg » agrandit aussi l'icône (20 px au lieu de 16). */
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
  /** Apparence ; « secondaire » par défaut. */
  readonly variante = input<VarianteBouton>('secondaire');
  /** Taille ; « md » par défaut. */
  readonly taille = input<TailleBouton>('md');
  /** Icône avant le libellé (décorative : le texte du bouton porte le sens). */
  readonly icone = input<NomIcone | null>(null);
  /** Icône après le libellé (ex. lien externe, flèche). */
  readonly iconeFin = input<NomIcone | null>(null);
  /** Bouton carré sans texte visible ; un aria-label est alors obligatoire. */
  readonly seuleIcone = input(false);
  /** Occupe toute la largeur du conteneur. */
  readonly bloc = input(false);
  /** Opération en cours : indicateur rotatif et aria-busy. Ne désactive pas le bouton. */
  readonly chargement = input(false);

  /** Taille des icônes, alignée sur la hauteur du bouton. */
  protected readonly tailleIcone = computed(() => (this.taille() === 'lg' ? 20 : 16));
  /** Classes BEM (styles globaux) ; « md » et les options désactivées n'ajoutent aucune classe. */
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
