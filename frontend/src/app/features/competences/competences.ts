import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatCardModule } from '@angular/material/card';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { catchError, of } from 'rxjs';

import { CompetenceAApprendre } from '../../core/models/api.models';
import { ServiceCompetences } from '../../core/services/competences.service';

/** Compétences manquantes les plus demandées dans les candidatures en cours. */
@Component({
  selector: 'app-page-competences',
  imports: [MatCardModule, MatProgressBarModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>Compétences à apprendre</h1>
    <p class="info">Compétences absentes de votre profil, classées selon le nombre d'offres qui les demandent.</p>

    @if (competences() === undefined) {
      <mat-progress-bar mode="indeterminate" />
    } @else if (lignes().length === 0) {
      <p class="info">Rien à signaler : calculez les scores de vos candidatures pour alimenter cette liste.</p>
    } @else {
      <mat-card>
        <mat-card-content>
          <ol class="classement">
            @for (c of lignes(); track c.nom; let i = $index) {
              <li>
                <span class="rang">{{ i + 1 }}</span>
                <div class="corps">
                  <div class="titre">
                    <span class="nom">{{ c.nom }}</span>
                    <span class="nombre">{{ c.nombreOffres }} offre{{ c.nombreOffres > 1 ? 's' : '' }}</span>
                  </div>
                  <mat-progress-bar mode="determinate" [value]="c.pourcentage" [attr.aria-label]="c.nom" />
                </div>
              </li>
            }
          </ol>
        </mat-card-content>
      </mat-card>
    }
  `,
  styles: `
    .info { color: var(--mat-sys-on-surface-variant); }
    .classement { list-style: none; margin: 0; padding: 0; display: flex; flex-direction: column; gap: 1rem; }
    li { display: flex; gap: 1rem; align-items: center; }
    .rang {
      flex: none; width: 2rem; height: 2rem; border-radius: 50%; display: grid; place-items: center;
      font-weight: 600; background: var(--mat-sys-secondary-container); color: var(--mat-sys-on-secondary-container);
    }
    .corps { flex: 1; min-width: 0; }
    .titre { display: flex; justify-content: space-between; gap: 0.5rem; margin-bottom: 0.35rem; }
    .nom { font-weight: 600; overflow-wrap: anywhere; }
    .nombre { color: var(--mat-sys-on-surface-variant); font-size: 0.875rem; white-space: nowrap; }
  `,
})
export class PageCompetences {
  protected readonly competences = toSignal(
    inject(ServiceCompetences)
      .listerAApprendre()
      .pipe(catchError(() => of([] as CompetenceAApprendre[]))),
  );

  protected readonly lignes = computed(() => {
    const liste = this.competences() ?? [];
    const max = Math.max(1, ...liste.map((c) => c.nombreOffres));
    return [...liste]
      .sort((a, b) => b.nombreOffres - a.nombreOffres || a.nom.localeCompare(b.nom, 'fr-CA'))
      .map((c) => ({ ...c, pourcentage: Math.round((c.nombreOffres / max) * 100) }));
  });
}
