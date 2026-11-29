import { LiveAnnouncer } from '@angular/cdk/a11y';
import { CdkDragDrop, DragDropModule } from '@angular/cdk/drag-drop';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { HttpErrorResponse } from '@angular/common/http';
import { Observable, forkJoin, of, switchMap } from 'rxjs';

import { ServiceNouvelleCandidature } from '../../../core/actions/service-nouvelle-candidature';
import { messageErreur } from '../../../core/http/message-erreur';
import { Candidature, Entreprise, OffreEmploi } from '../../../core/models/api.models';
import { STATUTS_CANDIDATURE, StatutCandidature } from '../../../core/models/enums';
import { ServiceNotifications } from '../../../core/notifications/service-notifications';
import { ServiceCandidatures } from '../../../core/services/candidatures.service';
import { ServiceEntreprises } from '../../../core/services/entreprises.service';
import { ServiceOffresEmploi } from '../../../core/services/offres-emploi.service';
import { LIBELLES_STATUT } from '../../../shared/libelles';
import { pluriel } from '../../../shared/texte';
import { STATUTS_TERMINAUX } from '../../../shared/transitions';
import { Bouton } from '../../../shared/ui/bouton';
import { EntetePage } from '../../../shared/ui/entete-page';
import { EtatVide } from '../../../shared/ui/etat-vide';
import { Icone } from '../../../shared/ui/icone';
import { PastilleStatut } from '../../../shared/ui/pastille-statut';
import { ServiceConfirmation } from '../../../shared/ui/service-confirmation';
import { Squelette } from '../../../shared/ui/squelette';
import { CarteKanban } from './carte-kanban';
import { CarteTableau } from './carte-tableau';
import { FILTRES_VIDES, FiltresTableau, filtrerCartes, filtresActifs } from './filtrer-cartes';
import { grouperParStatut } from './grouper-par-statut';

type Etat = 'chargement' | 'pret' | 'erreur';

/**
 * Kanban des candidatures : une colonne par statut. Changer de statut par glisser-déposer
 * ou par le menu « Déplacer vers… » de chaque carte. Mise à jour optimiste, annulée si l'API
 * refuse la transition (422), avec le message du domaine. Chaque déplacement est annoncé (aria-live).
 */
