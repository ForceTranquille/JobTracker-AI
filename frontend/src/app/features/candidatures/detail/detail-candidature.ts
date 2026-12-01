import { DatePipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  effect,
  inject,
  input,
  output,
  signal,
  untracked,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Observable, catchError, forkJoin, of, switchMap, tap } from 'rxjs';

import { ServiceEntete } from '../../../core/layout/service-entete';
import { Candidature, DateIso, Entreprise, OffreEmploi, Profil } from '../../../core/models/api.models';
import { StatutCandidature } from '../../../core/models/enums';
import { ServiceNotifications } from '../../../core/notifications/service-notifications';
import { ServiceCandidatures } from '../../../core/services/candidatures.service';
import { ServiceEntreprises } from '../../../core/services/entreprises.service';
import { ServiceOffresEmploi } from '../../../core/services/offres-emploi.service';
import { ServiceOffresSuggerees } from '../../../core/services/offres-suggerees.service';
import { ServiceProfil } from '../../../core/services/profil.service';
import { dateIsoDans } from '../../../shared/dates';
import { LIBELLES_STATUT } from '../../../shared/libelles';
import { STATUTS_TERMINAUX, transitionsPossibles } from '../../../shared/transitions';
import { Avatar } from '../../../shared/ui/avatar';
import { Bouton } from '../../../shared/ui/bouton';
import { EtatVide } from '../../../shared/ui/etat-vide';
import { Icone } from '../../../shared/ui/icone';
import { Onglet, Onglets } from '../../../shared/ui/onglets';
import { PastilleStatut } from '../../../shared/ui/pastille-statut';
import { ServiceConfirmation } from '../../../shared/ui/service-confirmation';
import { Squelette } from '../../../shared/ui/squelette';
import { BrouillonRelance } from './brouillon-relance';
import { STATUTS_RELANCE, redigerCourrielRelance } from './courriel-relance';
import { Historique } from './historique';
import { OngletEntrevue } from './onglet-entrevue';
import { PanneauSalaire } from './panneau-salaire';
import { preparerEntrevue } from './preparation-entrevue';
import { OffreComparable, estimerSalaire, formaterMontant } from './salaires';
import { OngletCv } from './onglet-cv';
import { OngletLettre } from './onglet-lettre';
import { PanneauScore } from './panneau-score';
import { SectionRelance } from './section-relance';

/** Délai de la relance planifiée quand une candidature est envoyée depuis l'annonce. */
export const JOURS_AVANT_RELANCE = 7;

type Action = 'score' | 'lettre' | 'cv' | 'relance' | 'notes' | 'statut';
type Etat = 'chargement' | 'pret' | 'erreur';

/** Données publiées une fois la candidature chargée (en-tête du panneau latéral). */
export interface CandidatureChargee {
  candidature: Candidature;
  offre: OffreEmploi | null;
  entreprise: Entreprise | null;
}

/**
 * Détail d'une candidature, réutilisé par la page pleine (/candidatures/:id) et par le panneau latéral
 * du tableau (?detail=<id>).
 *   - mode « page » : titre h1, fil d'Ariane et titre du document mis à jour ; ≥ 1024 px, contenu à gauche
 *     (en-tête, onglets Aperçu / Lettre / Historique) et panneau de score collant à droite.
 *   - mode « panneau » : une seule colonne, sans h1 (le titre est dans l'en-tête du panneau).
 * Chaque modification (statut, score, relance, notes) est publiée par « modifiee » : le tableau se met à jour.
 */
