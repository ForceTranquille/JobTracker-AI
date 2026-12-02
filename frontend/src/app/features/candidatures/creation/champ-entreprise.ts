import { ChangeDetectionStrategy, Component, computed, forwardRef, input, signal } from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';

import { Entreprise } from '../../../core/models/api.models';
import { correspond, normaliser } from '../../../shared/texte';
import { Avatar } from '../../../shared/ui/avatar';
import { Icone } from '../../../shared/ui/icone';
import { ChoixEntreprise } from './service-creation-candidature';

/** Option de la liste. « id » est l'identifiant DOM visé par aria-activedescendant, pas celui de l'entreprise. */
interface OptionEntreprise {
  id: string;
  libelle: string;
  choix: ChoixEntreprise;
  nouvelle: boolean;
}

/**
 * Champ « Entreprise » (motif ARIA combobox + listbox) : choisir une entreprise existante ou saisir
 * un nouveau nom (« Créer « Nom » »). Valeur du contrôle : { id, nom } ou { id: null, nom } ou null.
 * Un nom identique (accents et casse ignorés) à une entreprise existante la sélectionne : pas de doublon.
 */
@Component({
  selector: 'app-champ-entreprise',
  imports: [Avatar, Icone],
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [{ provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => ChampEntreprise), multi: true }],
  template: `
    <div class="conteneur">
      <input
        class="saisie"
        type="text"
        role="combobox"
        autocomplete="off"
        aria-autocomplete="list"
        [id]="idChamp()"
        [attr.aria-expanded]="ouvert()"
        [attr.aria-controls]="idListe()"
        [attr.aria-activedescendant]="ouvert() && actif() ? actif()!.id : null"
        [attr.aria-describedby]="decritPar() || null"
        [attr.aria-invalid]="invalide() ? 'true' : null"
        [attr.aria-required]="true"
        [disabled]="desactive()"
        [value]="texte()"
        placeholder="Rechercher ou saisir un nom"
        (input)="saisir($event)"
        (keydown)="clavier($event)"
        (focus)="ouvert.set(true)"
        (blur)="quitter()"
        (click)="ouvert.set(true)"
      />
      @if (ouvert() && options().length > 0) {
        <ul class="liste" role="listbox" [id]="idListe()" aria-label="Entreprises">
          @for (o of options(); track o.id; let i = $index) {
            <li
              role="option"
              class="option"
              [id]="o.id"
              [class.nouvelle]="o.nouvelle"
              [attr.aria-selected]="i === indexActif()"
              (mousedown)="$event.preventDefault()"
              (click)="choisir(o)"
              (mousemove)="indexActif.set(i)"
            >
              @if (o.nouvelle) {
                <app-icone nom="ajouter" />
                <span>Créer « {{ o.choix.nom }} »</span>
              } @else {
                <app-avatar [nom]="o.libelle" [taille]="20" />
                <span>{{ o.libelle }}</span>
                @if (valeur()?.id === o.choix.id) {
                  <app-icone nom="coche" class="coche" />
                }
              }
            </li>
          }
        </ul>
      }
    </div>
  `,
  styles: `
    .conteneur { position: relative; }
    .liste {
      position: absolute; z-index: 5; top: calc(100% + 4px); left: 0; right: 0;
      max-height: 240px; overflow-y: auto; margin: 0; padding: var(--espace-1); list-style: none;
      border: 1px solid var(--couleur-bordure); border-radius: var(--rayon-md);
      background: var(--couleur-surface-superposee); box-shadow: var(--ombre-superposition);
    }
    .option {
      display: flex; align-items: center; gap: var(--espace-2);
      min-height: 32px; padding: 0 var(--espace-2); border-radius: var(--rayon-sm); cursor: pointer;
    }
    .option[aria-selected='true'] { background: var(--couleur-surface-survol); }
    .nouvelle { color: var(--couleur-accent-texte); font-weight: var(--graisse-moyenne); }
    .coche { margin-left: auto; color: var(--couleur-accent-texte); }
  `,
})
export class ChampEntreprise implements ControlValueAccessor {
  /** Entreprises existantes parmi lesquelles chercher. */
  readonly entreprises = input<Entreprise[]>([]);
  /** Identifiant du champ, fourni par le parent pour que son libellé y soit relié par « for ». */
  readonly idChamp = input.required<string>();
  /** Identifiant de l'aide ou du message d'erreur à lier par aria-describedby (vide : aucun). */
  readonly decritPar = input('');
  /** Le parent décide quand l'erreur est montrée ; le champ ne fait que poser aria-invalid. */
  readonly invalide = input(false);

  /** Texte tapé dans le champ. */
  protected readonly texte = signal('');
  /** Choix courant, qui sert à cocher l'entreprise sélectionnée dans la liste. */
  protected readonly valeur = signal<ChoixEntreprise | null>(null);
  /** Liste affichée ou non. */
  protected readonly ouvert = signal(false);
  /** Option mise en évidence au clavier ou à la souris. Le focus reste dans le champ (aria-activedescendant). */
  protected readonly indexActif = signal(0);
  /** Reflète l'état désactivé du contrôle de formulaire, par exemple pendant la création. */
  protected readonly desactive = signal(false);

