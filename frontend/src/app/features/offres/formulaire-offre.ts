import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar } from '@angular/material/snack-bar';
import { Router, RouterLink } from '@angular/router';

import { CreerOffreEmploiRequete, Entreprise, Salaire } from '../../core/models/api.models';
import { MODES_TRAVAIL, ModeTravail, TYPES_EMPLOI, TypeEmploi } from '../../core/models/enums';
import { ServiceOffresEmploi } from '../../core/services/offres-emploi.service';
import { ServiceEntreprises } from '../../core/services/entreprises.service';
import { LibellePipe } from '../../shared/libelle.pipe';
import { NouvelleEntrepriseEnLigne } from './nouvelle-entreprise-en-ligne';

const MOTIF_URL = /^https?:\/\/\S+$/i;

@Component({
  selector: 'app-page-formulaire-offre',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatButtonModule,
    MatIconModule,
    LibellePipe,
    NouvelleEntrepriseEnLigne,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './formulaire-offre.html',
  styleUrl: './formulaire-offre.scss',
})
export class PageFormulaireOffre {
  private readonly serviceOffres = inject(ServiceOffresEmploi);
  private readonly serviceEntreprises = inject(ServiceEntreprises);
  private readonly router = inject(Router);
  private readonly snackBar = inject(MatSnackBar);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly typesEmploi = TYPES_EMPLOI;
  protected readonly modesTravail = MODES_TRAVAIL;
  protected readonly entreprises = signal<Entreprise[]>([]);
  protected readonly creationEntreprise = signal(false);
  protected readonly envoi = signal(false);

  protected readonly formulaire = inject(NonNullableFormBuilder).group({
    titre: ['', [Validators.required, Validators.maxLength(200)]],
    entrepriseId: ['', Validators.required],
    description: ['', Validators.required],
    url: ['', [Validators.maxLength(2000), Validators.pattern(MOTIF_URL)]],
    localisation: ['', Validators.maxLength(200)],
    typeEmploi: ['TempsPlein' as TypeEmploi, Validators.required],
    modeTravail: ['Presentiel' as ModeTravail, Validators.required],
    salaireMinimum: [null as number | null, Validators.min(0)],
    salaireMaximum: [null as number | null, Validators.min(0)],
  });

  constructor() {
    this.chargerEntreprises();
  }

  protected entrepriseCreee(entreprise: Entreprise): void {
    this.entreprises.update((liste) => [...liste, entreprise].sort((a, b) => a.nom.localeCompare(b.nom, 'fr-CA')));
    this.formulaire.controls.entrepriseId.setValue(entreprise.id);
    this.creationEntreprise.set(false);
  }

  protected soumettre(): void {
    if (this.formulaire.invalid) {
      this.formulaire.markAllAsTouched();
      return;
    }
    const v = this.formulaire.getRawValue();
    const salaire: Salaire | null =
      v.salaireMinimum !== null || v.salaireMaximum !== null
        ? { minimum: v.salaireMinimum, maximum: v.salaireMaximum, devise: 'CAD' }
        : null;
    const requete: CreerOffreEmploiRequete = {
      titre: v.titre.trim(),
      entrepriseId: v.entrepriseId,
      description: v.description.trim(),
      url: v.url.trim() || null,
      localisation: v.localisation.trim() || null,
      typeEmploi: v.typeEmploi,
      modeTravail: v.modeTravail,
      salaire,
    };
    this.envoi.set(true);
    this.serviceOffres
      .creer(requete)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ id }) => {
          this.snackBar.open('Offre enregistrée.', undefined, { duration: 3000 });
          void this.router.navigate(['/offres', id]);
        },
        error: () => this.envoi.set(false),
      });
  }

  private chargerEntreprises(): void {
    this.serviceEntreprises
      .lister()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((liste) => this.entreprises.set([...liste].sort((a, b) => a.nom.localeCompare(b.nom, 'fr-CA'))));
  }
}
