import { LiveAnnouncer } from '@angular/cdk/a11y';
import { Dialog, DialogRef } from '@angular/cdk/dialog';
import { Overlay } from '@angular/cdk/overlay';
import { Location } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  effect,
  inject,
  signal,
  untracked,
} from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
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
import { ServiceConfirmation } from '../../../shared/ui/service-confirmation';
import { Squelette } from '../../../shared/ui/squelette';
import {
  DonneesPanneauCandidature,
  ID_TITRE_PANNEAU,
  PanneauCandidature,
} from '../panneau/panneau-candidature';
import { BarreFiltres } from './barre-filtres';
import { CarteTableau } from './carte-tableau';
import { DialogueParametresTableau } from './dialogue-parametres-tableau';
import {
  PARAMS,
  ParamsAdresse,
  Vue,
  filtresDepuisParams,
  paramsDepuisFiltres,
  paramsDepuisVue,
  vueDepuisParams,
} from './etat-url';
import { FiltresTableau, filtrerCartes, filtresActifs } from './filtrer-cartes';
import { OptionFiltre } from './filtre-multiple';
import { grouperParStatut } from './grouper-par-statut';
import { ListeCandidatures } from './liste-candidatures';
import { ParametresTableau, ecrireParametres, lireParametres } from './parametres-tableau';
import { Deplacement, TableauKanban } from './tableau-kanban';

/** Étape du chargement initial, qui choisit entre squelette, message d'erreur et contenu. */
type Etat = 'chargement' | 'pret' | 'erreur';

/**
 * Page Candidatures, à la manière d'Azure Boards : vue Tableau (colonnes par statut, couloirs, limites,
 * colonnes repliables) ou vue Liste (tableau triable), mêmes filtres. Vue, filtres et candidature ouverte
 * vivent dans l'adresse (?vue, ?q, ?entreprise, ?score, ?relance, ?type, ?mode, ?detail) : rechargement,
 * partage et bouton Précédent fonctionnent. Les réglages d'affichage vivent dans localStorage.
 *
 * Changer de statut : glisser-déposer ou menu « Déplacer vers… » de la carte. Mise à jour optimiste,
 * annulée si l'API refuse la transition (422). Chaque déplacement et chaque filtrage est annoncé.
 */
