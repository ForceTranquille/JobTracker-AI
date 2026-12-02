import { A11yModule } from '@angular/cdk/a11y';
import { CdkConnectedOverlay, CdkOverlayOrigin, ConnectedPosition } from '@angular/cdk/overlay';
import {
  ChangeDetectionStrategy,
  Component,
  Injector,
  afterNextRender,
  computed,
  inject,
  input,
  output,
  signal,
} from '@angular/core';

import { idUnique } from '../../../shared/texte';
import { Icone } from '../../../shared/ui/icone';

/** Choix proposé dans un filtre : la valeur émise et le libellé affiché à l'utilisateur. */
export interface OptionFiltre {
  valeur: string;
  libelle: string;
}

/** Fenêtre ouverte sous le bouton, alignée à gauche ; si elle déborde de l'écran, alignée à droite. */
const POSITIONS: ConnectedPosition[] = [
  { originX: 'start', originY: 'bottom', overlayX: 'start', overlayY: 'top', offsetY: 4 },
  { originX: 'end', originY: 'bottom', overlayX: 'end', overlayY: 'top', offsetY: 4 },
];

/**
 * Filtre à choix multiples : bouton de divulgation (aria-expanded) qui ouvre une fenêtre de cases à cocher
 * natives. Chaque case s'applique tout de suite ; Échap ou un clic à l'extérieur ferme et rend le focus
 * au bouton. Le libellé du bouton dit combien de valeurs sont choisies.
 */
