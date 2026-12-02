import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/**
 * Conteneur de section : bordure fine, ombre très douce. Titre facultatif (niveau de titre réglable)
 * et zone d'actions projetée avec l'attribut « actions ».
 *   <app-carte titre="Relances dues" [niveau]="2"><button actions …/> contenu </app-carte>
 */
@Component({
  selector: 'app-carte',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (titre()) {
      <header class="entete">
        <div class="titres">
          @switch (niveau()) {
            @case (3) { <h3 class="titre" [id]="idTitre() || null">{{ titre() }}</h3> }
            @default { <h2 class="titre" [id]="idTitre() || null">{{ titre() }}</h2> }
          }
          @if (description()) {
            <p class="description">{{ description() }}</p>
          }
        </div>
        <ng-content select="[actions]" />
      </header>
    }
    <div class="corps" [class.sans-marge]="sansMarge()">
      <ng-content />
    </div>
  `,
  styles: `
    :host {
      display: block; min-width: 0;
      border: 1px solid var(--couleur-bordure-discrete);
      border-radius: var(--rayon-lg);
      background: var(--couleur-surface);
      box-shadow: var(--ombre-sm);
    }
    .entete {
      display: flex; align-items: center; justify-content: space-between; gap: var(--espace-3);
      min-height: 52px; padding: var(--espace-4) var(--espace-5) 0;
    }
    .titres { min-width: 0; }
    .titre { font-size: var(--texte-md); font-weight: var(--graisse-demi); letter-spacing: var(--approche-titre); }
    .description { margin-top: 2px; font-size: var(--texte-base); color: var(--couleur-texte-secondaire); }
    .corps { padding: var(--espace-3) var(--espace-5) var(--espace-5); }
    .corps.sans-marge { padding: var(--espace-1) 0 var(--espace-1); }
  `,
})
export class Carte {
  /** Sans titre, l'en-tête (et donc la zone d'actions) n'est pas rendu. */
  readonly titre = input('');
  /** Sous-titre affiché sous le titre. */
  readonly description = input('');
  /** Niveau du titre (h2 ou h3), à choisir selon la hiérarchie de la page, pas selon l'apparence. */
  readonly niveau = input<2 | 3>(2);
  /** Id posé sur le titre, pour un aria-labelledby dans le contenu (ex. une section ou une liste). */
  readonly idTitre = input('');
  /** Retire les marges du corps, pour une liste ou un tableau qui va d'un bord à l'autre. */
  readonly sansMarge = input(false);
}
