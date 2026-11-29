import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';

import { EvenementCandidature } from '../../core/models/api.models';
import { LibellePipe } from '../../shared/libelle.pipe';

/** Chronologie des changements de statut (du plus récent au plus ancien). */
@Component({
  selector: 'app-historique',
  imports: [DatePipe, MatCardModule, MatIconModule, LibellePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <mat-card>
      <mat-card-header><mat-card-title>Historique</mat-card-title></mat-card-header>
      <mat-card-content>
        <ol class="chronologie">
          @for (e of evenementsTries(); track e.id) {
            <li>
              <span class="point" aria-hidden="true"></span>
              <div>
                <div class="transition">
                  @if (e.ancienStatut) {
                    {{ e.ancienStatut | libelle: 'statut' }} <mat-icon inline>arrow_forward</mat-icon>
                  }
                  <strong>{{ e.nouveauStatut | libelle: 'statut' }}</strong>
                </div>
                <div class="date">{{ e.survenuLeUtc | date: 'medium' }}</div>
                @if (e.commentaire) {
                  <div class="commentaire">{{ e.commentaire }}</div>
                }
              </div>
            </li>
          } @empty {
            <li class="neutre">Aucun événement.</li>
          }
        </ol>
      </mat-card-content>
    </mat-card>
  `,
  styles: `
    .chronologie { list-style: none; margin: 0; padding: 0 0 0 0.5rem; border-left: 2px solid var(--mat-sys-outline-variant); }
    li { position: relative; display: flex; gap: 0.75rem; padding: 0 0 1rem 0.75rem; }
    .point {
      position: absolute; left: -0.45rem; top: 0.3rem; width: 0.75rem; height: 0.75rem;
      border-radius: 50%; background: var(--mat-sys-primary);
    }
    .transition { display: flex; align-items: center; gap: 0.25rem; }
    .date { font-size: 0.8rem; color: var(--mat-sys-on-surface-variant); }
    .commentaire { margin-top: 0.25rem; font-style: italic; }
    .neutre { color: var(--mat-sys-on-surface-variant); font-style: italic; }
  `,
})
export class Historique {
  readonly evenements = input.required<EvenementCandidature[]>();
  protected readonly evenementsTries = computed(() =>
    [...this.evenements()].sort((a, b) => b.survenuLeUtc.localeCompare(a.survenuLeUtc)),
  );
}