@Component({
  selector: 'app-page-kanban',
  imports: [
    DragDropModule,
    Bouton,
    EntetePage,
    EtatVide,
    Icone,
    PastilleStatut,
    Squelette,
    CarteKanban,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './kanban.html',
  styleUrl: './kanban.scss',
})
export class PageKanban {
  private readonly serviceCandidatures = inject(ServiceCandidatures);
  private readonly serviceOffres = inject(ServiceOffresEmploi);
  private readonly serviceEntreprises = inject(ServiceEntreprises);
  private readonly notifications = inject(ServiceNotifications);
  private readonly confirmation = inject(ServiceConfirmation);
  private readonly annonceur = inject(LiveAnnouncer);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly nouvelleCandidature = inject(ServiceNouvelleCandidature);

  protected readonly statuts = STATUTS_CANDIDATURE;
  protected readonly etat = signal<Etat>('chargement');
  protected readonly filtres = signal<FiltresTableau>(FILTRES_VIDES);

  private readonly candidatures = signal<Candidature[]>([]);
  private readonly offres = signal<OffreEmploi[]>([]);
  private readonly entreprises = signal<Entreprise[]>([]);

  private readonly cartes = computed<CarteTableau[]>(() => {
    const offresParId = new Map(this.offres().map((o) => [o.id, o]));
    const nomsEntreprises = new Map(this.entreprises().map((e) => [e.id, e.nom]));
    return this.candidatures().map((candidature) => {
      const offre = offresParId.get(candidature.offreEmploiId);
      return {
        statut: candidature.statut,
        candidature,
        titreOffre: offre?.titre ?? 'Offre inconnue',
        nomEntreprise: (offre && nomsEntreprises.get(offre.entrepriseId)) ?? 'Entreprise inconnue',
        activiteLe: candidature.updatedAtUtc ?? candidature.createdAtUtc,
      };
    });
  });

  protected readonly visibles = computed(() => filtrerCartes(this.cartes(), this.filtres()));
  protected readonly colonnes = computed(() => grouperParStatut(this.visibles()));
  protected readonly total = computed(() => this.candidatures().length);
  protected readonly filtrage = computed(() => filtresActifs(this.filtres()));
  protected readonly resume = computed(() =>
    this.filtrage()
      ? `${pluriel(this.visibles().length, 'candidature')} sur ${this.total()}`
      : pluriel(this.total(), 'candidature'),
  );

  constructor() {
    this.charger();
  }

  protected charger(): void {
    this.etat.set('chargement');
    forkJoin({
      candidatures: this.serviceCandidatures.lister(),
      offres: this.serviceOffres.lister(),
      entreprises: this.serviceEntreprises.lister(),
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ candidatures, offres, entreprises }) => {
          this.candidatures.set(candidatures);
          this.offres.set(offres);
          this.entreprises.set(entreprises);
          this.etat.set('pret');
        },
        error: () => this.etat.set('erreur'),
      });
  }

  protected definirRecherche(evenement: Event): void {
    const recherche = (evenement.target as HTMLInputElement).value;
    this.filtres.update((f) => ({ ...f, recherche }));
  }

  protected definirScore(evenement: Event): void {
    const valeur = (evenement.target as HTMLSelectElement).value;
    this.filtres.update((f) => ({ ...f, scoreMinimum: valeur ? Number(valeur) : null }));
  }

  protected definirRelance(evenement: Event): void {
    const relanceDue = (evenement.target as HTMLInputElement).checked;
    this.filtres.update((f) => ({ ...f, relanceDue }));
  }

  protected reinitialiser(): void {
    this.filtres.set(FILTRES_VIDES);
  }

  protected deposer(
    evenement: CdkDragDrop<StatutCandidature, StatutCandidature, CarteTableau>,
  ): void {
    if (evenement.previousContainer === evenement.container) {
      return;
    }
    this.deplacer(evenement.item.data, evenement.container.data);
  }

  /** Déplacement commun au glisser-déposer et au menu. Statut final : confirmation d'abord. */
  protected deplacer(carte: CarteTableau, nouveauStatut: StatutCandidature): void {
    const { candidature, titreOffre } = carte;
    const ancienStatut = candidature.statut;
    if (ancienStatut === nouveauStatut) {
      return;
    }
    this.remplacerStatut(candidature.id, nouveauStatut);

    const confirmation: Observable<boolean> = STATUTS_TERMINAUX.includes(nouveauStatut)
      ? this.confirmation.confirmer({
          titre: `Passer à « ${LIBELLES_STATUT[nouveauStatut]} » ?`,
          message: `« ${titreOffre} » sera terminée : plus de changement de statut ni de relance possible.`,
          libelleConfirmer: `Passer à « ${LIBELLES_STATUT[nouveauStatut]} »`,
          danger: nouveauStatut !== 'Acceptee',
        })
      : of(true);

    confirmation
      .pipe(
        switchMap((ok) => {
          if (!ok) {
            this.remplacerStatut(candidature.id, ancienStatut);
            return of(null);
          }
          return this.serviceCandidatures
            .changerStatut(candidature.id, nouveauStatut, null, { silencieux: true })
            .pipe(switchMap(() => this.serviceCandidatures.obtenir(candidature.id)));
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (aJour) => {
          if (!aJour) {
            return;
          }
          this.candidatures.update((liste) => liste.map((c) => (c.id === aJour.id ? aJour : c)));
          void this.annonceur.announce(
            `« ${titreOffre} » déplacée vers ${LIBELLES_STATUT[nouveauStatut]}.`,
            'polite',
          );
        },
        error: (erreur: unknown) => {
          this.remplacerStatut(candidature.id, ancienStatut);
          const detail = erreur instanceof HttpErrorResponse ? messageErreur(erreur) : '';
          this.notifications.erreur(
            `Impossible de passer à « ${LIBELLES_STATUT[nouveauStatut]} ». ${detail} La carte est revenue dans « ${LIBELLES_STATUT[ancienStatut]} ».`,
          );
        },
      });
  }

  private remplacerStatut(id: string, statut: StatutCandidature): void {
    this.candidatures.update((liste) => liste.map((c) => (c.id === id ? { ...c, statut } : c)));
  }
}
