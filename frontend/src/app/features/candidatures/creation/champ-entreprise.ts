import { ChangeDetectionStrategy, Component, computed, forwardRef, input, signal } from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';

import { Entreprise } from '../../../core/models/api.models';
import { correspond, normaliser } from '../../../shared/texte';
import { Avatar } from '../../../shared/ui/avatar';
import { Icone } from '../../../shared/ui/icone';
import { ChoixEntreprise } from './service-creation-candidature';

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
  readonly entreprises = input<Entreprise[]>([]);
  readonly idChamp = input.required<string>();
  readonly decritPar = input('');
  readonly invalide = input(false);

  protected readonly texte = signal('');
  protected readonly valeur = signal<ChoixEntreprise | null>(null);
  protected readonly ouvert = signal(false);
  protected readonly indexActif = signal(0);
  protected readonly desactive = signal(false);

  protected readonly idListe = computed(() => `${this.idChamp()}-liste`);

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

  protected readonly actif = computed(() => this.options()[this.indexActif()] ?? null);

  private auChangement: (valeur: ChoixEntreprise | null) => void = () => undefined;
  private auToucher: () => void = () => undefined;

  writeValue(valeur: ChoixEntreprise | null): void {
    this.valeur.set(valeur);
    this.texte.set(valeur?.nom ?? '');
  }

  registerOnChange(fn: (valeur: ChoixEntreprise | null) => void): void {
    this.auChangement = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.auToucher = fn;
  }

  setDisabledState(desactive: boolean): void {
    this.desactive.set(desactive);
  }

  protected saisir(evenement: Event): void {
    const texte = (evenement.target as HTMLInputElement).value;
    this.texte.set(texte);
    this.ouvert.set(true);
    this.indexActif.set(0);
    const nom = texte.trim();
    const existante = this.entreprises().find((e) => normaliser(e.nom) === normaliser(nom));
    this.emettre(nom ? (existante ? { id: existante.id, nom: existante.nom } : { id: null, nom }) : null);
  }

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

  protected choisir(option: OptionEntreprise): void {
    this.texte.set(option.choix.nom);
    this.emettre(option.choix);
    this.ouvert.set(false);
  }

  protected quitter(): void {
    this.ouvert.set(false);
    this.auToucher();
  }

  private emettre(valeur: ChoixEntreprise | null): void {
    this.valeur.set(valeur);
    this.auChangement(valeur);
  }
}
