import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, DestroyRef, effect, inject, input, signal, untracked } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar } from '@angular/material/snack-bar';
import { RouterLink } from '@angular/router';
import { Observable, switchMap, tap } from 'rxjs';

import { Candidature, DateIso, Entreprise, OffreEmploi } from '../../core/models/api.models';
import { STATUTS_CANDIDATURE, StatutCandidature } from '../../core/models/enums';
import { ServiceCandidatures } from '../../core/services/candidatures.service';
import { ServiceEntreprises } from '../../core/services/entreprises.service';
import { ServiceOffresEmploi } from '../../core/services/offres-emploi.service';
import { LibellePipe } from '../../shared/libelle.pipe';
import { CarteScore } from './carte-score';
import { Historique } from './historique';
import { SectionLettre } from './section-lettre';
import { SectionRelance } from './section-relance';

type Action = 'score' | 'lettre' | 'relance' | 'notes' | 'statut';

@Component({
  selector: 'app-page-detail-candidature',
  imports: [
    DatePipe,
    ReactiveFormsModule,
    RouterLink,
    MatCardModule,
    MatButtonModule,
    MatIconModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatProgressBarModule,
    LibellePipe,
    CarteScore,
    SectionLettre,
    SectionRelance,
    Historique,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './detail-candidature.html',
  styleUrl: './detail-candidature.scss',
})
export class PageDetailCandidature {
  private readonly serviceCandidatures = inject(ServiceCandidatures);
  private readonly serviceOffres = inject(ServiceOffresEmploi);
  private readonly serviceEntreprises = inject(ServiceEntreprises);
  private readonly snackBar = inject(MatSnackBar);
  private readonly destroyRef = inject(DestroyRef);

  /** Paramètre de route :id. */
  readonly id = input.required<string>();

  protected readonly statuts = STATUTS_CANDIDATURE;
  protected readonly candidature = signal<Candidature | null>(null);
  protected readonly offre = signal<OffreEmploi | null>(null);
  protected readonly entreprise = signal<Entreprise | null>(null);
  protected readonly lettre = signal<string | null>(null);
  protected readonly actionEnCours = signal<Action | null>(null);

  protected readonly notes = new FormControl('', { nonNullable: true });
  protected readonly nouveauStatut = new FormControl<StatutCandidature | null>(null, Validators.required);
  protected readonly commentaire = new FormControl('', { nonNullable: true, validators: Validators.maxLength(1000) });

  constructor() {
    effect(() => {
      const id = this.id();
      untracked(() => this.charger(id));
    });
  }

  protected calculerScore(): void {
    this.executer('score', this.serviceCandidatures.calculerScore(this.id()), (score) => {
      this.candidature.update((c) => (c ? { ...c, score } : c));
      this.snackBar.open(`Score calculé : ${score.valeur}/100.`, undefined, { duration: 3000 });
    });
  }

  protected genererLettre(ton: string | null): void {
    this.executer('lettre', this.serviceCandidatures.genererLettre(this.id(), ton), (lettre) => this.lettre.set(lettre));
  }

  protected planifierRelance(date: DateIso): void {
    this.executerPuisRecharger('relance', this.serviceCandidatures.planifierRelance(this.id(), date), 'Relance planifiée.');
  }

  protected annulerRelance(): void {
    this.executerPuisRecharger('relance', this.serviceCandidatures.annulerRelance(this.id()), 'Relance annulée.');
  }

  protected enregistrerNotes(): void {
    const notes = this.notes.value.trim() || null;
    this.executerPuisRecharger('notes', this.serviceCandidatures.modifierNotes(this.id(), notes), 'Notes enregistrées.');
  }

  protected changerStatut(): void {
    const statut = this.nouveauStatut.value;
    if (!statut || this.commentaire.invalid) {
      return;
    }
    const commentaire = this.commentaire.value.trim() || null;
    this.executerPuisRecharger(
      'statut',
      this.serviceCandidatures.changerStatut(this.id(), statut, commentaire),
      'Statut mis à jour.',
      () => {
        this.nouveauStatut.reset();
        this.commentaire.reset();
      },
    );
  }

  protected copieImpossible(): void {
    this.snackBar.open('Impossible de copier : sélectionnez le texte et copiez-le manuellement.', 'Fermer', {
      duration: 5000,
    });
  }

  private executer<T>(action: Action, requete: Observable<T>, succes: (resultat: T) => void): void {
    this.actionEnCours.set(action);
    requete.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (resultat) => {
        this.actionEnCours.set(null);
        succes(resultat);
      },
      error: () => this.actionEnCours.set(null),
    });
  }

  private executerPuisRecharger(action: Action, requete: Observable<void>, message: string, apres?: () => void): void {
    this.executer(
      action,
      requete.pipe(switchMap(() => this.serviceCandidatures.obtenir(this.id()))),
      (candidature) => {
        this.appliquer(candidature);
        apres?.();
        this.snackBar.open(message, undefined, { duration: 3000 });
      },
    );
  }

  private appliquer(candidature: Candidature): void {
    this.candidature.set(candidature);
    this.notes.setValue(candidature.notes ?? '');
    this.notes.markAsPristine();
    if (candidature.lettreMotivation) {
      this.lettre.set(candidature.lettreMotivation);
    }
  }

  private charger(id: string): void {
    this.candidature.set(null);
    this.lettre.set(null);
    this.serviceCandidatures
      .obtenir(id)
      .pipe(
        tap((candidature) => this.appliquer(candidature)),
        switchMap((candidature) => this.serviceOffres.obtenir(candidature.offreEmploiId)),
        tap((offre) => this.offre.set(offre)),
        switchMap((offre) => this.serviceEntreprises.obtenir(offre.entrepriseId)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((entreprise) => this.entreprise.set(entreprise));
  }
}
