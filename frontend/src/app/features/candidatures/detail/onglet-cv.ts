import { ChangeDetectionStrategy, Component, computed, input, output, signal } from '@angular/core';

import { Bouton } from '../../../shared/ui/bouton';
import { EtatVide } from '../../../shared/ui/etat-vide';
import { Icone } from '../../../shared/ui/icone';
import { analyserCv, genererDocxCv, imprimerCv, nomFichierCv, telecharger } from './export-cv';

/**
 * CV adapté à l'offre : génération par l'IA à partir du profil, aperçu mis en page, export Word (.docx) et PDF
 * (boîte d'impression du navigateur, « Enregistrer en PDF »).
 */
@Component({
  selector: 'app-onglet-cv',
  imports: [Bouton, EtatVide, Icone],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="commandes">
      <button
        appBouton
        [variante]="cv() ? 'secondaire' : 'primaire'"
        icone="analyser"
        type="button"
        [chargement]="enCours()"
        [disabled]="enCours()"
        (click)="generer.emit()"
      >
        {{ enCours() ? 'Rédaction…' : cv() ? 'Régénérer' : 'Générer le CV adapté' }}
      </button>
      @if (cv()) {
        <button appBouton icone="telecharger" type="button" [chargement]="exportWord()" [disabled]="exportWord()" (click)="word()">
          Word (.docx)
        </button>
        <button appBouton icone="document" type="button" (click)="pdf()">PDF</button>
      }
    </div>

    @if (cv()) {
      <article class="apercu" aria-label="Aperçu du CV adapté">
        @for (bloc of blocs(); track $index) {
          @switch (bloc.type) {
            @case ('nom') {
              <p class="apercu__nom">{{ bloc.texte }}</p>
            }
            @case ('section') {
              <p class="apercu__section">{{ bloc.texte }}</p>
            }
            @case ('puce') {
              <p class="apercu__puce">{{ bloc.texte }}</p>
            }
            @default {
              <p class="apercu__paragraphe">{{ bloc.texte }}</p>
            }
          }
        }
      </article>
      <p class="indice">
        <app-icone nom="info" />Relisez avant d’envoyer : le CV ne reprend que votre profil, mais vérifiez chaque ligne.
        Pour le PDF, choisissez « Enregistrer en PDF » dans la fenêtre d’impression.
      </p>
    } @else if (!enCours()) {
      <app-etat-vide
        icone="document"
        titre="Aucun CV adapté pour l’instant"
        message="L’IA réécrit votre CV pour cette offre : compétences demandées en premier, sans rien inventer. Export en Word ou en PDF."
        [compact]="true"
      />
    }
  `,
  styles: `
    .commandes {
      display: flex;
      flex-wrap: wrap;
      gap: var(--espace-2);
      margin-bottom: var(--espace-5);
    }
    .apercu {
      padding: var(--espace-6);
      border: 1px solid var(--couleur-bordure-discrete);
      border-radius: var(--rayon-lg);
      background: var(--couleur-surface);
      max-width: 72ch;
    }
    .apercu p {
      margin: 0 0 var(--espace-1-5);
    }
    .apercu__nom {
      font-size: var(--texte-xl, 1.375rem);
      font-weight: var(--graisse-demi);
    }
    .apercu__section {
      margin-top: var(--espace-4) !important;
      padding-bottom: var(--espace-1);
      border-bottom: 1px solid var(--couleur-bordure-discrete);
      font-size: var(--texte-sm);
      font-weight: var(--graisse-demi);
      letter-spacing: 0.04em;
      text-transform: uppercase;
      color: var(--couleur-accent-texte);
    }
    .apercu__puce {
      position: relative;
      padding-left: var(--espace-4);
    }
    .apercu__puce::before {
      content: '•';
      position: absolute;
      left: var(--espace-1);
    }
    .indice {
      display: flex;
      gap: var(--espace-1-5);
      margin-top: var(--espace-3);
      max-width: 72ch;
      font-size: var(--texte-sm);
      color: var(--couleur-texte-secondaire);
    }
  `,
})
export class OngletCv {
  readonly cv = input<string | null>(null);
  readonly enCours = input(false);
  /** Intitulé du poste, repris dans le nom du fichier. */
  readonly poste = input<string | null>(null);

  readonly generer = output<void>();
  readonly echecExport = output<string>();

  protected readonly exportWord = signal(false);
  protected readonly blocs = computed(() => analyserCv(this.cv() ?? ''));

  protected async word(): Promise<void> {
    this.exportWord.set(true);
    try {
      const blob = await genererDocxCv(this.blocs());
      telecharger(blob, `${nomFichierCv(this.blocs(), this.poste())}.docx`);
    } catch {
      this.echecExport.emit('Le fichier Word n’a pas pu être créé.');
    } finally {
      this.exportWord.set(false);
    }
  }

  protected pdf(): void {
    if (!imprimerCv(this.blocs(), nomFichierCv(this.blocs(), this.poste()))) {
      this.echecExport.emit('La fenêtre d’impression a été bloquée par le navigateur.');
    }
  }
}
