import { DatePipe, DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, DestroyRef, computed, effect, inject, input, signal, untracked } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatChipsModule } from '@angular/material/chips';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSnackBar } from '@angular/material/snack-bar';
import { RouterLink } from '@angular/router';
import { switchMap } from 'rxjs';

import { Entreprise, OffreEmploi } from '../../core/models/api.models';
import { ServiceEntreprises } from '../../core/services/entreprises.service';
import { ServiceOffresEmploi } from '../../core/services/offres-emploi.service';
import { LibellePipe } from '../../shared/libelle.pipe';

@Component({
  selector: 'app-page-detail-offre',
  imports: [
    DatePipe,
    DecimalPipe,
    RouterLink,
    MatCardModule,
    MatChipsModule,
    MatButtonModule,
    MatIconModule,
    MatProgressBarModule,
    MatProgressSpinnerModule,
    LibellePipe,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './detail-offre.html',
  styleUrl: './detail-offre.scss',
})
export class PageDetailOffre {
  private readonly serviceOffres = inject(ServiceOffresEmploi);
  private readonly serviceEntreprises = inject(ServiceEntreprises);
  private readonly snackBar = inject(MatSnackBar);
  private readonly destroyRef = inject(DestroyRef);

  /** Paramètre de route :id (withComponentInputBinding). */
  readonly id = input.required<string>();

  protected readonly offre = signal<OffreEmploi | null>(null);
  protected readonly entreprise = signal<Entreprise | null>(null);
  protected readonly analyseEnCours = signal(false);

  protected readonly obligatoires = computed(() =>
    (this.offre()?.competences ?? []).filter((c) => c.importance === 'Obligatoire'),
  );
  protected readonly souhaitees = computed(() =>
    (this.offre()?.competences ?? []).filter((c) => c.importance === 'Souhaitee'),
  );

  constructor() {
    effect(() => {
      const id = this.id();
      untracked(() => this.charger(id));
    });
  }

  protected analyser(): void {
    const offre = this.offre();
    if (!offre) {
      return;
    }
    const avant = offre.competences.length;
    this.analyseEnCours.set(true);
    this.serviceOffres
      .analyser(offre.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (aJour) => {
          this.offre.set(aJour);
          this.analyseEnCours.set(false);
          const ajoutees = aJour.competences.length - avant;
          this.snackBar.open(
            ajoutees > 0 ? `${ajoutees} compétence(s) ajoutée(s) par l'IA.` : 'Aucune nouvelle compétence trouvée.',
            undefined,
            { duration: 4000 },
          );
        },
        error: () => this.analyseEnCours.set(false),
      });
  }

  private charger(id: string): void {
    this.offre.set(null);
    this.serviceOffres
      .obtenir(id)
      .pipe(
        switchMap((offre) => {
          this.offre.set(offre);
          return this.serviceEntreprises.obtenir(offre.entrepriseId);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((entreprise) => this.entreprise.set(entreprise));
  }
}
