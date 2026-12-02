import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';

import { CompetenceRequise, ScoreCorrespondance } from '../../../core/models/api.models';
import { dateRelative } from '../../../shared/dates';
import { AnneauScore } from '../../../shared/ui/anneau-score';
import { Bouton } from '../../../shared/ui/bouton';
import { Icone } from '../../../shared/ui/icone';
import { LIBELLES_NIVEAU, niveauScore } from '../../../shared/ui/niveau-score';

/** Panneau latéral : anneau de score, points forts, points à améliorer, compétences de l'offre. */
@Component({
  selector: 'app-panneau-score',
  imports: [AnneauScore, Bouton, Icone],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="panneau" aria-labelledby="titre-score">
      <h2 id="titre-score" class="visuellement-masque">Score de correspondance</h2>
      @if (score(); as s) {
        <div class="resume">
          <app-anneau-score [valeur]="s.valeur" />
          <div class="resume__textes">
            <p class="niveau">{{ niveau() }}</p>
            <p class="calcul">Calculé {{ calculeLe() }}</p>
            <button
              appBouton
              taille="sm"
              icone="rafraichir"
              type="button"
              [chargement]="enCours()"
              [disabled]="enCours()"
              (click)="calculer.emit()"
            >
              {{ enCours() ? 'Calcul…' : 'Recalculer' }}
            </button>
          </div>
        </div>

        <div class="bloc">
          <h3 class="bloc__titre">Points forts</h3>
          <ul class="points">
            @for (p of s.pointsForts; track $index) {
              <li><app-icone nom="reussi" class="icone-fort" />{{ p }}</li>
            } @empty {
              <li class="neutre">Aucun point fort relevé.</li>
            }
          </ul>
        </div>

        <div class="bloc">
          <h3 class="bloc__titre">À améliorer</h3>
          <ul class="points">
            @for (m of s.manques; track $index) {
              <li><app-icone nom="avertissement" class="icone-manque" />{{ m }}</li>
            } @empty {
              <li class="neutre">Rien à signaler.</li>
            }
          </ul>
        </div>
      } @else {
        <div class="sans-score">
          <p class="sans-score__titre">Pas encore de score</p>
          <p class="neutre">Le score compare votre profil aux compétences de l’offre.</p>
          <button
            appBouton
            variante="primaire"
            icone="cible"
            type="button"
            [chargement]="enCours()"
            [disabled]="enCours()"
            (click)="calculer.emit()"
          >
            {{ enCours() ? 'Calcul…' : 'Calculer le score' }}
          </button>
        </div>
      }

      <div class="bloc">
        <h3 class="bloc__titre">Compétences de l’offre</h3>
        @if (competences().length > 0) {
          <ul class="puces" aria-label="Compétences de l’offre">
            @for (c of competencesTriees(); track c.nom) {
              <li class="puce" [class.puce--accent]="c.importance === 'Obligatoire'">
                {{ c.nom }}
                <span class="visuellement-masque"
                  >, {{ c.importance === 'Obligatoire' ? 'obligatoire' : 'souhaitée' }}</span
                >
              </li>
            }
          </ul>
          <p class="legende" aria-hidden="true">
            <span class="echantillon echantillon--accent"></span>Obligatoire
            <span class="echantillon"></span>Souhaitée
          </p>
        } @else {
          <p class="neutre">Aucune compétence extraite. Lancez l’analyse depuis l’offre.</p>
        }
      </div>
    </section>
  `,
  styles: `
    .panneau {
      display: flex;
      flex-direction: column;
      gap: var(--espace-5);
      padding: var(--espace-5);
      border: 1px solid var(--couleur-bordure-discrete);
      border-radius: var(--rayon-lg);
      background: var(--couleur-surface);
      box-shadow: var(--ombre-xs);
    }
    .resume {
      display: flex;
      align-items: center;
      gap: var(--espace-5);
    }
    .resume__textes {
      display: flex;
      flex-direction: column;
      align-items: flex-start;
      gap: var(--espace-1);
    }
    .niveau {
      font-weight: var(--graisse-demi);
    }
    .calcul {
      margin-bottom: var(--espace-2);
      font-size: var(--texte-sm);
      color: var(--couleur-texte-secondaire);
    }
    .bloc {
      display: flex;
      flex-direction: column;
      gap: var(--espace-2);
      padding-top: var(--espace-4);
      border-top: 1px solid var(--couleur-bordure-discrete);
    }
    .bloc__titre {
      font-size: var(--texte-sm);
      font-weight: var(--graisse-demi);
    }
    .points {
      display: flex;
      flex-direction: column;
      gap: var(--espace-2);
      margin: 0;
      padding: 0;
      list-style: none;
    }
    .points li {
      display: flex;
      gap: var(--espace-2);
      align-items: flex-start;
      line-height: 20px;
    }
    .points app-icone {
      margin-top: 2px;
    }
    .icone-fort {
      color: var(--succes-plein);
    }
    .icone-manque {
      color: var(--avertissement-plein);
    }
    .neutre {
      color: var(--couleur-texte-secondaire);
      font-size: var(--texte-sm);
    }
    .sans-score {
      display: flex;
      flex-direction: column;
      align-items: flex-start;
      gap: var(--espace-2);
    }
    .sans-score__titre {
      font-weight: var(--graisse-demi);
      font-size: var(--texte-md);
    }
    .legende {
      display: flex;
      align-items: center;
      gap: var(--espace-1-5);
      font-size: var(--texte-xs);
      color: var(--couleur-texte-secondaire);
    }
    .echantillon {
      width: 10px;
      height: 10px;
      border-radius: 3px;
      border: 1px solid var(--couleur-bordure);
    }
    .echantillon--accent {
      border-color: var(--couleur-accent-bordure);
      background: var(--couleur-accent-discret-survol);
    }
    .echantillon + .echantillon,
    .legende .echantillon:not(:first-child) {
      margin-left: var(--espace-2);
    }
  `,
})
export class PanneauScore {
  /** Score de la candidature ; null affiche l'invitation « Calculer le score ». */
  readonly score = input<ScoreCorrespondance | null>(null);
  /** Compétences extraites de l'offre par l'analyse IA (vide si l'analyse n'a pas été faite). */
  readonly competences = input<CompetenceRequise[]>([]);
  /** Calcul en cours chez le parent : le bouton passe en chargement et ne peut pas être recliqué. */
  readonly enCours = input(false);
  /** Demande de calcul ou de recalcul du score. C'est le parent qui appelle l'API. */
  readonly calculer = output<void>();

  /** Niveau en mots (mêmes seuils que les cartes), pour ne pas laisser la couleur de l'anneau parler seule. */
  protected readonly niveau = computed(() => {
    const s = this.score();
    return s ? LIBELLES_NIVEAU[niveauScore(s.valeur)] : '';
  });
  /** Ancienneté du calcul, pour que l'utilisateur sache s'il vaut la peine de recalculer après avoir changé son profil. */
  protected readonly calculeLe = computed(() => {
    const s = this.score();
    return s ? dateRelative(s.calculeLeUtc) : '';
  });
  /** Obligatoires d'abord, puis ordre alphabétique : ce qui compte le plus pour l'employeur se lit en premier. */
  protected readonly competencesTriees = computed(() =>
    [...this.competences()].sort(
      (a, b) =>
        Number(b.importance === 'Obligatoire') - Number(a.importance === 'Obligatoire') ||
        a.nom.localeCompare(b.nom, 'fr-CA'),
    ),
  );
}
