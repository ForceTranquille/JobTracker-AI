import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';

import { CompetenceAApprendre } from '../../core/models/api.models';
import { ServiceCompetences } from '../../core/services/competences.service';
import { pluriel } from '../../shared/texte';
import { Bouton } from '../../shared/ui/bouton';
import { EntetePage } from '../../shared/ui/entete-page';
import { EtatVide } from '../../shared/ui/etat-vide';
import { Squelette } from '../../shared/ui/squelette';

/** État du chargement de la liste. */
type Etat = 'chargement' | 'pret' | 'erreur';

/** Compétences absentes du profil, classées selon le nombre d'offres qui les demandent. */
@Component({
  selector: 'app-page-competences',
  imports: [RouterLink, Bouton, EntetePage, EtatVide, Squelette],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-entete-page
      titre="Compétences à apprendre"
      description="Les compétences demandées par vos candidatures en cours et absentes de votre profil. Commencez par le haut de la liste : c’est là que l’effort rapporte le plus."
    />

    @switch (etat()) {
      @case ('chargement') {
        <app-squelette [lignes]="6" [hauteur]="20" libelle="Chargement des compétences…" />
      }
      @case ('erreur') {
        <app-etat-vide
          variante="erreur"
          icone="horsLigne"
          titre="Impossible de charger les compétences"
          message="Vérifiez que l’API est démarrée, puis réessayez."
        >
          <button appBouton icone="rafraichir" type="button" (click)="charger()">Réessayer</button>
        </app-etat-vide>
      }
      @default {
        @if (lignes().length === 0) {
          <app-etat-vide
            icone="apprendre"
            titre="Rien à apprendre pour l’instant"
            message="Cette liste se remplit quand vos candidatures ont un score : les manques détectés y sont regroupés."
          >
            <a appBouton routerLink="/candidatures">Voir mes candidatures</a>
          </app-etat-vide>
        } @else {
          <ol class="classement">
            @for (c of lignes(); track c.nom; let i = $index) {
              <li class="ligne">
                <span class="rang chiffres" aria-hidden="true">{{ i + 1 }}</span>
                <span class="nom">{{ c.nom }}</span>
                <span class="barre" aria-hidden="true"
                  ><span [style.width.%]="c.pourcentage"></span
                ></span>
                <span class="nombre chiffres">{{ c.texte }}</span>
              </li>
            }
          </ol>
          <p class="note">Le nombre indique combien d’offres suivies demandent la compétence.</p>
        }
      }
    }
  `,
  styles: `
    .classement {
      margin: 0;
      padding: 0;
      list-style: none;
      border: 1px solid var(--couleur-bordure-discrete);
      border-radius: var(--rayon-lg);
      background: var(--couleur-surface);
      box-shadow: var(--ombre-xs);
      max-width: 840px;
    }
    .ligne {
      display: grid;
      grid-template-columns: 32px minmax(120px, 240px) 1fr 80px;
      align-items: center;
      gap: var(--espace-4);
      min-height: 52px;
      padding: var(--espace-2) var(--espace-5);
    }
    .ligne + .ligne {
      border-top: 1px solid var(--couleur-bordure-discrete);
    }
    .rang {
      color: var(--couleur-texte-secondaire);
      font-size: var(--texte-sm);
    }
    .ligne:nth-child(-n + 3) .rang {
      color: var(--couleur-accent-texte);
      font-weight: var(--graisse-demi);
    }
    .nom {
      font-weight: var(--graisse-moyenne);
      overflow-wrap: anywhere;
    }
    .barre {
      height: 6px;
      border-radius: var(--rayon-plein);
      background: var(--couleur-surface-discrete);
    }
    .barre span {
      display: block;
      height: 100%;
      border-radius: inherit;
      background: var(--couleur-accent);
    }
    .nombre {
      text-align: right;
      font-size: var(--texte-sm);
      color: var(--couleur-texte-secondaire);
    }
    .note {
      margin-top: var(--espace-3);
      font-size: var(--texte-sm);
      color: var(--couleur-texte-secondaire);
    }
    @media (max-width: 640px) {
      .ligne {
        grid-template-columns: 24px 1fr auto;
        gap: var(--espace-1) var(--espace-3);
        padding: var(--espace-3) var(--espace-4);
      }
      .barre {
        grid-column: 2 / -1;
        grid-row: 2;
      }
    }
  `,
})
export class PageCompetences {
  private readonly service = inject(ServiceCompetences);
  private readonly destroyRef = inject(DestroyRef);

  /** État du chargement : squelette, liste ou erreur avec « Réessayer ». */
  protected readonly etat = signal<Etat>('chargement');
  /** Compétences à apprendre telles que renvoyées par l'API. */
  private readonly competences = signal<CompetenceAApprendre[]>([]);

  /**
   * Compétences triées par nombre d'offres, puis par nom. La barre de chaque ligne est relative à la plus
   * demandée (100 %), pour comparer d'un coup d'œil ; le max à 1 évite une division par zéro.
   */
  protected readonly lignes = computed(() => {
    const liste = this.competences();
    const max = Math.max(1, ...liste.map((c) => c.nombreOffres));
    return [...liste]
      .sort((a, b) => b.nombreOffres - a.nombreOffres || a.nom.localeCompare(b.nom, 'fr-CA'))
      .map((c) => ({
        ...c,
        pourcentage: Math.round((c.nombreOffres / max) * 100),
        texte: pluriel(c.nombreOffres, 'offre'),
      }));
  });

  constructor() {
    this.charger();
  }

  /** Charge les compétences absentes du profil. */
  protected charger(): void {
    this.etat.set('chargement');
    this.service
      .listerAApprendre()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (liste) => {
          this.competences.set(liste);
          this.etat.set('pret');
        },
        error: () => this.etat.set('erreur'),
      });
  }
}