@Component({
  selector: 'app-page-kanban',
  imports: [
    Bouton,
    EntetePage,
    EtatVide,
    Icone,
    Squelette,
    BarreFiltres,
    ListeCandidatures,
    TableauKanban,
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
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly location = inject(Location);
  private readonly dialogue = inject(Dialog);
  private readonly overlay = inject(Overlay);
  /** Ouvre le dialogue de création, depuis l'en-tête ou la colonne Brouillon. */
  protected readonly nouvelleCandidature = inject(ServiceNouvelleCandidature);

  /** Statuts dans l'ordre du cycle de vie. */
  protected readonly statuts = STATUTS_CANDIDATURE;
  /** Étape du chargement ; « Réessayer » relance tout depuis « chargement ». */
  protected readonly etat = signal<Etat>('chargement');
  /** Réglages d'affichage, lus une fois du stockage local puis gardés en mémoire. */
  protected readonly parametres = signal<ParametresTableau>(lireParametres());

  /** Paramètres d'adresse, seule source de vérité pour la vue, les filtres et le panneau ouvert. */
  private readonly params = toSignal(this.route.queryParams, {
    initialValue: this.route.snapshot.queryParams,
  });
  /** Vue affichée, dérivée de l'adresse. */
  protected readonly vue = computed<Vue>(() => vueDepuisParams(this.params()));
  /** Filtres en vigueur, dérivés de l'adresse. */
  protected readonly filtres = computed<FiltresTableau>(() => filtresDepuisParams(this.params()));
  /** Candidature à montrer dans le panneau latéral ; un paramètre vide ou répété est ignoré. */
  private readonly detail = computed(() => {
    const id = this.params()[PARAMS.detail];
    return typeof id === 'string' && id ? id : null;
  });

  /** Données brutes de l'API. Un déplacement met la liste à jour tout de suite, avant la réponse (mise à jour optimiste). */
  private readonly candidatures = signal<Candidature[]>([]);
  private readonly offres = signal<OffreEmploi[]>([]);
  private readonly entreprises = signal<Entreprise[]>([]);

  /**
   * Jointure faite côté client : l'API renvoie les candidatures sans leur offre ni leur entreprise.
   * Une offre ou une entreprise introuvable (supprimée entre-temps) donne un libellé « inconnue » plutôt qu'une carte cassée.
   */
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
        entrepriseId: offre?.entrepriseId ?? null,
        typeEmploi: offre?.typeEmploi ?? null,
        modeTravail: offre?.modeTravail ?? null,
      };
    });
  });

  /** Cartes qui passent les filtres. */
  protected readonly visibles = computed(() => filtrerCartes(this.cartes(), this.filtres()));
  /** Nombre de candidatures par statut, sans filtre : base des limites de travail en cours. */
  protected readonly totaux = computed(() => {
    const groupes = grouperParStatut(this.cartes());
    return Object.fromEntries(STATUTS_CANDIDATURE.map((s) => [s, groupes[s].length])) as Record<
      StatutCandidature,
      number
    >;
  });
  /** Nombre total de candidatures ; à zéro, la page affiche l'état vide d'accueil plutôt que le tableau. */
  protected readonly total = computed(() => this.candidatures().length);
  /** Vrai si au moins un filtre est actif. */
  protected readonly filtrage = computed(() => filtresActifs(this.filtres()));
  /** Résumé affiché sous la barre de filtres : « 3 candidatures sur 12 » quand on filtre, sinon le total. */
  protected readonly resume = computed(() =>
    this.filtrage()
      ? `${pluriel(this.visibles().length, 'candidature')} sur ${this.total()}`
      : pluriel(this.total(), 'candidature'),
  );

  /** Entreprises qui ont au moins une candidature, par ordre alphabétique. */
  protected readonly optionsEntreprises = computed<OptionFiltre[]>(() => {
    const utilisees = new Set(this.cartes().map((c) => c.entrepriseId));
    return this.entreprises()
      .filter((e) => utilisees.has(e.id))
      .map((e) => ({ valeur: e.id, libelle: e.nom }))
      .sort((a, b) => a.libelle.localeCompare(b.libelle, 'fr-CA'));
  });

  /** Délai avant d'annoncer le nombre de résultats, pour ne pas parler à chaque touche. */
  private minuterieAnnonce: ReturnType<typeof setTimeout> | undefined;

  // Panneau latéral
  private panneau: DialogRef<unknown, PanneauCandidature> | null = null;
  private panneauId: string | null = null;
  /** Candidature ouverte par l'adresse au chargement : la fermer ne doit pas quitter la page. */
  private readonly detailInitial = this.route.snapshot.queryParamMap.get(PARAMS.detail);

  /** Lance le chargement et garde le panneau latéral synchronisé avec ?detail. */
  constructor() {
    this.charger();

    // Seul ?detail est suivi : ouvrir le panneau lit d'autres signaux qui ne doivent pas relancer l'effet.
    effect(() => {
      const id = this.detail();
      untracked(() => this.synchroniserPanneau(id));
    });

    // En quittant la page, on oublie le panneau avant de le fermer : sa fermeture ne doit pas toucher l'adresse.
    this.destroyRef.onDestroy(() => {
      clearTimeout(this.minuterieAnnonce);
      const panneau = this.panneau;
      this.panneau = null;
      panneau?.close();
    });
  }

  /**
   * Charge candidatures, offres et entreprises en parallèle. Les trois sont nécessaires pour bâtir les cartes :
   * si un seul appel échoue, toute la page passe en erreur avec un bouton « Réessayer ».
   */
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

  // ---------------------------------------------------------------------------
  // Adresse : vue et filtres
  // ---------------------------------------------------------------------------

  /** Changer de vue ajoute une entrée d'historique : Précédent ramène à la vue d'avant. */
  protected definirVue(vue: Vue): void {
    this.naviguer(paramsDepuisVue(vue), false);
  }

  /**
   * Les filtres remplacent l'entrée d'historique courante, sinon chaque lettre tapée dans la recherche
   * deviendrait un pas de plus pour le bouton Précédent.
   */
  protected definirFiltres(filtres: FiltresTableau): void {
    this.naviguer(paramsDepuisFiltres(filtres), true);
    // Annonce le nombre de résultats une fois la saisie terminée.
    clearTimeout(this.minuterieAnnonce);
    this.minuterieAnnonce = setTimeout(() => {
      const nombre = this.visibles().length;
      void this.annonceur.announce(
        `${pluriel(nombre, 'candidature affichée', 'candidatures affichées')}.`,
        'polite',
      );
    }, 600);
  }

  /**
   * Ouvre le panneau d'une candidature en passant par l'adresse ; l'effet du constructeur fait le reste.
   * L'entrée d'historique ajoutée permet de fermer le panneau avec Précédent.
   */
  protected ouvrirDetail(id: string): void {
    this.naviguer({ [PARAMS.detail]: id }, false);
  }

  /** Fusionne des paramètres dans l'adresse sans quitter la page. */
  private naviguer(params: ParamsAdresse, remplacer: boolean): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: params,
      queryParamsHandling: 'merge',
      replaceUrl: remplacer,
    });
  }

  // ---------------------------------------------------------------------------
  // Paramètres du tableau (localStorage)
  // ---------------------------------------------------------------------------

  /** Applique les réglages tout de suite, puis les écrit dans le stockage local (en silence si c'est impossible). */
  private enregistrerParametres(parametres: ParametresTableau): void {
    this.parametres.set(parametres);
    ecrireParametres(parametres);
  }

  /** Replie ou déplie une colonne et l'annonce, puisque le changement visuel n'est pas perçu au lecteur d'écran. */
  protected basculerColonne(statut: StatutCandidature): void {
    const p = this.parametres();
    const repliee = p.colonnesRepliees.includes(statut);
    this.enregistrerParametres({
      ...p,
      colonnesRepliees: repliee ? p.colonnesRepliees.filter((s) => s !== statut) : [...p.colonnesRepliees, statut],
    });
    void this.annonceur.announce(
      `Colonne ${LIBELLES_STATUT[statut]} ${repliee ? 'dépliée' : 'repliée'}.`,
      'polite',
    );
  }

  /** Replie ou déplie un couloir. Pas d'annonce ici : la barre du couloir porte déjà aria-expanded. */
  protected basculerCouloir(id: string): void {
    const p = this.parametres();
    const replie = p.couloirsReplies.includes(id);
    this.enregistrerParametres({
      ...p,
      couloirsReplies: replie ? p.couloirsReplies.filter((c) => c !== id) : [...p.couloirsReplies, id],
    });
  }

  /** Ouvre « Paramètres du tableau ». Une fermeture sans résultat (Annuler, Échap) ne change rien. */
  protected ouvrirParametres(): void {
    this.dialogue
      .open<ParametresTableau, ParametresTableau>(DialogueParametresTableau, {
        data: this.parametres(),
        ariaLabelledBy: 'titre-parametres-tableau',
        panelClass: 'dialogue-panneau',
        backdropClass: 'dialogue-fond',
        width: '560px',
        autoFocus: 'first-tabbable',
        restoreFocus: true,
      })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((parametres) => {
        if (parametres) {
          this.enregistrerParametres(parametres);
          this.notifications.succes('Paramètres du tableau enregistrés.');
        }
      });
  }

  // ---------------------------------------------------------------------------
  // Panneau latéral (?detail=<id>)
  // ---------------------------------------------------------------------------

  /** Aligne le panneau latéral sur ?detail : ferme celui qui est ouvert s'il ne correspond plus, puis ouvre le nouveau. */
  private synchroniserPanneau(id: string | null): void {
    if (id === this.panneauId) {
      return;
    }
    if (this.panneau) {
      // Fermé par l'adresse (bouton Précédent) : rien d'autre à faire.
      // On remet panneau à null avant close() pour que l'abonnement à closed ne retouche pas l'adresse.
      const panneau = this.panneau;
      this.panneau = null;
      this.panneauId = null;
      panneau.close();
    }
    if (id) {
      this.ouvrirPanneau(id);
    }
  }

  /**
   * Ouvre le panneau latéral d'une candidature. Toute modification faite dans le panneau remonte par surModification
   * pour que la carte se mette à jour sans recharger la page.
   */
  private ouvrirPanneau(id: string): void {
    const reference = this.dialogue.open<unknown, DonneesPanneauCandidature, PanneauCandidature>(
      PanneauCandidature,
      {
        data: { id, surModification: (c) => this.remplacerCandidature(c) },
        ariaLabelledBy: ID_TITRE_PANNEAU,
        panelClass: 'panneau-lateral-cadre',
        backdropClass: ['dialogue-fond', 'panneau-lateral-fond'],
        width: '560px',
        maxWidth: '100vw',
        height: '100%',
        positionStrategy: this.overlay.position().global().top('0').right('0'),
        autoFocus: '[data-fermer]',
        restoreFocus: true,
        closeOnNavigation: false,
      },
    );
    this.panneau = reference;
    this.panneauId = id;
    reference.closed.subscribe(() => {
      // Un autre panneau a déjà pris la place, ou la fermeture vient de l'adresse : ne rien faire.
      if (this.panneau !== reference) {
        return;
      }
      // Fermé par l'utilisateur (Échap, bouton, clic sur le fond) : retirer ?detail de l'adresse.
      this.panneau = null;
      this.panneauId = null;
      // Ouvert depuis la page : revenir en arrière retire l'entrée ajoutée par ouvrirDetail.
      // Ouvert par un lien direct : il n'y a pas d'entrée à défaire, on retire seulement ?detail.
      if (id !== this.detailInitial) {
        this.location.back();
      } else {
        this.naviguer({ [PARAMS.detail]: null }, true);
      }
    });
  }

  /** Remplace une candidature par sa version à jour reçue du serveur. */
  private remplacerCandidature(candidature: Candidature): void {
    this.candidatures.update((liste) => liste.map((c) => (c.id === candidature.id ? candidature : c)));
  }

  // ---------------------------------------------------------------------------
  // Déplacements
  // ---------------------------------------------------------------------------

  /** Glisser-déposer terminé dans le tableau. */
  protected surDeplacement({ carte, statut }: Deplacement): void {
    this.deplacer(carte, statut);
  }

  /** Déplacement commun au glisser-déposer et au menu. Statut final : confirmation d'abord. */
  protected deplacer(carte: CarteTableau, nouveauStatut: StatutCandidature): void {
    const { candidature, titreOffre } = carte;
    const ancienStatut = candidature.statut;
    if (ancienStatut === nouveauStatut) {
      return;
    }
    // La carte change de colonne tout de suite ; on reviendra en arrière en cas de refus ou d'échec.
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
          // L'API répond 204 sans corps : on relit la candidature pour avoir sa version à jour (relance, dates).
          // silencieux : l'erreur est signalée ici avec un message plus précis que celui de l'intercepteur.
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
          this.remplacerCandidature(aJour);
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

  /** Change le statut localement seulement : sert à la mise à jour optimiste et à son annulation. */
  private remplacerStatut(id: string, statut: StatutCandidature): void {
    this.candidatures.update((liste) => liste.map((c) => (c.id === id ? { ...c, statut } : c)));
  }
}
