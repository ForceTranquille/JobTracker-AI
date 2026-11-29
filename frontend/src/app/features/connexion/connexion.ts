import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { Router } from '@angular/router';

import { ServiceAuthentification } from '../../core/auth/service-authentification';

@Component({
  selector: 'app-page-connexion',
  imports: [ReactiveFormsModule, MatCardModule, MatFormFieldModule, MatInputModule, MatButtonModule, MatProgressBarModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page">
      <mat-card class="carte">
        @if (enCours()) {
          <mat-progress-bar mode="indeterminate" />
        }
        <mat-card-header>
          <mat-card-title>JobTracker-AI</mat-card-title>
          <mat-card-subtitle>Connectez-vous pour suivre vos candidatures</mat-card-subtitle>
        </mat-card-header>
        <mat-card-content>
          <form [formGroup]="formulaire" (ngSubmit)="soumettre()">
            <mat-form-field>
              <mat-label>Nom d'utilisateur</mat-label>
              <input matInput formControlName="nomUtilisateur" autocomplete="username" required />
              @if (formulaire.controls.nomUtilisateur.hasError('required')) {
                <mat-error>Le nom d'utilisateur est obligatoire.</mat-error>
              }
            </mat-form-field>
            <mat-form-field>
              <mat-label>Mot de passe</mat-label>
              <input matInput type="password" formControlName="motDePasse" autocomplete="current-password" required />
              @if (formulaire.controls.motDePasse.hasError('required')) {
                <mat-error>Le mot de passe est obligatoire.</mat-error>
              }
            </mat-form-field>
            <button mat-flat-button type="submit" [disabled]="enCours()">Se connecter</button>
          </form>
        </mat-card-content>
      </mat-card>
    </div>
  `,
  styles: `
    .page {
      min-height: 100vh;
      display: grid;
      place-items: center;
      padding: 1rem;
      background: var(--mat-sys-surface-container-low);
    }
    .carte { width: min(400px, 100%); }
    form { display: flex; flex-direction: column; gap: 0.25rem; margin-top: 1rem; }
  `,
})
export class PageConnexion {
  private readonly auth = inject(ServiceAuthentification);
  private readonly router = inject(Router);

  /** URL demandée avant la redirection vers la connexion (paramètre ?retour=). */
  readonly retour = input<string>();

  protected readonly enCours = signal(false);
  protected readonly formulaire = inject(NonNullableFormBuilder).group({
    nomUtilisateur: ['', Validators.required],
    motDePasse: ['', Validators.required],
  });

  protected soumettre(): void {
    if (this.formulaire.invalid) {
      this.formulaire.markAllAsTouched();
      return;
    }
    const { nomUtilisateur, motDePasse } = this.formulaire.getRawValue();
    this.enCours.set(true);
    this.auth.connexion(nomUtilisateur, motDePasse).subscribe({
      next: () => {
        const cible = this.retour();
        void this.router.navigateByUrl(cible && cible.startsWith('/') && !cible.startsWith('//') ? cible : '/tableau');
      },
      error: () => this.enCours.set(false),
    });
  }
}
