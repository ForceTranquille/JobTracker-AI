import { ChangeDetectionStrategy, Component, input, output, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';

export const TONS_LETTRE = [
  { valeur: 'formel', libelle: 'Formel' },
  { valeur: 'chaleureux', libelle: 'Chaleureux' },
  { valeur: 'enthousiaste', libelle: 'Enthousiaste' },
] as const;

/** Génération (IA) et copie de la lettre de motivation. */
@Component({
  selector: 'app-section-lettre',
  imports: [
    ReactiveFormsModule,
    MatCardModule,
    MatFormFieldModule,
    MatSelectModule,
    MatInputModule,
    MatButtonModule,
    MatIconModule,
    MatProgressSpinnerModule,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <mat-card>
      <mat-card-header><mat-card-title>Lettre de motivation</mat-card-title></mat-card-header>
      <mat-card-content>
        <div class="commandes">
          <mat-form-field subscriptSizing="dynamic">
            <mat-label>Ton (facultatif)</mat-label>
            <mat-select [formControl]="ton">
              <mat-option [value]="null">Par défaut</mat-option>
              @for (t of tons; track t.valeur) {
                <mat-option [value]="t.valeur">{{ t.libelle }}</mat-option>
              }
            </mat-select>
          </mat-form-field>
          <button mat-flat-button type="button" (click)="generer.emit(ton.value)" [disabled]="enCours()">
            @if (enCours()) {
              <mat-progress-spinner mode="indeterminate" diameter="18" class="spinner-bouton" />
            } @else {
              <mat-icon>edit_note</mat-icon>
            }
            {{ enCours() ? 'Rédaction…' : 'Générer la lettre' }}
          </button>
        </div>
        @if (lettre(); as texte) {
          <mat-form-field class="plein">
            <mat-label>Lettre générée</mat-label>
            <textarea matInput readonly rows="14" [value]="texte"></textarea>
          </mat-form-field>
          <button mat-stroked-button type="button" (click)="copier(texte)">
            <mat-icon>{{ copiee() ? 'check' : 'content_copy' }}</mat-icon>
            {{ copiee() ? 'Copiée' : 'Copier' }}
          </button>
        }
      </mat-card-content>
    </mat-card>
  `,
  styles: `
    .commandes { display: flex; flex-wrap: wrap; gap: 0.75rem; align-items: center; margin-bottom: 1rem; }
    .plein { width: 100%; }
    .spinner-bouton { display: inline-block; margin-right: 0.5rem; vertical-align: middle; }
  `,
})
export class SectionLettre {
  readonly lettre = input<string | null>(null);
  readonly enCours = input(false);
  readonly generer = output<string | null>();
  /** Émis quand la copie échoue (presse-papiers indisponible ou refusé). */
  readonly echecCopie = output<void>();

  protected readonly tons = TONS_LETTRE;
  protected readonly ton = new FormControl<string | null>(null);
  protected readonly copiee = signal(false);

  protected async copier(texte: string): Promise<void> {
    try {
      await navigator.clipboard.writeText(texte);
      this.copiee.set(true);
      setTimeout(() => this.copiee.set(false), 2000);
    } catch {
      this.echecCopie.emit();
    }
  }
}
