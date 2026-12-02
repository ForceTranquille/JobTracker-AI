import { ChangeDetectionStrategy, Component, input } from '@angular/core';

import { Icone } from './icone';
import { NomIcone } from './icones';

/**
 * État vide ou d'erreur : icône, une phrase, puis l'action projetée (bouton « Réessayer », CTA…).
 * En variante « erreur », le bloc est annoncé (role="alert").
 */
@Component({
  selector: 'app-etat-vide',
  imports: [Icone],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '[class.erreur]': 'variante() === "erreur"',
    '[class.compact]': 'compact()',
    '[attr.role]': 'variante() === "erreur" ? "alert" : null',
  },
  template: `
    <span class="pastille" aria-hidden="true"><app-icone [nom]="icone()" [taille]="compact() ? 16 : 20" /></span>
    <p class="titre">{{ titre() }}</p>
    @if (message()) {
      <p class="message">{{ message() }}</p>
    }
    <div class="actions"><ng-content /></div>
  `,
  styles: `
    :host {
      display: flex; flex-direction: column; align-items: center; text-align: center;
      gap: var(--espace-2); padding: var(--espace-12) var(--espace-6);
    }
    :host(.compact) { padding: var(--espace-6) var(--espace-4); gap: var(--espace-1-5); }
    .pastille {
      display: grid; place-items: center; width: 40px; height: 40px; margin-bottom: var(--espace-2);
      border: 1px solid var(--couleur-bordure); border-radius: var(--rayon-md);
      background: var(--couleur-surface); color: var(--couleur-texte-secondaire); box-shadow: var(--ombre-xs);
    }
    :host(.compact) .pastille { width: 32px; height: 32px; margin-bottom: var(--espace-1); }
    :host(.erreur) .pastille { color: var(--danger-texte); border-color: transparent; background: var(--danger-fond); }
    .titre { font-weight: var(--graisse-demi); font-size: var(--texte-md); }
    :host(.compact) .titre { font-size: var(--texte-base); }
    .message { max-width: 44ch; color: var(--couleur-texte-secondaire); }
    .actions { display: flex; flex-wrap: wrap; justify-content: center; gap: var(--espace-2); margin-top: var(--espace-2); }
    .actions:empty { display: none; }
  `,
})
export class EtatVide {
  /** Icône décorative de la pastille. */
  readonly icone = input<NomIcone>('vide');
  /** Phrase principale (« Aucune candidature pour l'instant »). */
  readonly titre = input.required<string>();
  /** Précision ou piste pour en sortir ; rien n'est rendu si elle est vide. */
  readonly message = input('');
  /** « erreur » colore la pastille en rouge et fait annoncer le bloc immédiatement. */
  readonly variante = input<'vide' | 'erreur'>('vide');
  /** Marges et pastille réduites, pour un état vide dans une carte plutôt qu'en pleine page. */
  readonly compact = input(false);
}
