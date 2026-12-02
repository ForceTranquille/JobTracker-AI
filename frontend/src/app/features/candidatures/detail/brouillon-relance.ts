import { ChangeDetectionStrategy, Component, computed, input, output, signal } from '@angular/core';

import { Bouton } from '../../../shared/ui/bouton';
import { CourrielRelance, lienMailto } from './courriel-relance';

/** Brouillon du courriel de relance : objet et texte prêts à copier, ou à ouvrir dans Outlook. */
@Component({
  selector: 'app-brouillon-relance',
  imports: [Bouton],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (courriel(); as c) {
      <details class="repli" [open]="ouvert()">
        <summary>{{ ouvert() ? 'Relance à faire : brouillon prêt' : 'Voir le brouillon' }}</summary>
      <div class="brouillon">
        <p class="objet"><span class="libelle">Objet</span>{{ c.objet }}</p>
        <p class="corps">{{ c.corps }}</p>
      </div>
      <div class="commandes">
        <a appBouton variante="primaire" iconeFin="lienExterne" [href]="mailto()">Ouvrir dans le courriel</a>
        <button appBouton [icone]="copie() ? 'coche' : 'copier'" type="button" (click)="copier()">
          {{ copie() ? 'Copié' : 'Copier' }}
        </button>
      </div>
      <p class="aide">Ajoutez l’adresse de la personne qui recrute, relisez, puis envoyez.</p>
      </details>
    }
  `,
  styles: `
    summary {
      margin-bottom: var(--espace-3);
      color: var(--couleur-accent-texte);
      font-weight: var(--graisse-moyenne);
      cursor: pointer;
    }
    summary:focus-visible {
      outline: var(--focus-anneau);
      outline-offset: var(--focus-decalage);
      border-radius: var(--rayon-sm);
    }
    .brouillon {
      padding: var(--espace-4);
      border: 1px solid var(--couleur-bordure-discrete);
      border-radius: var(--rayon-lg);
      background: var(--couleur-surface);
      max-width: 72ch;
    }
    .objet {
      display: flex;
      gap: var(--espace-2);
      margin-bottom: var(--espace-3);
      padding-bottom: var(--espace-3);
      border-bottom: 1px solid var(--couleur-bordure-discrete);
      font-weight: var(--graisse-demi);
    }
    .libelle {
      color: var(--couleur-texte-secondaire);
      font-weight: var(--graisse-normale);
    }
    .corps {
      font-size: var(--texte-md);
      line-height: var(--interligne-lecture);
      white-space: pre-line;
    }
    .commandes {
      display: flex;
      flex-wrap: wrap;
      gap: var(--espace-2);
      margin-top: var(--espace-3);
    }
    .aide {
      margin-top: var(--espace-2);
      font-size: var(--texte-sm);
      color: var(--couleur-texte-secondaire);
    }
  `,
})
export class BrouillonRelance {
  /** Courriel à afficher ; null masque tout le composant (relance sans objet pour ce statut). */
  readonly courriel = input<CourrielRelance | null>(null);
  /** Ouvert d'office quand la relance est due ; replié sinon, pour ne pas encombrer l'Aperçu. */
  readonly ouvert = input(false);
  /** Le presse-papiers est refusé (contexte non sécurisé, permission) : le parent affiche l'erreur. */
  readonly echecCopie = output<void>();

  /** Vrai pendant deux secondes après une copie réussie, le temps d'afficher « Copié ». */
  protected readonly copie = signal(false);
  /** Lien mailto: sans destinataire : l'adresse de la personne qui recrute n'est pas connue de l'application. */
  protected readonly mailto = computed(() => {
    const c = this.courriel();
    return c ? lienMailto(c) : '';
  });

  /** Copie l'objet et le texte d'un seul bloc, prêts à coller dans n'importe quel client de courriel. */
  protected async copier(): Promise<void> {
    const c = this.courriel();
    if (!c) return;
    try {
      await navigator.clipboard.writeText(`Objet : ${c.objet}\n\n${c.corps}`);
      this.copie.set(true);
      setTimeout(() => this.copie.set(false), 2000);
    } catch {
      this.echecCopie.emit();
    }
  }
}
