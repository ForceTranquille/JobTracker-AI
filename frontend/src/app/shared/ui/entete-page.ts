import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/**
 * En-tête de page : titre (h1, focalisable par programme après une navigation), description,
 * et actions projetées avec l'attribut « actions ».
 */
@Component({
  selector: 'app-entete-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="textes">
      <ng-content select="[surtitre]" />
      <h1 class="titre" tabindex="-1" data-titre-page>{{ titre() }}</h1>
      @if (description()) {
        <p class="description">{{ description() }}</p>
      }
      <ng-content select="[meta]" />
    </div>
    <div class="actions"><ng-content select="[actions]" /></div>
  `,
  styles: `
    :host {
      display: flex; flex-wrap: wrap; align-items: flex-end; justify-content: space-between;
      gap: var(--espace-4); margin-bottom: var(--espace-6);
    }
    .textes { min-width: 0; flex: 1 1 320px; }
    .titre { font-size: var(--texte-xl); font-weight: var(--graisse-demi); letter-spacing: var(--approche-grand-titre); outline: none; }
    .description { margin-top: var(--espace-1); max-width: 68ch; color: var(--couleur-texte-secondaire); }
    .actions { display: flex; flex-wrap: wrap; gap: var(--espace-2); }
    .actions:empty { display: none; }
    @media (max-width: 640px) { .titre { font-size: var(--texte-lg); } }
  `,
})
export class EntetePage {
  readonly titre = input.required<string>();
  readonly description = input('');
}