@Component({
  selector: 'app-detail-candidature',
  imports: [
    DatePipe,
    ReactiveFormsModule,
    RouterLink,
    Avatar,
    Bouton,
    EtatVide,
    Icone,
    Onglets,
    PastilleStatut,
    Squelette,
    Historique,
    OngletCv, OngletLettre, OngletEntrevue,
    BrouillonRelance,
    PanneauSalaire,
    PanneauScore,
    SectionRelance,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './detail-candidature.html',
  styleUrl: './detail-candidature.scss',
  host: { '[class.panneau-lateral]': 'mode() === "panneau"' },
})
export class DetailCandidature {
  private readonly serviceCandidatures = inject(ServiceCandidatures);
  private readonly serviceOffres = inject(ServiceOffresEmploi);
  private readonly serviceEntreprises = inject(ServiceEntreprises);
  private readonly serviceProfil = inject(ServiceProfil);
  private readonly serviceSuggerees = inject(ServiceOffresSuggerees);
  private readonly notifications = inject(ServiceNotifications);
  private readonly confirmation = inject(ServiceConfirmation);
  private readonly entete = inject(ServiceEntete);
  private readonly destroyRef = inject(DestroyRef);

  readonly id = input.required<string>();
  readonly mode = input<'page' | 'panneau'>('page');
  /** Candidature chargée (avec son offre et son entreprise si disponibles). */
  readonly chargee = output<CandidatureChargee>();
  /** Candidature modifiée (statut, score, relance, notes) : à répercuter sur les listes. */
  readonly modifiee = output<Candidature>();

  protected readonly etat = signal<Etat>('chargement');
  protected readonly candidature = signal<Candidature | null>(null);
  protected readonly offre = signal<OffreEmploi | null>(null);
  protected readonly entreprise = signal<Entreprise | null>(null);
  protected readonly lettre = signal<string | null>(null);
  protected readonly cv = signal<string | null>(null);
  protected readonly profil = signal<Profil | null>(null);
  /** Offres enregistrées et suggérées : points de comparaison pour le salaire du marché. */
  private readonly offresConnues = signal<(OffreComparable & { id: string })[]>([]);
  protected readonly actionEnCours = signal<Action | null>(null);
  protected readonly ongletActif = signal('apercu');

  protected readonly notes = new FormControl('', {
    nonNullable: true,
    validators: Validators.maxLength(4000),
  });
  protected readonly nouveauStatut = new FormControl<StatutCandidature | null>(
    null,
    Validators.required,
  );
  protected readonly commentaire = new FormControl('', {
    nonNullable: true,
    validators: Validators.maxLength(1000),
  });

  protected readonly libellesStatut = LIBELLES_STATUT;
  protected readonly destinations = computed(() => {
    const c = this.candidature();
    return c ? transitionsPossibles(c.statut) : [];
  });
  /** Lien vers l'annonce d'origine (site de l'employeur ou de la source), s'il est connu. */
  protected readonly lienAnnonce = computed(() => this.offre()?.url ?? null);
  /** Une candidature encore en brouillon peut être envoyée depuis l'annonce. */
  protected readonly peutPostuler = computed(() => this.candidature()?.statut === 'Brouillon');
  protected readonly onglets = computed<Onglet[]>(() => [
    { id: 'apercu', libelle: 'Aperçu' },
    { id: 'lettre', libelle: 'Lettre' },
    { id: 'cv', libelle: 'CV adapté' },
    { id: 'entrevue', libelle: 'Entrevue' },
    {
      id: 'historique',
      libelle: 'Historique',
      compteur: this.candidature()?.historique.length ?? null,
    },
  ]);

  /** Salaire annoncé, repère du marché et montant à demander. */
  protected readonly estimationSalaire = computed(() => {
    const offre = this.offre();
    if (!offre) return null;
    const autres = this.offresConnues().filter((o) => o.id !== offre.id);
    return estimerSalaire(offre.titre, offre.salaire, autres, this.candidature()?.score?.valeur ?? null);
  });

  protected readonly preparation = computed(() => {
    const offre = this.offre();
    if (!offre) return null;
    const salaire = this.estimationSalaire();
    return preparerEntrevue({
      offre,
      entreprise: this.entreprise(),
      profil: this.profil(),
      score: this.candidature()?.score ?? null,
      salaireADemander: salaire?.aDemander ? formaterMontant(salaire.aDemander, salaire.devise) : null,
    });
  });

  /** Brouillon de relance, seulement une fois la candidature envoyée et sans décision. */
  protected readonly courrielRelance = computed(() => {
    const c = this.candidature();
    if (!c || !STATUTS_RELANCE.includes(c.statut)) return null;
    return redigerCourrielRelance({
      poste: this.offre()?.titre ?? 'le poste',
      entreprise: this.entreprise()?.nom ?? null,
      nomComplet: this.profil()?.nomComplet ?? null,
      statut: c.statut,
      dateCandidature: c.dateCandidature,
    });
  });

  constructor() {
    this.chargerContexte();
    effect(() => {
      const id = this.id();
      untracked(() => this.charger(id));
    });
  }

  /** Profil et offres connues : facultatifs, un échec laisse simplement ces sections plus pauvres. */
  private chargerContexte(): void {
    const vide = <T>(source: Observable<T[]>) => source.pipe(catchError(() => of([] as T[])));
    forkJoin({
      profil: this.serviceProfil.obtenir().pipe(catchError(() => of(null))),
      offres: vide(this.serviceOffres.lister()),
      nouvelles: vide(this.serviceSuggerees.lister('Nouvelle')),
      ajoutees: vide(this.serviceSuggerees.lister('Ajoutee')),
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(({ profil, offres, nouvelles, ajoutees }) => {
        this.profil.set(profil);
        this.offresConnues.set([...offres, ...nouvelles, ...ajoutees].map(({ id, titre, salaire }) => ({ id, titre, salaire })));
      });
  }

  protected charger(id: string = this.id()): void {
    this.etat.set('chargement');
    this.candidature.set(null);
    this.lettre.set(null);
    this.cv.set(null);
    this.serviceCandidatures
      .obtenir(id)
      .pipe(
        tap((candidature) => this.appliquer(candidature)),
        switchMap((candidature) => this.serviceOffres.obtenir(candidature.offreEmploiId)),
        tap((offre) => {
          this.offre.set(offre);
          if (this.mode() === 'page') {
            this.entete.definirCourant(offre.titre);
          }
        }),
        switchMap((offre) => this.serviceEntreprises.obtenir(offre.entrepriseId)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (entreprise) => {
          this.entreprise.set(entreprise);
          this.etat.set('pret');
          this.publierChargement();
        },
        error: () => {
          this.etat.set(this.candidature() ? 'pret' : 'erreur');
          this.publierChargement();
        },
      });
  }

  protected calculerScore(): void {
    this.executer('score', this.serviceCandidatures.calculerScore(this.id()), (score) => {
      this.candidature.update((c) => (c ? { ...c, score } : c));
      this.publierModification();
      this.notifications.succes(`Score recalculé : ${score.valeur} sur 100.`);
    });
  }

  protected genererLettre(ton: string | null): void {
    this.executer('lettre', this.serviceCandidatures.genererLettre(this.id(), ton), (lettre) => {
      this.lettre.set(lettre);
      this.notifications.succes('Lettre rédigée.');
    });
  }

  protected planifierRelance(date: DateIso): void {
    this.executerPuisRecharger(
      'relance',
      this.serviceCandidatures.planifierRelance(this.id(), date),
      'Relance planifiée.',
    );
  }

  protected annulerRelance(): void {
    this.executerPuisRecharger(
      'relance',
      this.serviceCandidatures.annulerRelance(this.id()),
      'Relance annulée.',
    );
  }

  protected enregistrerNotes(): void {
    const notes = this.notes.value.trim() || null;
    this.executerPuisRecharger(
      'notes',
      this.serviceCandidatures.modifierNotes(this.id(), notes),
      'Notes enregistrées.',
    );
  }

  protected changerStatut(): void {
    const statut = this.nouveauStatut.value;
    if (!statut || this.commentaire.invalid) {
      return;
    }
    const libelle = LIBELLES_STATUT[statut];
    const confirmer: Observable<boolean> = STATUTS_TERMINAUX.includes(statut)
      ? this.confirmation.confirmer({
          titre: `Passer à « ${libelle} » ?`,
          message:
            'La candidature sera terminée : plus de changement de statut ni de relance possible.',
          libelleConfirmer: `Passer à « ${libelle} »`,
          danger: statut !== 'Acceptee',
        })
      : of(true);
    confirmer.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((ok) => {
      if (!ok) {
        return;
      }
      const commentaire = this.commentaire.value.trim() || null;
      this.executerPuisRecharger(
        'statut',
        this.serviceCandidatures.changerStatut(this.id(), statut, commentaire),
        `Statut changé : ${libelle}.`,
        () => {
          this.nouveauStatut.reset();
          this.commentaire.reset();
        },
      );
    });
  }

  /**
   * L'annonce vient de s'ouvrir dans un nouvel onglet (le lien n'est pas bloqué) : au retour, on demande si la
   * candidature a été envoyée. Si oui, elle passe à « Postulée » (date du jour) et une relance est planifiée
   * dans {@link JOURS_AVANT_RELANCE} jours.
   */
  protected annonceOuverte(): void {
    if (!this.peutPostuler() || this.actionEnCours()) {
      return;
    }
    this.confirmation
      .confirmer({
        titre: 'Avez-vous envoyé votre candidature ?',
        message: `Si oui, elle passe à « ${LIBELLES_STATUT.Postulee} » avec la date d’aujourd’hui, et une relance est planifiée dans ${JOURS_AVANT_RELANCE} jours.`,
        libelleConfirmer: 'Oui, c’est envoyé',
        libelleAnnuler: 'Pas encore',
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((ok) => {
        if (!ok) {
          return;
        }
        this.executerPuisRecharger(
          'statut',
          this.serviceCandidatures
            .changerStatut(this.id(), 'Postulee', 'Envoyée sur le site de l’annonce.')
            .pipe(
              switchMap(() =>
                this.serviceCandidatures.planifierRelance(this.id(), dateIsoDans(JOURS_AVANT_RELANCE)),
              ),
            ),
          `Candidature postulée. Relance prévue dans ${JOURS_AVANT_RELANCE} jours.`,
        );
      });
  }

  protected genererCv(): void {
    this.executer('cv', this.serviceCandidatures.genererCv(this.id()), (cv) => {
      this.cv.set(cv);
      this.notifications.succes('CV adapté rédigé.');
    });
  }

  protected exportImpossible(message: string): void {
    this.notifications.erreur(message);
  }

  protected copieImpossible(): void {
    this.notifications.erreur(
      'Copie impossible : sélectionnez le texte et copiez-le manuellement.',
    );
  }

  private executer<T>(action: Action, requete: Observable<T>, succes: (resultat: T) => void): void {
    this.actionEnCours.set(action);
    requete.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (resultat) => {
        this.actionEnCours.set(null);
        succes(resultat);
      },
      // L'intercepteur affiche déjà le message de l'API (ProblemDetails).
      error: () => this.actionEnCours.set(null),
    });
  }

  private executerPuisRecharger(
    action: Action,
    requete: Observable<void>,
    message: string,
    apres?: () => void,
  ): void {
    this.executer(
      action,
      requete.pipe(switchMap(() => this.serviceCandidatures.obtenir(this.id()))),
      (candidature) => {
        this.appliquer(candidature);
        this.publierModification();
        apres?.();
        this.notifications.succes(message);
      },
    );
  }

  private publierChargement(): void {
    const candidature = this.candidature();
    if (candidature) {
      this.chargee.emit({ candidature, offre: this.offre(), entreprise: this.entreprise() });
    }
  }

  private publierModification(): void {
    const candidature = this.candidature();
    if (candidature) {
      this.modifiee.emit(candidature);
    }
  }

  private appliquer(candidature: Candidature): void {
    this.candidature.set(candidature);
    this.notes.setValue(candidature.notes ?? '');
    this.notes.markAsPristine();
    if (candidature.lettreMotivation) {
      this.lettre.set(candidature.lettreMotivation);
    }
    if (candidature.cvAdapte) {
      this.cv.set(candidature.cvAdapte);
    }
  }
}
