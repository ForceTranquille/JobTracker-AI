import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';

import { ScoreCorrespondance } from '../../core/models/api.models';

/** Score de correspondance : jauge (spinner déterminé), points forts et manques. */
@Component({
  selector: 'app-carte-score',
  imports: [DatePipe, MatCardModule, MatButtonModule, MatIconModule, MatProgressSpinnerModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <mat-card>
      <mat-card-header>
        <mat-card-title>Score de correspondance</mat-card-title>
        @if (score(); as s) {
          <mat-card-subtitle>Calculé le {{ s.calculeLeUtc | date: 'medium' }}</mat-card-subtitle>
        }
      </mat-card-header>
      <mat-card-content>
        @if (score(); as s) {
          <div class="jauge" [class]="'jauge ' + niveau()">
            <mat-progress-spinner mode="determinate" [value]="s.valeur" diameter="140" strokeWidth="12" />
            <span class="valeur">{{ s.valeur }}<small>/100</small></span>
          </div>
          <div class="listes">
            <section>
              <h3 class="forts"><mat-icon inline>check_circle</mat-icon> Points forts</h3>
              <ul>
                @for (p of s.pointsForts; track $index) {
                  <li class="fort">{{ p }}</li>
                } @empty {
                  <li class="neutre">Aucun</li>
                }
              </ul>
            </section>
            <section>
              <h3 class="manques"><mat-icon inline>error</mat-icon> Manques</h3>
              <ul>
                @for (m of s.manques; track $index) {
                  <li class="manque">{{ m }}</li>
                } @empty {
                  <li class="neutre">Aucun</li>
                }
              </ul>
            </section>
          </div>
        } @else {
          <p class="neutre">Pas encore de score. Analysez l'offre et remplissez votre profil, puis calculez-le.</p>
        }
      </mat-card-content>
      <mat-card-actions>
        <button mat-flat-button type="button" (click)="calculer.emit()" [disabled]="enCours()">
          @if (enCours()) {
            <mat-progress-spinner mode="indeterminate" diameter="18" class="spinner-bouton" />
          } @else {
            <mat-icon>calculate</mat-icon>
          }
          {{ score() ? 'Recalculer le score' : 'Calculer le score' }}
        </button>
      </mat-card-actions>
    </mat-card>
  `,
  styles: `
    .jauge { position: relative; width: 140px; height: 140px; margin: 0.5rem auto 1rem; }
    .valeur {
      position: absolute; inset: 0; display: grid; place-items: center;
      font-size: 2.5rem; font-weight: 700;
    }
    .valeur small { font-size: 0.9rem; font-weight: 400; margin-top: 3.25rem; position: absolute; }
    .eleve { --mat-progress-spinner-active-indicator-color: #2e7d32; color: #2e7d32; }
    .moyen { --mat-progress-spinner-active-indicator-color: #ef6c00; color: #ef6c00; }
    .faible { --mat-progress-spinner-active-indicator-color: #c62828; color: #c62828; }
    .listes { display: grid; grid-template-columns: repeat(auto-fit, minmax(200px, 1fr)); gap: 1rem; }
    h3 { display: flex; align-items: center; gap: 0.25rem; font-size: 0.95rem; margin: 0 0 0.25rem; }
    ul { margin: 0; padding-left: 1.25rem; }
    .forts, .fort { color: #2e7d32; }
    .manques, .manque { color: #e65100; }
    .neutre { color: var(--mat-sys-on-surface-variant); font-style: italic; }
    .spinner-bouton { display: inline-block; margin-right: 0.5rem; vertical-align: middle; }
  `,
})
export class CarteScore {
  readonly score = input<ScoreCorrespondance | null>(null);
  readonly enCours = input(false);
  readonly calculer = output<void>();

  protected readonly niveau = computed(() => {
    const v = this.score()?.valeur ?? 0;
    return v >= 70 ? 'eleve' : v >= 40 ? 'moyen' : 'faible';
  });
}
