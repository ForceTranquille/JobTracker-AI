import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormArray, FormControl, FormGroup, NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSnackBar } from '@angular/material/snack-bar';

import { Competence, CreerOuMettreAJourProfilRequete, Profil } from '../../core/models/api.models';
import { ServiceProfil } from '../../core/services/profil.service';

type FormulaireCompetence = FormGroup<{
  nom: FormControl<string>;
  anneesExperience: FormControl<number>;
}>;

@Component({
  selector: 'app-page-profil',
  imports: [
    ReactiveFormsModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatIconModule,
    MatProgressBarModule,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './profil.html',
  styleUrl: './profil.scss',
})
export class PageProfil {
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly service = inject(ServiceProfil);
  private readonly snackBar = inject(MatSnackBar);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly chargement = signal(true);
  protected readonly envoi = signal(false);
  protected readonly existe = signal(false);

  protected readonly formulaire = this.fb.group({
    nomComplet: ['', [Validators.required, Validators.maxLength(200)]],
    titre: ['', [Validators.required, Validators.maxLength(200)]],
    anneesExperience: [0, [Validators.required, Validators.min(0)]],
    resumeCv: ['', Validators.required],
    competences: this.fb.array<FormulaireCompetence>([]),
  });

  protected get competences(): FormArray<FormulaireCompetence> {
    return this.formulaire.controls.competences;
  }

  constructor() {
    this.service
      .obtenir()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (profil) => {
          if (profil) {
            this.remplir(profil);
          }
          this.existe.set(profil !== null);
          this.chargement.set(false);
        },
        error: () => this.chargement.set(false),
      });
  }

  protected ajouterCompetence(competence?: Competence): void {
    this.competences.push(this.creerLigne(competence));
  }

  protected retirerCompetence(index: number): void {
    this.competences.removeAt(index);
    this.formulaire.markAsDirty();
  }

  protected enregistrer(): void {
    if (this.formulaire.invalid) {
      this.formulaire.markAllAsTouched();
      return;
    }
    const v = this.formulaire.getRawValue();
    const requete: CreerOuMettreAJourProfilRequete = {
      nomComplet: v.nomComplet.trim(),
      titre: v.titre.trim(),
      anneesExperience: v.anneesExperience,
      resumeCv: v.resumeCv,
      competences: v.competences.map((c) => ({ nom: c.nom.trim(), anneesExperience: c.anneesExperience })),
    };
    this.envoi.set(true);
    this.service
      .enregistrer(requete)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.envoi.set(false);
          this.existe.set(true);
          this.formulaire.markAsPristine();
          this.snackBar.open('Profil enregistré.', undefined, { duration: 3000 });
        },
        error: () => this.envoi.set(false),
      });
  }

  private remplir(profil: Profil): void {
    this.competences.clear();
    profil.competences.forEach((c) => this.ajouterCompetence(c));
    this.formulaire.patchValue({
      nomComplet: profil.nomComplet,
      titre: profil.titre,
      anneesExperience: profil.anneesExperience,
      resumeCv: profil.resumeCv,
    });
    this.formulaire.markAsPristine();
  }

  private creerLigne(competence?: Competence): FormulaireCompetence {
    return this.fb.group({
      nom: [competence?.nom ?? '', [Validators.required, Validators.maxLength(100)]],
      anneesExperience: [competence?.anneesExperience ?? 0, [Validators.required, Validators.min(0)]],
    });
  }
}
