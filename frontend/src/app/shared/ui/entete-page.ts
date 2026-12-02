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
      gap: var(--espace-4); margin-bottom: var(--espace-8);
    }
    .textes { min-width: 0; flex: 1 1 320px; }
    .titre { font-size: var(--texte-2xl); font-weight: var(--graisse-forte); letter-spacing: var(--approche-grand-titre); line-height: 1.12; outline: none; }
    .description { margin-top: var(--espace-1-5); max-width: 68ch; font-size: var(--texte-md); color: var(--couleur-texte-secondaire); }
    .actions { display: flex; flex-wrap: wrap; gap: var(--espace-2); }
    .actions:empty { display: none; }
    @media (max-width: 640px) { :host { margin-bottom: var(--espace-6); } .titre { font-size: 1.75rem; } }
  `,
})
export class EntetePage {
  /** Texte du h1 ; la coquille y place le focus après chaque changement de page (data-titre-page). */
  readonly titre = input.required<string>();
  /** Phrase d'introduction sous le titre ; rien n'est rendu si elle est vide. */
  readonly description = input('');
}
