import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { RouterLink } from '@angular/router';

import { CreerCandidatureRequete } from '../../core/models/api.models';

export interface OffreSelectionnable {
  id: string;
  libelle: string;
}

/** Choix d'une offre pour créer une candidature (statut Brouillon). */
@Component({
  selector: 'app-dialogue-nouvelle-candidature',
  imports: [ReactiveFormsModule, MatDialogModule, MatFormFieldModule, MatSelectModule, MatInputModule, MatButtonModule, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h2 mat-dialog-title>Nouvelle candidature</h2>
    <mat-dialog-content>
      @if (offres.length === 0) {
        <p>
          Aucune offre enregistrée.
          <a routerLink="/offres/nouvelle" mat-dialog-close>Ajouter une offre</a> d'abord.
        </p>
      } @else {
        <form [formGroup]="formulaire" id="form-candidature" (ngSubmit)="valider()">
          <mat-form-field class="plein">
            <mat-label>Offre d'emploi</mat-label>
            <mat-select formControlName="offreEmploiId" required>
              @for (offre of offres; track offre.id) {
                <mat-option [value]="offre.id">{{ offre.libelle }}</mat-option>
              }
            </mat-select>
            <mat-error>Choisissez une offre.</mat-error>
          </mat-form-field>
          <mat-form-field class="plein">
            <mat-label>Notes (facultatif)</mat-label>
            <textarea matInput formControlName="notes" rows="3"></textarea>
          </mat-form-field>
        </form>
      }
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button mat-button type="button" mat-dialog-close>Annuler</button>
      <button mat-flat-button type="submit" form="form-candidature" [disabled]="offres.length === 0">Créer</button>
    </mat-dialog-actions>
  `,
  styles: `.plein { width: 100%; } form { min-width: min(420px, 80vw); padding-top: 0.5rem; }`,
})
export class DialogueNouvelleCandidature {
  protected readonly offres = inject<OffreSelectionnable[]>(MAT_DIALOG_DATA);
  private readonly reference = inject(MatDialogRef<DialogueNouvelleCandidature, CreerCandidatureRequete>);

  protected readonly formulaire = inject(NonNullableFormBuilder).group({
    offreEmploiId: ['', Validators.required],
    notes: [''],
  });

  protected valider(): void {
    if (this.formulaire.invalid) {
      this.formulaire.markAllAsTouched();
      return;
    }
    const { offreEmploiId, notes } = this.formulaire.getRawValue();
    this.reference.close({ offreEmploiId, notes: notes.trim() || null });
  }
}
