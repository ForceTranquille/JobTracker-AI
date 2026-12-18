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
import {
  Candidature,
  CompetenceRequise,
  Entreprise,
  OffreEmploi,
} from '../../core/models/api.models';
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
import { EditeurCompetences } from './editeur-competences';

/** État du chargement de la page. */
type Etat = 'chargement' | 'pret' | 'erreur';

/**
 * Détail d'une offre : description, compétences obligatoires et souhaitées, entreprise et candidature liée. On
 * peut y lancer l'analyse IA des compétences ou créer la candidature pour cette offre.
 */
@Component({
  selector: 'app-page-detail-offre',
  imports: [
    EditeurCompetences,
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

  /** État du chargement de l'offre. */
  protected readonly etat = signal<Etat>('chargement');
  /** Offre affichée ; remise à null quand l'identifiant de la route change. */
  protected readonly offre = signal<OffreEmploi | null>(null);
  /** Entreprise de l'offre ; reste null si sa lecture échoue, l'offre s'affiche quand même. */
  protected readonly entreprise = signal<Entreprise | null>(null);
  /** Candidature déjà créée pour cette offre, pour proposer de l'ouvrir plutôt que d'en créer une deuxième. */
  protected readonly candidature = signal<Candidature | null>(null);
  /** Analyse IA en cours. */
  protected readonly analyseEnCours = signal(false);
  /** Création de la candidature en cours ; reste vrai jusqu'à la navigation. */
  protected readonly creationEnCours = signal(false);
  /** L'éditeur de compétences est ouvert. */
  protected readonly editionCompetences = signal(false);
  /** Les compétences modifiées sont en cours d'enregistrement. */
  protected readonly enregistrementCompetences = signal(false);

  /** Compétences exigées par l'offre. */
  protected readonly obligatoires = computed(() =>
    (this.offre()?.competences ?? []).filter((c) => c.importance === 'Obligatoire'),
  );
  /** Compétences « atouts ». */
  protected readonly souhaitees = computed(() =>
    (this.offre()?.competences ?? []).filter((c) => c.importance === 'Souhaitee'),
  );

  constructor() {
    effect(() => {
      const id = this.id();
      // Seul l'identifiant déclenche un rechargement, pas les signaux lus dans charger().
      untracked(() => this.charger(id));
    });
  }

  /**
   * Charge l'offre, puis son entreprise. La liste des candidatures sert seulement à retrouver celle de
   * l'offre : son échec est sans conséquence. Le titre de l'offre passe dans le fil d'Ariane et l'onglet.
   */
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
        // L'offre est arrivée mais pas l'entreprise : on affiche l'offre plutôt qu'une page d'erreur.
        error: () => this.etat.set(this.offre() ? 'pret' : 'erreur'),
      });
  }

  /** Demande à l'IA d'extraire les compétences de la description et annonce combien ont été ajoutées. */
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

  /**
   * Enregistre la liste complète des compétences (les autres champs de l'offre sont renvoyés tels quels).
   * L'API recalcule ensuite le score de la candidature liée, s'il y en a une.
   */
  protected enregistrerCompetences(competences: CompetenceRequise[]): void {
    const offre = this.offre();
    if (!offre) return;
    this.enregistrementCompetences.set(true);
    this.serviceOffres
      .modifier(offre.id, {
        titre: offre.titre,
        description: offre.description,
        entrepriseId: offre.entrepriseId,
        typeEmploi: offre.typeEmploi,
        modeTravail: offre.modeTravail,
        url: offre.url,
        localisation: offre.localisation,
        salaire: offre.salaire,
        datePublication: offre.datePublication,
        competences,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (aJour) => {
          this.offre.set(aJour);
          this.enregistrementCompetences.set(false);
          this.editionCompetences.set(false);
          this.notifications.succes('Compétences enregistrées.');
          this.rafraichirCandidature();
        },
        error: () => this.enregistrementCompetences.set(false),
      });
  }

  /** Relit la candidature liée : son score a pu être recalculé par l'API. */
  private rafraichirCandidature(): void {
    const candidature = this.candidature();
    if (!candidature) return;
    this.serviceCandidatures
      .obtenir(candidature.id)
      .pipe(
        catchError(() => of(candidature)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((c) => this.candidature.set(c));
  }

  /**
   * Crée la candidature pour l'offre et y navigue. Les avertissements (analyse ou score qui ont échoué) sont
   * affichés sans bloquer la création.
   */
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
