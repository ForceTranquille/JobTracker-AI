import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';

import { GabaritCv } from '../../../core/models/api.models';
import { ServiceGabaritCv } from '../../../core/services/gabarit-cv.service';
import { Bouton } from '../../../shared/ui/bouton';
import { EtatVide } from '../../../shared/ui/etat-vide';
import { Icone } from '../../../shared/ui/icone';
import { analyserCv, genererDocxCv, imprimerCv, nomFichierCv, telecharger } from './export-cv';
import { ErreurGabarit, remplirGabarit } from './gabarit-cv';

/**
 * CV adapté à l'offre : génération par l'IA à partir du profil, aperçu mis en page, export Word (.docx) et PDF
 * (boîte d'impression du navigateur, « Enregistrer en PDF »). Si un gabarit Word a été téléversé dans le profil,
 * l'export Word le remplit ; la mise en page par défaut reste disponible.
 */
@Component({
  selector: 'app-onglet-cv',
  imports: [Bouton, EtatVide, Icone, RouterLink],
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
        <button
          appBouton
          icone="telecharger"
          type="button"
          [chargement]="exportWord() === 'principal'"
          [disabled]="exportWord() !== null"
          (click)="word()"
        >
          {{ gabarit() ? 'Word (mon gabarit)' : 'Word (.docx)' }}
        </button>
        @if (gabarit()) {
          <button
            appBouton
            variante="fantome"
            icone="telecharger"
            type="button"
            [chargement]="exportWord() === 'defaut'"
            [disabled]="exportWord() !== null"
            (click)="word(false)"
          >
            Word (mise en page par défaut)
          </button>
        }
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
            @case ('coordonnees') {
              <p class="apercu__coordonnees">{{ bloc.texte }}</p>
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
      <p class="indice">
        <app-icone nom="document" />
        @if (gabarit(); as g) {
          <span>
            Le Word suit votre gabarit « {{ g.nomFichier }} ». Le PDF garde la mise en page par défaut : pour un PDF à
            votre style, ouvrez le Word et enregistrez-le en PDF.
          </span>
        } @else {
          <span>Pour garder votre propre mise en page, ajoutez votre gabarit Word dans <a routerLink="/profil">Profil</a>.</span>
        }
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
    .apercu__coordonnees {
      font-size: var(--texte-sm);
      color: var(--couleur-texte-secondaire);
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
  /** Texte du CV adapté (format léger : titres, puces), ou null s'il n'a pas encore été généré. */
  readonly cv = input<string | null>(null);
  /** Génération en cours chez le parent. */
  readonly enCours = input(false);
  /** Intitulé du poste, repris dans le nom du fichier. */
  readonly poste = input<string | null>(null);

  /** Demande de génération ou de régénération du CV. */
  readonly generer = output<void>();
  /** Message d'erreur d'un export, affiché par le parent. Pour un gabarit fautif, il dit quoi corriger. */
  readonly echecExport = output<string>();

  private readonly serviceGabarit = inject(ServiceGabaritCv);

  /** Export Word en cours : avec le bouton principal (gabarit s'il existe) ou la mise en page par défaut. */
  protected readonly exportWord = signal<'principal' | 'defaut' | null>(null);
  /** Gabarit Word du profil, ou null : l'export utilise alors la mise en page par défaut. */
  protected readonly gabarit = signal<GabaritCv | null>(null);
  /** CV découpé en blocs (en-tête, sections, puces) : sert à l'aperçu comme aux deux exports. */
  protected readonly blocs = computed(() => analyserCv(this.cv() ?? ''));

  constructor() {
    // Pour l'affichage seulement : l'état réel est relu au moment de l'export. Sans gabarit ou en cas d'erreur,
    // l'onglet garde la mise en page par défaut.
    this.serviceGabarit
      .obtenir({ silencieux: true })
      .pipe(takeUntilDestroyed(inject(DestroyRef)))
      .subscribe({ next: (gabarit) => this.gabarit.set(gabarit), error: () => this.gabarit.set(null) });
  }

  /**
   * Export Word : avec le gabarit du profil s'il existe (et sauf demande contraire), sinon mise en page par défaut.
   * Le gabarit est relu à chaque export : un fichier ajouté, remplacé ou supprimé depuis l'ouverture de l'onglet
   * est pris en compte.
   */
  protected async word(avecGabarit = true): Promise<void> {
    this.exportWord.set(avecGabarit ? 'principal' : 'defaut');
    try {
      let modele: ArrayBuffer | null = null;
      if (avecGabarit) {
        const gabarit = await firstValueFrom(this.serviceGabarit.obtenir({ silencieux: true }));
        this.gabarit.set(gabarit);
        if (gabarit) {
          modele = await firstValueFrom(this.serviceGabarit.telecharger({ silencieux: true }));
        }
      }
      // Le gabarit a pu être supprimé depuis l'ouverture de l'onglet : on retombe alors sur la mise en page par défaut.
      const blob = modele ? await remplirGabarit(modele, this.blocs()) : await genererDocxCv(this.blocs());
      telecharger(blob, `${nomFichierCv(this.blocs(), this.poste())}.docx`);
    } catch (erreur) {
      this.echecExport.emit(
        erreur instanceof ErreurGabarit
          ? `${erreur.message} Corrigez le gabarit dans Profil, ou exportez avec la mise en page par défaut.`
          : 'Le fichier Word n’a pas pu être créé.',
      );
    } finally {
      this.exportWord.set(null);
    }
  }

  /** Ouvre la boîte d'impression du navigateur avec la mise en page du CV. */
  protected pdf(): void {
    if (!imprimerCv(this.blocs(), nomFichierCv(this.blocs(), this.poste()))) {
      this.echecExport.emit('La fenêtre d’impression a été bloquée par le navigateur.');
    }
  }
}
