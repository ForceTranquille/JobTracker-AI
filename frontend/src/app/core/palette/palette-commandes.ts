import { DialogRef } from '@angular/cdk/dialog';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  computed,
  effect,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';

import { Icone } from '../../shared/ui/icone';
import { Commande, filtrerCommandes } from './commandes';
import { ServiceCommandes } from './service-commandes';

/**
 * Palette de commandes (Ctrl/⌘ + K), motif ARIA « combobox » avec liste déroulante toujours visible :
 * le focus reste dans le champ, aria-activedescendant désigne l'option active.
 *   ↑ / ↓  option précédente / suivante (en boucle)   Entrée  exécuter   Échap  fermer
 * Le dialogue CDK piège le focus et le rend à l'élément d'origine à la fermeture.
 */
@Component({
  selector: 'app-palette-commandes',
  imports: [Icone],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h2 class="visuellement-masque" id="titre-palette">Palette de commandes</h2>
    <div class="recherche">
      <app-icone nom="recherche" [taille]="20" />
      <input
        class="champ"
        type="text"
        role="combobox"
        aria-autocomplete="list"
        aria-expanded="true"
        aria-controls="palette-liste"
        aria-label="Rechercher une commande, une candidature ou une offre"
        placeholder="Rechercher ou aller à…"
        autocomplete="off"
        spellcheck="false"
        [attr.aria-activedescendant]="idActif()"
        [value]="requete()"
        (input)="saisir($event)"
        (keydown)="clavier($event)"
      />
      <kbd aria-hidden="true">Échap</kbd>
    </div>

    <ul class="liste" id="palette-liste" role="listbox" aria-label="Résultats">
      @for (g of groupes(); track g.groupe) {
        <li role="presentation">
          <div class="groupe" [id]="'palette-groupe-' + $index" role="presentation">
            {{ g.groupe }}
          </div>
          <ul role="group" [attr.aria-labelledby]="'palette-groupe-' + $index">
            @for (c of g.commandes; track c.id) {
              <li
                role="option"
                class="option"
                [id]="'palette-' + c.id"
                [attr.aria-selected]="c.id === actif()?.id"
                (mousemove)="survoler(c)"
                (click)="executer(c)"
              >
                <app-icone [nom]="c.icone" />
                <span class="libelle">{{ c.libelle }}</span>
                @if (c.detail) {
                  <span class="detail">{{ c.detail }}</span>
                }
                @if (c.id === actif()?.id) {
                  <app-icone nom="entree" class="entree" />
                }
              </li>
            }
          </ul>
        </li>
      } @empty {
        <li role="presentation" class="aucun">Aucun résultat pour « {{ requete() }} ».</li>
      }
    </ul>

    <div class="pied" aria-hidden="true">
      <span><kbd>↑</kbd><kbd>↓</kbd> naviguer</span>
      <span><kbd>Entrée</kbd> ouvrir</span>
      @if (chargement()) {
        <span>Chargement des candidatures et des offres…</span>
      }
    </div>
    <p class="visuellement-masque" aria-live="polite">{{ annonce() }}</p>
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      width: 100%;
      max-height: min(560px, calc(100vh - 96px));
    }
    .recherche {
      display: flex;
      align-items: center;
      gap: var(--espace-3);
      padding: 0 var(--espace-4);
      border-bottom: 1px solid var(--couleur-bordure-discrete);
      color: var(--couleur-texte-secondaire);
    }
    .champ {
      flex: 1;
      min-width: 0;
      height: 52px;
      border: 0;
      background: transparent;
      font-size: var(--texte-md);
      color: var(--couleur-texte);
    }
    .champ::placeholder {
      color: var(--couleur-texte-attenue);
    }
    .champ:focus-visible {
      outline: none;
    }
    .liste {
      flex: 1;
      overflow-y: auto;
      margin: 0;
      padding: var(--espace-2);
      list-style: none;
    }
    .liste ul {
      margin: 0;
      padding: 0;
      list-style: none;
    }
    .groupe {
      padding: var(--espace-2) var(--espace-2) var(--espace-1);
      font-size: var(--texte-xs);
      font-weight: var(--graisse-moyenne);
      color: var(--couleur-texte-secondaire);
    }
    .option {
      display: flex;
      align-items: center;
      gap: var(--espace-3);
      min-height: 36px;
      padding: 0 var(--espace-2);
      border-radius: var(--rayon-sm);
      color: var(--couleur-texte);
      cursor: pointer;
    }
    .option app-icone {
      color: var(--couleur-texte-secondaire);
    }
    .option[aria-selected='true'] {
      background: var(--couleur-surface-survol);
      box-shadow: inset 2px 0 0 var(--couleur-accent);
    }
    .option[aria-selected='true'] app-icone {
      color: var(--couleur-texte);
    }
    .libelle {
      flex: 0 1 auto;
      min-width: 0;
      overflow: hidden;
      text-overflow: ellipsis;
      white-space: nowrap;
    }
    .detail {
      flex: 1 1 auto;
      min-width: 0;
      overflow: hidden;
      text-overflow: ellipsis;
      white-space: nowrap;
      font-size: var(--texte-sm);
      color: var(--couleur-texte-secondaire);
    }
    .entree {
      margin-left: auto;
    }
    .aucun {
      padding: var(--espace-8) var(--espace-4);
      text-align: center;
      color: var(--couleur-texte-secondaire);
    }
    .pied {
      display: flex;
      flex-wrap: wrap;
      gap: var(--espace-4);
      padding: var(--espace-2) var(--espace-4);
      border-top: 1px solid var(--couleur-bordure-discrete);
      font-size: var(--texte-xs);
      color: var(--couleur-texte-secondaire);
    }
    .pied span {
      display: inline-flex;
      align-items: center;
      gap: var(--espace-1);
    }
  `,
})
export class PaletteCommandes {
  private readonly reference = inject(DialogRef);
  private readonly source = inject(ServiceCommandes);
  private readonly hote = inject<ElementRef<HTMLElement>>(ElementRef);

  /** Texte saisi dans le champ. */
  protected readonly requete = signal('');
  /** Vrai tant que candidatures et offres ne sont pas chargées ; les commandes fixes sont déjà utilisables. */
  protected readonly chargement = signal(true);
  private readonly fixes = signal<Commande[]>(this.source.commandesFixes());
  private readonly recherche = signal<Commande[]>([]);
  // Index dans la liste aplatie (tous groupes confondus), pour que ↑ / ↓ traversent les groupes.
  private readonly indexActif = signal(0);

  /** Résultats filtrés et regroupés, recalculés à chaque frappe. */
  protected readonly groupes = computed(() =>
    filtrerCommandes([...this.fixes(), ...this.recherche()], this.requete()),
  );
  private readonly aplaties = computed(() => this.groupes().flatMap((g) => g.commandes));
  /** Option mise en évidence, exécutée par Entrée. */
  protected readonly actif = computed<Commande | null>(
    () => this.aplaties()[this.indexActif()] ?? null,
  );
  /** Id DOM de l'option active, lié à aria-activedescendant du champ. */
  protected readonly idActif = computed(() => {
    const actif = this.actif();
    return actif ? `palette-${actif.id}` : null;
  });
  /**
   * Nombre de résultats lu par la région aria-live : le focus ne quitte jamais le champ,
   * un lecteur d'écran n'aurait sinon aucun retour sur l'effet de la saisie.
   * Vide quand la requête est vide, pour ne rien annoncer à l'ouverture.
   */
  protected readonly annonce = computed(() => {
    const n = this.aplaties().length;
    return this.requete().trim() === ''
      ? ''
      : n === 0
        ? 'Aucun résultat'
        : `${n} résultat${n > 1 ? 's' : ''}`;
  });

  constructor() {
    this.source
      .chargerRecherche()
      .pipe(takeUntilDestroyed(inject(DestroyRef)))
      .subscribe((resultats) => {
        this.recherche.set(resultats);
        this.chargement.set(false);
      });

    // Garde l'option active visible pendant la navigation au clavier.
    effect(() => {
      const id = this.idActif();
      if (id) {
        this.hote.nativeElement.ownerDocument
          .getElementById(id)
          ?.scrollIntoView?.({ block: 'nearest' });
      }
    });
  }

  /** Nouvelle requête : la première option redevient active, l'ancien index n'a plus de sens. */
  protected saisir(evenement: Event): void {
    this.requete.set((evenement.target as HTMLInputElement).value);
    this.indexActif.set(0);
  }

  /** Navigation clavier du motif combobox ; le focus reste dans le champ pendant tout ce temps. */
  protected clavier(evenement: KeyboardEvent): void {
    const total = this.aplaties().length;
    // preventDefault : ↑ / ↓ déplaceraient sinon le curseur dans le champ, et Entrée pourrait soumettre.
    switch (evenement.key) {
      case 'ArrowDown':
        evenement.preventDefault();
        if (total > 0) this.indexActif.update((i) => (i + 1) % total);
        break;
      case 'ArrowUp':
        evenement.preventDefault();
        if (total > 0) this.indexActif.update((i) => (i - 1 + total) % total);
        break;
      case 'Enter': {
        evenement.preventDefault();
        const actif = this.actif();
        if (actif) this.executer(actif);
        break;
      }
      case 'Escape':
        evenement.preventDefault();
        this.reference.close();
        break;
    }
  }

  /**
   * La souris suit le même index que le clavier : une seule option active à la fois.
   * Écouté sur mousemove plutôt que mouseenter, pour qu'un défilement au clavier sous un
   * pointeur immobile ne vole pas la sélection.
   */
  protected survoler(commande: Commande): void {
    const index = this.aplaties().findIndex((c) => c.id === commande.id);
    if (index >= 0 && index !== this.indexActif()) {
      this.indexActif.set(index);
    }
  }

  /** Exécute une commande choisie au clic ou à l'Entrée. */
  protected executer(commande: Commande): void {
    // Fermer d'abord : le focus revient au déclencheur, puis la commande peut ouvrir un dialogue ou naviguer.
    this.reference.close(commande.id);
    commande.executer();
  }
}
