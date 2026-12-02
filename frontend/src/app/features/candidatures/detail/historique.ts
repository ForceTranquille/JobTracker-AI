import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

import { EvenementCandidature } from '../../../core/models/api.models';
import { LibellePipe } from '../../../shared/libelle.pipe';

/** Chronologie verticale des changements de statut, du plus récent au plus ancien. */
@Component({
  selector: 'app-historique',
  imports: [DatePipe, LibellePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <ol class="chronologie">
      @for (e of evenementsTries(); track e.id) {
        <li [class]="'evenement statut--' + e.nouveauStatut.toLowerCase()">
          <span class="point" aria-hidden="true"></span>
          <div class="corps">
            <p class="transition">
              @if (e.ancienStatut) {
                {{ e.ancienStatut | libelle: 'statut' }}
                <span aria-hidden="true">→</span><span class="visuellement-masque">vers</span>
                <strong>{{ e.nouveauStatut | libelle: 'statut' }}</strong>
              } @else {
                Créée en <strong>{{ e.nouveauStatut | libelle: 'statut' }}</strong>
              }
            </p>
            <time class="date" [attr.datetime]="e.survenuLeUtc">{{
              e.survenuLeUtc | date: 'd MMM y, HH:mm'
            }}</time>
            @if (e.commentaire) {
              <p class="commentaire">{{ e.commentaire }}</p>
            }
          </div>
        </li>
      } @empty {
        <li class="neutre">Aucun événement.</li>
      }
    </ol>
  `,
  styles: `
    .chronologie {
      position: relative;
      margin: 0;
      padding: 0;
      list-style: none;
    }
    .evenement {
      position: relative;
      display: flex;
      gap: var(--espace-3);
      padding-bottom: var(--espace-5);
    }
    .evenement:not(:last-child)::before {
      content: '';
      position: absolute;
      left: 5px;
      top: 16px;
      bottom: 0;
      width: 1px;
      background: var(--couleur-bordure);
    }
    .point {
      flex: none;
      width: 11px;
      height: 11px;
      margin-top: 5px;
      border-radius: 50%;
      background: var(--point);
      box-shadow: 0 0 0 3px var(--couleur-fond);
    }
    .corps {
      min-width: 0;
    }
    .transition {
      line-height: 20px;
    }
    .date {
      display: block;
      margin-top: 2px;
      font-size: var(--texte-sm);
      color: var(--couleur-texte-secondaire);
      font-variant-numeric: tabular-nums;
    }
    .commentaire {
      margin-top: var(--espace-2);
      padding: var(--espace-2) var(--espace-3);
      border-radius: var(--rayon-md);
      background: var(--couleur-surface-discrete);
      white-space: pre-wrap;
    }
    .neutre {
      color: var(--couleur-texte-secondaire);
    }
  `,
})
export class Historique {
  /** Événements tels que reçus de l'API, dans n'importe quel ordre. */
  readonly evenements = input.required<EvenementCandidature[]>();
  /** Copie triée du plus récent au plus ancien. Les dates UTC ISO se comparent correctement comme du texte. */
  protected readonly evenementsTries = computed(() =>
    [...this.evenements()].sort((a, b) => b.survenuLeUtc.localeCompare(a.survenuLeUtc)),
  );
}
