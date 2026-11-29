import { ChangeDetectionStrategy, Component, inject, output, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { switchMap } from 'rxjs';

import { Entreprise } from '../../core/models/api.models';
import { ServiceEntreprises } from '../../core/services/entreprises.service';

/**
 * Création rapide d'une entreprise depuis le formulaire d'offre (POST /api/entreprises).
 * Ce n'est pas un <form> imbriqué : la touche Entrée ne soumet donc pas l'offre.
 */
@Component({
  selector: 'app-nouvelle-entreprise-en-ligne',
  imports: [ReactiveFormsModule, MatFormFieldModule, MatInputModule, MatButtonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <fieldset class="encadre" [formGroup]="formulaire" (keydown.enter)="$event.preventDefault(); creer()">
      <legend>Nouvelle entreprise</legend>
      <div class="champs">
        <mat-form-field>
          <mat-label>Nom</mat-label>
          <input matInput formControlName="nom" required />
          <mat-error>Le nom est obligatoire (200 caractères au maximum).</mat-error>
        </mat-form-field>
        <mat-form-field>
          <mat-label>Ville</mat-label>
          <input matInput formControlName="ville" />
        </mat-form-field>
        <mat-form-field>
          <mat-label>Secteur</mat-label>
          <input matInput formControlName="secteur" />
        </mat-form-field>
      </div>
      <button mat-flat-button type="button" (click)="creer()" [disabled]="envoi()">Créer l'entreprise</button>
    </fieldset>
  `,
  styles: `
    .encadre {
      border: 1px solid var(--mat-sys-outline-variant);
      border-radius: 8px;
      padding: 0.75rem 1rem 1rem;
      margin: 0 0 1rem;
    }
    legend { padding: 0 0.25rem; font-weight: 500; }
    .champs { display: grid; grid-template-columns: repeat(auto-fit, minmax(180px, 1fr)); column-gap: 0.75rem; }
  `,
})
export class NouvelleEntrepriseEnLigne {
  private readonly service = inject(ServiceEntreprises);

  readonly creee = output<Entreprise>();
  protected readonly envoi = signal(false);

  protected readonly formulaire = inject(NonNullableFormBuilder).group({
    nom: ['', [Validators.required, Validators.maxLength(200)]],
    ville: ['', Validators.maxLength(100)],
    secteur: ['', Validators.maxLength(100)],
  });

  protected creer(): void {
    if (this.formulaire.invalid) {
      this.formulaire.markAllAsTouched();
      return;
    }
    const { nom, ville, secteur } = this.formulaire.getRawValue();
    this.envoi.set(true);
    this.service
      .creer({ nom: nom.trim(), ville: ville.trim() || null, secteur: secteur.trim() || null })
      .pipe(switchMap(({ id }) => this.service.obtenir(id)))
      .subscribe({
        next: (entreprise) => {
          this.envoi.set(false);
          this.formulaire.reset();
          this.creee.emit(entreprise);
        },
        error: () => this.envoi.set(false),
      });
  }
}
