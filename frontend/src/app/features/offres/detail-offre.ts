import { DatePipe, DecimalPipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  effect,
  inject,
  input,
  signal,
  untracked,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { catchError, forkJoin, of, switchMap, tap } from 'rxjs';

import { ServiceEntete } from '../../core/layout/service-entete';
import { Candidature, Entreprise, OffreEmploi } from '../../core/models/api.models';
import { ServiceNotifications } from '../../core/notifications/service-notifications';
import { ServiceCandidatures } from '../../core/services/candidatures.service';
import { ServiceEntreprises } from '../../core/services/entreprises.service';
import { ServiceOffresEmploi } from '../../core/services/offres-emploi.service';
import { LibellePipe } from '../../shared/libelle.pipe';
import { Avatar } from '../../shared/ui/avatar';
import { Bouton } from '../../shared/ui/bouton';
import { Carte } from '../../shared/ui/carte';
import { EtatVide } from '../../shared/ui/etat-vide';
import { PastilleStatut } from '../../shared/ui/pastille-statut';
import { Squelette } from '../../shared/ui/squelette';
import { ServiceCreationCandidature } from '../candidatures/creation/service-creation-candidature';

type Etat = 'chargement' | 'pret' | 'erreur';

@Component({
  selector: 'app-page-detail-offre',
  imports: [
    DatePipe,
    DecimalPipe,
    RouterLink,
    LibellePipe,
    Avatar,
    Bouton,
    Carte,
    EtatVide,
    PastilleStatut,
    Squelette,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './detail-offre.html',
  styleUrl: './detail-offre.scss',
})
export class PageDetailOffre {
  private readonly serviceOffres = inject(ServiceOffresEmploi);
  private readonly serviceEntreprises = inject(ServiceEntreprises);
  private readonly serviceCandidatures = inject(ServiceCandidatures);
  private readonly creation = inject(ServiceCreationCandidature);
  private readonly notifications = inject(ServiceNotifications);
  private readonly entete = inject(ServiceEntete);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  /** Paramètre de route :id (withComponentInputBinding). */
  readonly id = input.required<string>();

  protected readonly etat = signal<Etat>('chargement');
  protected readonly offre = signal<OffreEmploi | null>(null);
  protected readonly entreprise = signal<Entreprise | null>(null);
  protected readonly candidature = signal<Candidature | null>(null);
  protected readonly analyseEnCours = signal(false);
  protected readonly creationEnCours = signal(false);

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

  protected charger(id: string = this.id()): void {
    this.etat.set('chargement');
    this.offre.set(null);
    forkJoin({
      offre: this.serviceOffres.obtenir(id),
      candidatures: this.serviceCandidatures
        .lister()
        .pipe(catchError(() => of([] as Candidature[]))),
    })
      .pipe(
        tap(({ offre, candidatures }) => {
          this.offre.set(offre);
          this.candidature.set(candidatures.find((c) => c.offreEmploiId === offre.id) ?? null);
          this.entete.definirCourant(offre.titre);
        }),
        switchMap(({ offre }) => this.serviceEntreprises.obtenir(offre.entrepriseId)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (entreprise) => {
          this.entreprise.set(entreprise);
          this.etat.set('pret');
        },
        error: () => this.etat.set(this.offre() ? 'pret' : 'erreur'),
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
          this.notifications.succes(
            ajoutees > 0
              ? `${ajoutees} compétence${ajoutees > 1 ? 's' : ''} ajoutée${ajoutees > 1 ? 's' : ''} par l’IA.`
              : 'Analyse terminée : aucune nouvelle compétence.',
          );
        },
        error: () => this.analyseEnCours.set(false),
      });
  }

  protected creerCandidature(): void {
    const offre = this.offre();
    if (!offre) {
      return;
    }
    this.creationEnCours.set(true);
    this.creation
      .creerPourOffre(offre.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ candidatureId, avertissements }) => {
          void this.router.navigate(['/candidatures', candidatureId]);
          if (avertissements.length) {
            this.notifications.avertissement(`Candidature créée. ${avertissements.join(' ')}`);
          } else {
            this.notifications.succes('Candidature créée.');
          }
        },
        error: () => this.creationEnCours.set(false),
      });
  }
}