@Component({
  selector: 'app-filtre-multiple',
  imports: [A11yModule, CdkConnectedOverlay, CdkOverlayOrigin, Icone],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <button
      #declencheur
      type="button"
      class="btn btn--sm declencheur"
      [class.actif]="selection().length > 0"
      cdkOverlayOrigin
      #origine="cdkOverlayOrigin"
      [attr.aria-expanded]="ouvert()"
      [attr.aria-controls]="ouvert() ? id : null"
      (click)="ouvert.set(!ouvert())"
    >
      {{ libelle() }}
      @if (selection().length > 0) {
        <span class="nombre chiffres" aria-hidden="true">{{ selection().length }}</span>
        <span class="visuellement-masque">, {{ resumeSelection() }}</span>
      }
      <app-icone nom="chevronBas" [taille]="14" />
    </button>

    <ng-template
      cdkConnectedOverlay
      [cdkConnectedOverlayOrigin]="origine"
      [cdkConnectedOverlayOpen]="ouvert()"
      [cdkConnectedOverlayPositions]="positions"
      (overlayOutsideClick)="fermer(declencheur, $event)"
      (attach)="focaliserPremier()"
      (detach)="ouvert.set(false)"
      (overlayKeydown)="clavier($event, declencheur)"
    >
      <div class="menu fenetre" [id]="id" cdkTrapFocus>
        <fieldset>
          <legend class="menu__titre">{{ libelle() }}</legend>
          @for (o of options(); track o.valeur) {
            <label class="menu__element option">
              <input
                type="checkbox"
                [checked]="selection().includes(o.valeur)"
                (change)="basculer(o.valeur)"
              />
              <span class="option__libelle">{{ o.libelle }}</span>
            </label>
          } @empty {
            <p class="menu__vide">Aucun choix disponible.</p>
          }
        </fieldset>
        @if (selection().length > 0) {
          <div class="pied">
            <button type="button" class="menu__element" (click)="selectionChange.emit([])">
              <app-icone nom="fermer" [taille]="14" />Effacer la sélection
            </button>
          </div>
        }
      </div>
    </ng-template>
  `,
  styles: `
    .declencheur {
      gap: var(--espace-1);
    }
    .declencheur app-icone {
      color: var(--couleur-texte-secondaire);
    }
    .declencheur.actif {
      --btn-fond: var(--couleur-accent-discret);
      --btn-fond-survol: var(--couleur-accent-discret-survol);
      --btn-texte: var(--couleur-accent-texte);
      --btn-bordure: var(--couleur-accent);
    }
    .declencheur.actif app-icone {
      color: inherit;
    }
    .nombre {
      min-width: 16px;
      height: 16px;
      padding: 0 4px;
      border-radius: var(--rayon-plein);
      background: var(--couleur-accent);
      color: var(--couleur-sur-accent);
      font-size: 11px;
      line-height: 16px;
      text-align: center;
    }
    .fenetre {
      min-width: 220px;
      max-height: min(360px, 60vh);
      overflow-y: auto;
    }
    .option {
      cursor: pointer;
    }
    .option__libelle {
      overflow: hidden;
      text-overflow: ellipsis;
      white-space: nowrap;
    }
    .option:has(input:focus-visible) {
      background: var(--couleur-surface-survol);
      box-shadow: inset 0 0 0 2px var(--couleur-focus);
    }
    .option input:focus-visible {
      outline: none;
    }
    .pied {
      margin-top: var(--espace-1);
      padding-top: var(--espace-1);
      border-top: 1px solid var(--couleur-bordure-discrete);
    }
  `,
})
export class FiltreMultiple {
  /** Nom du filtre, repris dans le bouton et comme légende du groupe de cases. */
  readonly libelle = input.required<string>();
  /** Choix offerts. Une liste vide affiche « Aucun choix disponible. » */
  readonly options = input.required<OptionFiltre[]>();
  /** Valeurs cochées. La sélection n'est pas copiée localement : le parent reste la source de vérité. */
  readonly selection = input<readonly string[]>([]);
  /**
   * Émet la nouvelle sélection complète à chaque case cochée ou décochée,
   * ou une liste vide pour « Effacer la sélection ».
   */
  readonly selectionChange = output<string[]>();

  private readonly injecteur = inject(Injector);

  /** Identifiant de la fenêtre, relié au bouton par aria-controls. */
  protected readonly id = idUnique('filtre');
  /** Fenêtre ouverte ou non ; reflété dans aria-expanded. */
  protected readonly ouvert = signal(false);
  /** Positions de repli de la fenêtre, exposées au gabarit. */
  protected readonly positions = POSITIONS;

  /**
   * Libellés choisis, lus seulement par les lecteurs d'écran : la pastille du bouton n'affiche que leur nombre.
   * Une valeur sans option correspondante (entreprise supprimée, par exemple) est lue telle quelle.
   */
  protected readonly resumeSelection = computed(() => {
    const libelles = new Map(this.options().map((o) => [o.valeur, o.libelle]));
    return this.selection()
      .map((v) => libelles.get(v) ?? v)
      .join(', ');
  });

  /** Coche ou décoche une valeur et émet la sélection obtenue, sans attendre de bouton « Appliquer ». */
  protected basculer(valeur: string): void {
    const actuelle = this.selection();
    this.selectionChange.emit(
      actuelle.includes(valeur) ? actuelle.filter((v) => v !== valeur) : [...actuelle, valeur],
    );
  }

  /**
   * Place le focus sur la première case à l'ouverture, pour que l'utilisateur au clavier arrive dans la fenêtre.
   * On attend le rendu suivant parce que le contenu de l'overlay n'existe pas encore au moment de l'événement attach.
   */
  protected focaliserPremier(): void {
    afterNextRender(
      () => document.getElementById(this.id)?.querySelector<HTMLElement>('input, button')?.focus(),
      { injector: this.injecteur },
    );
  }

  /** Ferme la fenêtre sur un clic à l'extérieur. */
  protected fermer(declencheur: HTMLElement, evenement: MouseEvent): void {
    // Un clic sur le bouton lui-même le rebascule : ne pas fermer deux fois.
    if (!declencheur.contains(evenement.target as Node)) {
      this.ouvert.set(false);
    }
  }

  /** Échap ferme la fenêtre et rend le focus au bouton, sinon il se perdrait dans le document (WCAG 2.4.3). */
  protected clavier(evenement: KeyboardEvent, declencheur: HTMLElement): void {
    if (evenement.key === 'Escape') {
      evenement.preventDefault();
      this.ouvert.set(false);
      declencheur.focus();
    }
  }
}
