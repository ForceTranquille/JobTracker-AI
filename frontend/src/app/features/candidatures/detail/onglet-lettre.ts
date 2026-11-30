import { ChangeDetectionStrategy, Component, effect, input, output, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';

import { Bouton } from '../../../shared/ui/bouton';
import { EtatVide } from '../../../shared/ui/etat-vide';
import { Icone } from '../../../shared/ui/icone';

export const TONS_LETTRE = [
  { valeur: 'formel', libelle: 'Formel' },
  { valeur: 'chaleureux', libelle: 'Chaleureux' },
  { valeur: 'enthousiaste', libelle: 'Enthousiaste' },
] as const;

/**
 * Lettre de motivation : choix du ton, génération par l'IA, lecture, retouche locale avant copie.
 * L'API ne stocke pas les retouches : l'interface le dit clairement.
 */
@Component({
  selector: 'app-onglet-lettre',
  imports: [ReactiveFormsModule, Bouton, EtatVide, Icone],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="commandes">
      <div class="champ ton">
        <label class="champ__libelle" for="lettre-ton">Ton</label>
        <select id="lettre-ton" class="saisie" [formControl]="ton">
          <option [ngValue]="null">Par défaut</option>
          @for (t of tons; track t.valeur) {
            <option [ngValue]="t.valeur">{{ t.libelle }}</option>
          }
        </select>
      </div>
      <button
        appBouton
        [variante]="lettre() ? 'secondaire' : 'primaire'"
        icone="analyser"
        type="button"
        [chargement]="enCours()"
        [disabled]="enCours()"
        (click)="generer.emit(ton.value)"
      >
        {{ enCours() ? 'Rédaction…' : lettre() ? 'Régénérer' : 'Générer la lettre' }}
      </button>
    </div>

    @if (texte(); as contenu) {
      <div class="document">
        <div class="document__barre">
          @if (edition()) {
            <p class="indice">
              <app-icone nom="alerte" />Retouches non enregistrées : copiez le texte une fois prêt.
            </p>
          } @else {
            <p class="indice">{{ mots() }} mots</p>
          }
          <div class="document__actions">
            <button
              appBouton
              variante="fantome"
              taille="sm"
              [icone]="edition() ? 'voir' : 'modifier'"
              type="button"
              [attr.aria-pressed]="edition()"
              (click)="edition.set(!edition())"
            >
              {{ edition() ? 'Aperçu' : 'Retoucher' }}
            </button>
            <button
              appBouton
              taille="sm"
              [icone]="copiee() ? 'coche' : 'copier'"
              type="button"
              (click)="copier()"
            >
              {{ copiee() ? 'Copiée' : 'Copier' }}
            </button>
          </div>
        </div>
        @if (edition()) {
          <label class="visuellement-masque" for="lettre-texte">Lettre de motivation</label>
          <textarea
            id="lettre-texte"
            class="saisie saisie--lecture editeur"
            rows="18"
            [value]="contenu"
            (input)="retoucher($event)"
          ></textarea>
        } @else {
          <article class="texte-lecture lecture" aria-label="Lettre de motivation">
            {{ contenu }}
          </article>
        }
      </div>
      <p class="visuellement-masque" aria-live="polite">
        {{ copiee() ? 'Lettre copiée dans le presse-papiers.' : '' }}
      </p>
    } @else if (!enCours()) {
      <app-etat-vide
        icone="document"
        titre="Aucune lettre pour l’instant"
        message="L’IA rédige une lettre à partir de votre profil et de l’offre. Vous pourrez la retoucher puis la copier."
        [compact]="true"
      />
    }
  `,
  styles: `
    .commandes {
      display: flex;
      flex-wrap: wrap;
      align-items: flex-end;
      gap: var(--espace-3);
      margin-bottom: var(--espace-5);
    }
    .ton {
      width: 200px;
    }
    .document {
      border: 1px solid var(--couleur-bordure-discrete);
      border-radius: var(--rayon-lg);
      background: var(--couleur-surface);
      overflow: hidden;
    }
    .document__barre {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      justify-content: space-between;
      gap: var(--espace-2);
      padding: var(--espace-2) var(--espace-3) var(--espace-2) var(--espace-4);
      border-bottom: 1px solid var(--couleur-bordure-discrete);
    }
    .document__actions {
      display: flex;
      gap: var(--espace-1);
    }
    .indice {
      display: flex;
      align-items: center;
      gap: var(--espace-1-5);
      font-size: var(--texte-sm);
      color: var(--couleur-texte-secondaire);
    }
    .lecture {
      padding: var(--espace-6);
      max-width: 72ch;
    }
    .editeur {
      border: 0;
      border-radius: 0;
      min-height: 420px;
      padding: var(--espace-6);
    }
    .editeur:focus {
      box-shadow: inset 0 0 0 2px var(--couleur-focus);
    }
  `,
})
export class OngletLettre {
  readonly lettre = input<string | null>(null);
  readonly enCours = input(false);
  readonly generer = output<string | null>();
  readonly echecCopie = output<void>();

  protected readonly tons = TONS_LETTRE;
  protected readonly ton = new FormControl<string | null>(null);
  protected readonly texte = signal<string | null>(null);
  protected readonly edition = signal(false);
  protected readonly copiee = signal(false);

  constructor() {
    effect(() => {
      this.texte.set(this.lettre());
      this.edition.set(false);
    });
  }

  protected mots(): number {
    return (this.texte() ?? '').split(/\s+/).filter(Boolean).length;
  }

  protected retoucher(evenement: Event): void {
    this.texte.set((evenement.target as HTMLTextAreaElement).value);
  }

  protected async copier(): Promise<void> {
    try {
      await navigator.clipboard.writeText(this.texte() ?? '');
      this.copiee.set(true);
      setTimeout(() => this.copiee.set(false), 2500);
    } catch {
      this.echecCopie.emit();
    }
  }
}
