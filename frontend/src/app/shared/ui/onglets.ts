import { ChangeDetectionStrategy, Component, ElementRef, inject, input, model } from '@angular/core';

export interface Onglet {
  id: string;
  libelle: string;
  /** Compteur facultatif affiché après le libellé. */
  compteur?: number | null;
}

/**
 * Liste d'onglets (motif ARIA « Tabs », activation automatique) : flèches gauche/droite, Début, Fin.
 * Le panneau associé porte l'id « panneau-<id> » et aria-labelledby « onglet-<id> ».
 */
@Component({
  selector: 'app-onglets',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div role="tablist" [attr.aria-label]="libelle()" class="liste" (keydown)="clavier($event)">
      @for (o of onglets(); track o.id) {
        <button
          type="button"
          role="tab"
          class="onglet"
          [id]="'onglet-' + o.id"
          [attr.aria-selected]="o.id === actif()"
          [attr.aria-controls]="'panneau-' + o.id"
          [attr.tabindex]="o.id === actif() ? 0 : -1"
          (click)="actif.set(o.id)"
        >
          {{ o.libelle }}
          @if (o.compteur !== undefined && o.compteur !== null) {
            <span class="compteur chiffres">{{ o.compteur }}</span>
          }
        </button>
      }
    </div>
  `,
  styles: `
    .liste { display: flex; gap: var(--espace-1); border-bottom: 1px solid var(--couleur-bordure-discrete); overflow-x: auto; }
    .onglet {
      position: relative; display: inline-flex; align-items: center; gap: var(--espace-1-5);
      height: 40px; padding: 0 var(--espace-2); margin-bottom: -1px;
      border: 0; border-bottom: 2px solid transparent; background: none;
      color: var(--couleur-texte-secondaire); font-weight: var(--graisse-moyenne); white-space: nowrap;
      transition: color var(--duree-rapide) var(--courbe-standard);
    }
    .onglet:hover { color: var(--couleur-texte); }
    .onglet[aria-selected='true'] { color: var(--couleur-texte); border-bottom-color: var(--couleur-accent); }
    .onglet:focus-visible { outline-offset: -2px; }
    .compteur {
      min-width: 18px; height: 18px; padding: 0 5px; border-radius: var(--rayon-plein);
      background: var(--couleur-surface-discrete); font-size: var(--texte-xs); line-height: 18px; text-align: center;
    }
  `,
})
export class Onglets {
  private readonly hote = inject<ElementRef<HTMLElement>>(ElementRef);

  readonly onglets = input.required<Onglet[]>();
  readonly libelle = input.required<string>();
  readonly actif = model.required<string>();

  protected clavier(evenement: KeyboardEvent): void {
    const liste = this.onglets();
    const index = liste.findIndex((o) => o.id === this.actif());
    const cibles: Record<string, number> = {
      ArrowRight: (index + 1) % liste.length,
      ArrowLeft: (index - 1 + liste.length) % liste.length,
      Home: 0,
      End: liste.length - 1,
    };
    const cible = cibles[evenement.key];
    if (cible === undefined) {
      return;
    }
    evenement.preventDefault();
    this.actif.set(liste[cible].id);
    this.hote.nativeElement.querySelector<HTMLElement>(`#onglet-${liste[cible].id}`)?.focus();
  }
}
