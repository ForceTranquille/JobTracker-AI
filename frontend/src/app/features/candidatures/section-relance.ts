import { ChangeDetectionStrategy, Component, computed, effect, input, output } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { DatePipe } from '@angular/common';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';

import { DateIso } from '../../core/models/api.models';
import { depuisDateIso, versDateIso } from '../../shared/dates';

/** Planification ou annulation de la relance (date au format yyyy-MM-dd). */
@Component({
  selector: 'app-section-relance',
  imports: [ReactiveFormsModule, DatePipe, MatCardModule, MatFormFieldModule, MatInputModule, MatDatepickerModule, MatButtonModule, MatIconModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <mat-card>
      <mat-card-header><mat-card-title>Relance</mat-card-title></mat-card-header>
      <mat-card-content>
        @if (dateRelance(); as date) {
          <p [class.due]="relanceDue()">
            <mat-icon inline>{{ relanceDue() ? 'notifications_active' : 'event' }}</mat-icon>
            Relance prévue le {{ date | date: 'longDate' }}{{ relanceDue() ? ' — à faire !' : '' }}
          </p>
        } @else {
          <p class="neutre">Aucune relance planifiée.</p>
        }
        @if (!estTerminee()) {
          <div class="commandes">
            <mat-form-field subscriptSizing="dynamic">
              <mat-label>Date de relance</mat-label>
              <input matInput [matDatepicker]="calendrier" [formControl]="date" [min]="aujourdhui" />
              <mat-datepicker-toggle matIconSuffix [for]="calendrier" />
              <mat-datepicker #calendrier />
            </mat-form-field>
            <button mat-flat-button type="button" [disabled]="date.invalid || enCours()" (click)="planifier()">
              Planifier
            </button>
            @if (dateRelance()) {
              <button mat-button type="button" [disabled]="enCours()" (click)="annuler.emit()">Annuler la relance</button>
            }
          </div>
        } @else {
          <p class="neutre">Candidature terminée : aucune relance possible.</p>
        }
      </mat-card-content>
    </mat-card>
  `,
  styles: `
    .commandes { display: flex; flex-wrap: wrap; gap: 0.75rem; align-items: center; }
    .due { color: #b71c1c; font-weight: 600; }
    .neutre { color: var(--mat-sys-on-surface-variant); font-style: italic; }
  `,
})
export class SectionRelance {
  readonly dateRelance = input<DateIso | null>(null);
  readonly relanceDue = input(false);
  readonly estTerminee = input(false);
  readonly enCours = input(false);
  readonly planifierLe = output<DateIso>();
  readonly annuler = output<void>();

  protected readonly aujourdhui = new Date();
  protected readonly date = new FormControl<Date | null>(null, Validators.required);
  private readonly dateInitiale = computed(() => depuisDateIso(this.dateRelance()));

  constructor() {
    effect(() => this.date.setValue(this.dateInitiale()));
  }

  protected planifier(): void {
    const valeur = this.date.value;
    if (valeur) {
      this.planifierLe.emit(versDateIso(valeur));
    }
  }
}
