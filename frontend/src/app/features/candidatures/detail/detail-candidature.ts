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
import { Observable, of, switchMap, tap } from 'rxjs';

import { ServiceEntete } from '../../../core/layout/service-entete';
import { Candidature, DateIso, Entreprise, OffreEmploi, Profil } from '../../../core/models/api.models';
import { StatutCandidature } from '../../../core/models/enums';
import { ServiceNotifications } from '../../../core/notifications/service-notifications';
import { ServiceCandidatures } from '../../../core/services/candidatures.service';
import { ServiceEntreprises } from '../../../core/services/entreprises.service';
import { ServiceOffresEmploi } from '../../../core/services/offres-emploi.service';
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
import { ServiceContexteCandidature } from './service-contexte-candidature';
import { OngletCv } from './onglet-cv';
import { OngletLettre } from './onglet-lettre';
import { PanneauScore } from './panneau-score';
import { SectionRelance } from './section-relance';

/** Délai de la relance planifiée quand une candidature est envoyée depuis l'annonce. */
export const JOURS_AVANT_RELANCE = 7;

/** Action en cours, une à la fois : sert à mettre en chargement le bon bouton seulement. */
type Action = 'score' | 'lettre' | 'cv' | 'relance' | 'notes' | 'statut';
/** Étape du chargement de la candidature. */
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
  private readonly contexte = inject(ServiceContexteCandidature);
  private readonly notifications = inject(ServiceNotifications);
  private readonly confirmation = inject(ServiceConfirmation);
  private readonly entete = inject(ServiceEntete);
  private readonly destroyRef = inject(DestroyRef);

  /** Identifiant de la candidature ; un changement recharge tout le détail. */
  readonly id = input.required<string>();
  /** « page » ou « panneau » : change la mise en page et décide si le fil d'Ariane est mis à jour. */
  readonly mode = input<'page' | 'panneau'>('page');
  /** Candidature chargée (avec son offre et son entreprise si disponibles). */
  readonly chargee = output<CandidatureChargee>();
  /** Candidature modifiée (statut, score, relance, notes) : à répercuter sur les listes. */
  readonly modifiee = output<Candidature>();

  /** Étape du chargement, qui choisit entre squelette, erreur et contenu. */
  protected readonly etat = signal<Etat>('chargement');
  /** Candidature affichée, remplacée par la version du serveur après chaque modification. */
  protected readonly candidature = signal<Candidature | null>(null);
  /** Offre et entreprise liées ; elles peuvent rester nulles si leur chargement échoue. */
  protected readonly offre = signal<OffreEmploi | null>(null);
  protected readonly entreprise = signal<Entreprise | null>(null);
  /** Lettre de motivation : celle enregistrée sur la candidature, ou la dernière générée. */
  protected readonly lettre = signal<string | null>(null);
  /** CV adapté : celui enregistré, ou le dernier généré. */
  protected readonly cv = signal<string | null>(null);
  /** Profil de l'utilisateur, pour signer la relance et préparer l'entrevue (null s'il n'existe pas). */
  protected readonly profil = signal<Profil | null>(null);
  /** Offres enregistrées et suggérées : points de comparaison pour le salaire du marché. */
  private readonly offresConnues = signal<(OffreComparable & { id: string })[]>([]);
  /** Action en attente de réponse, ou null. */
  protected readonly actionEnCours = signal<Action | null>(null);
  /** Onglet affiché. Les panneaux sont masqués (hidden) plutôt que retirés du DOM, pour garder leur état. */
  protected readonly ongletActif = signal('apercu');

  /** Notes libres, limitées à 4 000 caractères dans le formulaire. */
  protected readonly notes = new FormControl('', {
    nonNullable: true,
    validators: Validators.maxLength(4000),
  });
  /** Statut choisi dans le formulaire « Changer le statut ». */
  protected readonly nouveauStatut = new FormControl<StatutCandidature | null>(
    null,
    Validators.required,
  );
  /**
   * Commentaire facultatif joint au changement de statut, visible ensuite dans l'historique.
   * Limité à 1 000 caractères, comme dans le domaine.
   */
  protected readonly commentaire = new FormControl('', {
    nonNullable: true,
    validators: Validators.maxLength(1000),
  });

  /** Libellés exposés au gabarit. */
  protected readonly libellesStatut = LIBELLES_STATUT;
  /** Statuts permis depuis le statut actuel ; vide pour une candidature terminée. */
  protected readonly destinations = computed(() => {
    const c = this.candidature();
    return c ? transitionsPossibles(c.statut) : [];
  });
  /** Lien vers l'annonce d'origine (site de l'employeur ou de la source), s'il est connu. */
  protected readonly lienAnnonce = computed(() => this.offre()?.url ?? null);
  /** Une candidature encore en brouillon peut être envoyée depuis l'annonce. */
  protected readonly peutPostuler = computed(() => this.candidature()?.statut === 'Brouillon');
  /** Onglets du détail. L'Historique affiche le nombre d'événements. */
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

  /** Fiche de préparation d'entrevue, recalculée quand l'offre, le profil, le score ou le salaire changent. */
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
      poste: this.offre()?.titre ?? null,
      entreprise: this.entreprise()?.nom ?? null,
      nomComplet: this.profil()?.nomComplet ?? null,
      statut: c.statut,
      dateCandidature: c.dateCandidature,
    });
  });

  /** Charge le contexte partagé une seule fois, puis la candidature à chaque changement d'identifiant. */
  constructor() {
    this.chargerContexte();
    effect(() => {
      const id = this.id();
      untracked(() => this.charger(id));
    });
  }

  /** Profil et offres connues (en cache) : facultatifs, un échec laisse simplement ces sections plus pauvres. */
  private chargerContexte(): void {
    this.contexte
      .obtenir()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(({ profil, offres }) => {
        this.profil.set(profil);
        this.offresConnues.set(offres);
      });
  }

  /**
   * Charge la candidature, puis son offre, puis l'entreprise (chaque appel dépend du précédent).
   * Si seule l'offre ou l'entreprise échoue, on affiche quand même la candidature : l'erreur pleine page
   * est réservée au cas où la candidature elle-même est introuvable.
   */
  protected charger(id: string = this.id()): void {
    this.etat.set('chargement');
    // On vide ce qui est propre à l'ancienne candidature pour ne pas l'afficher, même brièvement, sous la nouvelle.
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
          // Dans le panneau, le fil d'Ariane appartient à la page du tableau : on n'y touche pas.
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
          // Candidature reçue mais offre ou entreprise en échec : on montre ce qu'on a.
          this.etat.set(this.candidature() ? 'pret' : 'erreur');
          this.publierChargement();
        },
      });
  }

  /** Calcule le score de correspondance et l'applique sans recharger toute la candidature. */
  protected calculerScore(): void {
    this.executer('score', this.serviceCandidatures.calculerScore(this.id()), (score) => {
      this.candidature.update((c) => (c ? { ...c, score } : c));
      this.publierModification();
      this.notifications.succes(`Score recalculé : ${score.valeur} sur 100.`);
    });
  }

  /**
   * Fait rédiger une lettre par l'IA.
   * @param ton Ton choisi dans l'onglet Lettre, ou null pour laisser l'API utiliser son ton par défaut.
   */
  protected genererLettre(ton: string | null): void {
    this.executer('lettre', this.serviceCandidatures.genererLettre(this.id(), ton), (lettre) => {
      this.lettre.set(lettre);
      this.notifications.succes('Lettre rédigée.');
    });
  }

  /** Planifie ou déplace la relance, puis relit la candidature pour avoir relanceEstDue à jour. */
  protected planifierRelance(date: DateIso): void {
    this.executerPuisRecharger(
      'relance',
      this.serviceCandidatures.planifierRelance(this.id(), date),
      'Relance planifiée.',
    );
  }

  /** Retire la relance planifiée. */
  protected annulerRelance(): void {
    this.executerPuisRecharger(
      'relance',
      this.serviceCandidatures.annulerRelance(this.id()),
      'Relance annulée.',
    );
  }

  /** Enregistre les notes ; un texte vide ou fait d'espaces efface les notes (null). */
  protected enregistrerNotes(): void {
    const notes = this.notes.value.trim() || null;
    this.executerPuisRecharger(
      'notes',
      this.serviceCandidatures.modifierNotes(this.id(), notes),
      'Notes enregistrées.',
    );
  }

  /**
   * Change le statut depuis le formulaire. Un statut final demande confirmation, puisqu'il ferme la candidature
   * pour de bon. Le formulaire est vidé seulement après le succès, pour ne rien perdre en cas d'erreur.
   */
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
              // La relance n'est permise qu'une fois Postulée : elle doit attendre le changement de statut.
              switchMap(() =>
                this.serviceCandidatures.planifierRelance(this.id(), dateIsoDans(JOURS_AVANT_RELANCE)),
              ),
            ),
          `Candidature postulée. Relance prévue dans ${JOURS_AVANT_RELANCE} jours.`,
        );
      });
  }

  /** Fait rédiger un CV adapté à l'offre. */
  protected genererCv(): void {
    this.executer('cv', this.serviceCandidatures.genererCv(this.id()), (cv) => {
      this.cv.set(cv);
      this.notifications.succes('CV adapté rédigé.');
    });
  }

  /** Export PDF ou Word raté dans un onglet enfant : on affiche le message qu'il fournit. */
  protected exportImpossible(message: string): void {
    this.notifications.erreur(message);
  }

  /** Presse-papiers refusé : on indique la solution de repli manuelle. */
  protected copieImpossible(): void {
    this.notifications.erreur(
      'Copie impossible : sélectionnez le texte et copiez-le manuellement.',
    );
  }

  /** Gabarit commun des actions : marque l'action en cours, lance la requête, appelle « succes » au retour. */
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

  /**
   * Pour les actions dont l'API répond sans corps (204) : on relit la candidature pour afficher l'état du serveur,
   * qui peut avoir recalculé d'autres champs (relance due, historique).
   * @param apres Nettoyage à faire seulement en cas de succès.
   */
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

  /** Prévient le parent (panneau latéral) que la candidature est prête, même si l'offre n'a pas pu être chargée. */
  private publierChargement(): void {
    const candidature = this.candidature();
    if (candidature) {
      this.chargee.emit({ candidature, offre: this.offre(), entreprise: this.entreprise() });
    }
  }

  /** Prévient le parent qu'une modification a eu lieu, pour qu'il mette sa liste à jour. */
  private publierModification(): void {
    const candidature = this.candidature();
    if (candidature) {
      this.modifiee.emit(candidature);
    }
  }

  /**
   * Affiche une version de la candidature. Les notes repartent « intactes » (pristine) pour désactiver
   * le bouton Enregistrer. Une lettre ou un CV absents ne remplacent pas ce qui vient d'être généré.
   */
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