  /** Identifiant de la liste, cible d'aria-controls. */
  protected readonly idListe = computed(() => `${this.idChamp()}-liste`);

  /**
   * Jusqu'à huit entreprises qui correspondent au texte, puis l'option « Créer » si aucun nom n'est identique
   * (accents et casse ignorés). On évite ainsi de proposer de créer un doublon.
   */
  protected readonly options = computed<OptionEntreprise[]>(() => {
    const texte = this.texte().trim();
    const existantes = this.entreprises()
      .filter((e) => correspond(texte, e.nom))
      .slice(0, 8)
      .map<OptionEntreprise>((e) => ({
        id: `${this.idChamp()}-option-${e.id}`,
        libelle: e.nom,
        choix: { id: e.id, nom: e.nom },
        nouvelle: false,
      }));
    const exacte = this.entreprises().some((e) => normaliser(e.nom) === normaliser(texte));
    if (texte && !exacte) {
      existantes.push({
        id: `${this.idChamp()}-option-nouvelle`,
        libelle: texte,
        choix: { id: null, nom: texte },
        nouvelle: true,
      });
    }
    return existantes;
  });

  /** Option active ; null si la liste a rétréci sous l'index courant. */
  protected readonly actif = computed(() => this.options()[this.indexActif()] ?? null);

  /** Rappels fournis par les formulaires réactifs. */
  private auChangement: (valeur: ChoixEntreprise | null) => void = () => undefined;
  private auToucher: () => void = () => undefined;

  /** Valeur posée par le formulaire (initialisation ou reset) : le texte affiché suit. */
  writeValue(valeur: ChoixEntreprise | null): void {
    this.valeur.set(valeur);
    this.texte.set(valeur?.nom ?? '');
  }

  /** Branche le rappel de changement du formulaire. */
  registerOnChange(fn: (valeur: ChoixEntreprise | null) => void): void {
    this.auChangement = fn;
  }

  /** Branche le rappel « touché » du formulaire, appelé en quittant le champ. */
  registerOnTouched(fn: () => void): void {
    this.auToucher = fn;
  }

  /** Désactive le champ quand le formulaire le demande. */
  setDisabledState(desactive: boolean): void {
    this.desactive.set(desactive);
  }

  /**
   * Chaque frappe met la valeur à jour sans attendre un choix dans la liste : taper le nom exact d'une
   * entreprise existante la sélectionne, taper un autre nom prépare sa création. Un champ vide donne null (requis).
   */
  protected saisir(evenement: Event): void {
    const texte = (evenement.target as HTMLInputElement).value;
    this.texte.set(texte);
    this.ouvert.set(true);
    this.indexActif.set(0);
    const nom = texte.trim();
    const existante = this.entreprises().find((e) => normaliser(e.nom) === normaliser(nom));
    this.emettre(nom ? (existante ? { id: existante.id, nom: existante.nom } : { id: null, nom }) : null);
  }

  /**
   * Navigation clavier du motif combobox de l'APG : flèches pour parcourir (en boucle), Entrée pour choisir,
   * Échap pour fermer la liste, Tab pour la fermer en laissant le focus avancer.
   */
  protected clavier(evenement: KeyboardEvent): void {
    const total = this.options().length;
    switch (evenement.key) {
      case 'ArrowDown':
        evenement.preventDefault();
        if (!this.ouvert()) {
          this.ouvert.set(true);
        } else if (total > 0) {
          this.indexActif.update((i) => (i + 1) % total);
        }
        break;
      case 'ArrowUp':
        evenement.preventDefault();
        if (total > 0) this.indexActif.update((i) => (i - 1 + total) % total);
        break;
      case 'Enter': {
        // Sans option active, Entrée garde son effet normal et soumet le formulaire.
        const actif = this.actif();
        if (this.ouvert() && actif) {
          evenement.preventDefault();
          this.choisir(actif);
        }
        break;
      }
      case 'Escape':
        if (this.ouvert()) {
          // Ferme la liste sans fermer le dialogue.
          evenement.preventDefault();
          evenement.stopPropagation();
          this.ouvert.set(false);
        }
        break;
      case 'Tab':
        this.ouvert.set(false);
        break;
    }
  }

  /** Retient l'option choisie et ferme la liste. */
  protected choisir(option: OptionEntreprise): void {
    this.texte.set(option.choix.nom);
    this.emettre(option.choix);
    this.ouvert.set(false);
  }

  /** Perte du focus : ferme la liste et marque le champ comme touché, ce qui peut afficher son erreur. */
  protected quitter(): void {
    this.ouvert.set(false);
    this.auToucher();
  }

  /** Met à jour la valeur locale et prévient le formulaire. */
  private emettre(valeur: ChoixEntreprise | null): void {
    this.valeur.set(valeur);
    this.auChangement(valeur);
  }
}
