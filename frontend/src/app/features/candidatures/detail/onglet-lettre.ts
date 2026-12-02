import { ChangeDetectionStrategy, Component, effect, input, output, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';

import { Bouton } from '../../../shared/ui/bouton';
import { EtatVide } from '../../../shared/ui/etat-vide';
import { Icone } from '../../../shared/ui/icone';
import { genererDocxLettre, imprimerLettre, nomFichierLettre } from './export-lettre';
import { telecharger } from './export-cv';

/** Tons proposés. Les valeurs sont envoyées telles quelles à l'API, qui les glisse dans la consigne de l'IA. */
export const TONS_LETTRE = [
  { valeur: 'formel', libelle: 'Formel' },
  { valeur: 'chaleureux', libelle: 'Chaleureux' },
  { valeur: 'enthousiaste', libelle: 'Enthousiaste' },
] as const;

/**
 * Lettre de motivation : choix du ton, génération par l'IA, lecture, retouche locale, copie et téléchargement en
 * Word (.docx) ou en PDF (texte affiché, retouches comprises). L'API ne stocke pas les retouches : l'interface le
 * dit clairement.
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
            <button
              appBouton
              taille="sm"
              icone="telecharger"
              type="button"
              [chargement]="exportWord()"
              [disabled]="exportWord()"
              (click)="word()"
            >
              Word<span class="visuellement-masque"> (.docx)</span>
            </button>
            <button appBouton taille="sm" icone="document" type="button" (click)="pdf()">PDF</button>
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
      <p class="indice indice--bas">Pour le PDF, choisissez « Enregistrer en PDF » dans la fenêtre d’impression.</p>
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
      flex-wrap: wrap;
      gap: var(--espace-1);
    }
    .indice--bas {
      margin-top: var(--espace-2);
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
  /** Lettre reçue du parent (enregistrée ou fraîchement générée). Une nouvelle valeur écrase les retouches locales. */
  readonly lettre = input<string | null>(null);
  /** Génération en cours chez le parent. */
  readonly enCours = input(false);
  /** Demande de génération, avec le ton choisi (null : ton par défaut). */
  readonly generer = output<string | null>();
  /** Le presse-papiers a refusé la copie. */
  readonly echecCopie = output<void>();
  /** Intitulé du poste et entreprise, pour le nom du fichier téléchargé. */
  readonly poste = input<string | null>(null);
  /** Entreprise, pour le nom du fichier téléchargé. */
  readonly entreprise = input<string | null>(null);
  /** Message d'erreur d'un export Word ou PDF, affiché par le parent. */
  readonly echecExport = output<string>();

  /** Tons exposés au gabarit. */
  protected readonly tons = TONS_LETTRE;
  /** Ton choisi ; null pour le ton par défaut. */
  protected readonly ton = new FormControl<string | null>(null);
  /** Texte affiché, retouches comprises. C'est lui qui est copié et exporté, pas la version du serveur. */
  protected readonly texte = signal<string | null>(null);
  /** Mode retouche (zone de texte) ou mode lecture. */
  protected readonly edition = signal(false);
  /** Vrai quelques secondes après une copie réussie ; alimente aussi le message aria-live. */
  protected readonly copiee = signal(false);
  /** Génération du .docx en cours (la bibliothèque est chargée à la demande, ce qui peut prendre un moment). */
  protected readonly exportWord = signal(false);

  /** À chaque nouvelle lettre du parent, on repart du texte reçu en mode lecture. */
  constructor() {
    effect(() => {
      this.texte.set(this.lettre());
      this.edition.set(false);
    });
  }

  /** Nombre de mots, affiché pendant la retouche pour garder la lettre courte. */
  protected mots(): number {
    return (this.texte() ?? '').split(/\s+/).filter(Boolean).length;
  }

  /** Retouche locale seulement : rien n'est envoyé à l'API. */
  protected retoucher(evenement: Event): void {
    this.texte.set((evenement.target as HTMLTextAreaElement).value);
  }

  /** Télécharge la lettre en Word. Le bouton reste en chargement jusqu'à la fin, même en cas d'erreur. */
  protected async word(): Promise<void> {
    this.exportWord.set(true);
    try {
      const blob = await genererDocxLettre(this.texte() ?? '');
      telecharger(blob, `${nomFichierLettre(this.poste(), this.entreprise())}.docx`);
    } catch {
      this.echecExport.emit('Le fichier Word n’a pas pu être créé.');
    } finally {
      this.exportWord.set(false);
    }
  }

  /**
   * Ouvre la boîte d'impression du navigateur, d'où l'on choisit « Enregistrer en PDF ».
   * Si le cadre d'impression ne peut pas être créé, on le signale.
   */
  protected pdf(): void {
    if (!imprimerLettre(this.texte() ?? '', nomFichierLettre(this.poste(), this.entreprise()))) {
      this.echecExport.emit('La fenêtre d’impression n’a pas pu s’ouvrir.');
    }
  }

  /** Copie le texte affiché, retouches comprises. */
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
