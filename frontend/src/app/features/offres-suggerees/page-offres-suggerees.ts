import { LiveAnnouncer } from '@angular/cdk/a11y';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  Injector,
  afterNextRender,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { Observable } from 'rxjs';

import { OffreSuggeree } from '../../core/models/api.models';
import { MODES_TRAVAIL, STATUTS_SUGGESTION, StatutSuggestion } from '../../core/models/enums';
import { ServiceNotifications } from '../../core/notifications/service-notifications';
import { SOURCE_EXEMPLE, ServiceOffresSuggerees } from '../../core/services/offres-suggerees.service';
import { ServiceVeilles } from '../../core/services/veilles.service';
import { LIBELLES_MODE_TRAVAIL } from '../../shared/libelles';
import { pluriel } from '../../shared/texte';
import { Bouton } from '../../shared/ui/bouton';
import { EntetePage } from '../../shared/ui/entete-page';
import { EtatVide } from '../../shared/ui/etat-vide';
import { Icone } from '../../shared/ui/icone';
import { Onglet, Onglets } from '../../shared/ui/onglets';
import { Squelette } from '../../shared/ui/squelette';
import { CarteOffreSuggeree } from './carte-offre-suggeree';
import {
  FILTRES_VIDES,
  FiltreMode,
  FiltresOffres,
  LIBELLES_ONGLET,
  MODE_NON_PRECISE,
  SEUILS_SCORE,
  competencesDisponibles,
  memeEmployeur,
  messageCollecte,
  nombreFiltresActifs,
  offresVisibles,
  valeursDistinctes,
} from './offres-suggerees';
import { libellePays } from '../veilles/pays';

/** État du chargement de l'onglet courant. */
type Etat = 'chargement' | 'pret' | 'erreur';

/** Section du README qui explique comment obtenir et configurer les clés Adzuna. */
export const URL_AIDE_ADZUNA = 'https://github.com/ForceTranquille/JobTracker-AI#offres-suggérées';

/**
 * Offres suggérées : offres collectées chaque jour (Adzuna, Jooble ou offres d'exemple), triées par score.
 * Onglets Nouvelles | Ignorées | Ajoutées ; filtres par score, compétence, mode de travail, pays, veille et
 * entreprises suivies ; « Actualiser maintenant », suivi d'un employeur et ajout aux candidatures en un clic.
 */
@Component({
  selector: 'app-page-offres-suggerees',
  imports: [RouterLink, Bouton, CarteOffreSuggeree, EntetePage, EtatVide, Icone, Onglets, Squelette],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './page-offres-suggerees.html',
  styleUrl: './page-offres-suggerees.scss',
})
export class PageOffresSuggerees {
  private readonly service = inject(ServiceOffresSuggerees);
  private readonly serviceVeilles = inject(ServiceVeilles);
  private readonly notifications = inject(ServiceNotifications);
  private readonly annonceur = inject(LiveAnnouncer);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly injecteur = inject(Injector);
  private readonly hote = inject<ElementRef<HTMLElement>>(ElementRef);

  /** Statuts dans l'ordre des onglets. */
  protected readonly statuts = STATUTS_SUGGESTION;
  /** Seuils du filtre « Score minimal ». */
  protected readonly seuils = SEUILS_SCORE;
  /** Lien d'aide affiché quand seules des offres d'exemple sont disponibles. */
  protected readonly urlAide = URL_AIDE_ADZUNA;

  /** Onglet affiché ; chaque onglet relit ses offres auprès de l'API. */
  protected readonly ongletActif = signal<StatutSuggestion>('Nouvelle');
  /** Modes de travail du filtre. */
  protected readonly modes = MODES_TRAVAIL;
  /** Libellés des modes de travail, exposés au gabarit. */
  protected readonly libellesMode = LIBELLES_MODE_TRAVAIL;
  /** Valeur du filtre pour les offres sans mode de travail connu. */
  protected readonly modeNonPrecise = MODE_NON_PRECISE;
  /** Nom français d'un pays, exposé au gabarit. */
  protected readonly libellePays = libellePays;
  /** Filtres appliqués côté client ; ils sont gardés quand on change d'onglet. */
  protected readonly filtres = signal<FiltresOffres>(FILTRES_VIDES);
  /** Score minimal choisi, null sans filtre. */
  protected readonly scoreMin = computed(() => this.filtres().scoreMin);
  /** Nombre de filtres actifs, pour le bouton « Effacer les filtres ». */
  protected readonly nombreFiltres = computed(() => nombreFiltresActifs(this.filtres()));
  /** Titre de l'état vide : on nomme le seuil de score quand c'est le seul filtre en cause. */
  protected readonly titreAucuneOffre = computed(() =>
    this.nombreFiltres() === 1 && this.scoreMin() !== null
      ? `Aucune offre avec un score de ${this.scoreMin()} ou plus`
      : 'Aucune offre ne correspond à ces filtres',
  );
  /** État du chargement de l'onglet. */
  protected readonly etat = signal<Etat>('chargement');
  /** Offres de l'onglet courant, telles que renvoyées par l'API, avant filtres et tri. */
  private readonly offres = signal<OffreSuggeree[]>([]);
  /** Collecte manuelle en cours. */
  protected readonly actualisation = signal(false);
  /** Offres dont une action (ajout, ignorer, restaurer) attend la réponse de l'API. */
  protected readonly occupees = signal<ReadonlySet<string>>(new Set());

  /** Résumé partagé avec la navigation : nombre de nouvelles offres, fournisseurs, dernière collecte. */
  protected readonly resume = this.service.resume;
  /** Offres filtrées puis triées, comme l'API (score décroissant, puis date). */
  protected readonly visibles = computed(() => offresVisibles(this.offres(), this.filtres()));
  /** Compétences du filtre, des plus fréquentes dans les offres chargées aux compétences courantes absentes. */
  protected readonly competences = computed(() => competencesDisponibles(this.offres()));
  /** Pays présents dans les offres chargées ; une offre sans pays compte pour le Canada. */
  protected readonly paysDisponibles = computed(() => valeursDistinctes(this.offres().map((o) => o.pays ?? 'ca')));
  /** Veilles qui ont trouvé au moins une des offres chargées. */
  protected readonly veillesDisponibles = computed(() => valeursDistinctes(this.offres().map((o) => o.nomVeille)));
  /** Offres chargées, filtres ignorés : distingue « aucune offre » de « rien pour ces filtres ». */
  protected readonly nombreChargees = computed(() => this.offres().length);
  /**
   * Vrai si les offres viennent du fournisseur d'exemple (aucune clé configurée). Le résumé fait foi ; tant
   * qu'il n'est pas arrivé, on se fie à la source des offres chargées.
   */
  protected readonly estExemple = computed(
    () =>
      this.resume()?.fournisseur.split(' + ').includes(SOURCE_EXEMPLE) ||
      (this.resume() === null && this.offres().some((o) => o.source === SOURCE_EXEMPLE)),
  );
  /** Aucune collecte n'a encore eu lieu : l'état vide invite à lancer la première. */
  protected readonly jamaisCollecte = computed(() => {
    const resume = this.resume();
    return resume !== null && resume.derniereCollecteUtc === null;
  });
  /** Onglets de la page ; seul « Nouvelles » affiche un compteur. */
  protected readonly onglets = computed<Onglet[]>(() =>
    this.statuts.map((statut) => ({
      id: statut,
      libelle: LIBELLES_ONGLET[statut],
      compteur: statut === 'Nouvelle' ? (this.resume()?.nombreNouvelles ?? null) : null,
    })),
  );

  constructor() {
    this.service.rafraichirResume();
    this.charger();
  }

  /** Passe à un autre onglet et charge ses offres ; recliquer l'onglet actif ne recharge rien. */
  protected changerOnglet(id: string): void {
    const statut = id as StatutSuggestion;
    if (statut === this.ongletActif()) {
      return;
    }
    this.ongletActif.set(statut);
    this.charger();
  }

  /** Applique le seuil choisi dans la liste ; la valeur vide retire le filtre. */
  protected definirScore(evenement: Event): void {
    const valeur = (evenement.target as HTMLSelectElement).value;
    this.modifierFiltres({ scoreMin: valeur ? Number(valeur) : null });
  }

  /** Filtres texte : la valeur vide de la liste retire le filtre. */
  protected definir(cle: 'competence' | 'pays' | 'veille', evenement: Event): void {
    const valeur = (evenement.target as HTMLSelectElement).value;
    this.modifierFiltres({ [cle]: valeur || null });
  }

  /** Applique le filtre de mode de travail, y compris « Non précisé ». */
  protected definirMode(evenement: Event): void {
    const valeur = (evenement.target as HTMLSelectElement).value;
    this.modifierFiltres({ mode: (valeur || null) as FiltreMode | null });
  }

  /** Limite ou non la liste aux entreprises suivies. */
  protected definirSuivies(evenement: Event): void {
    this.modifierFiltres({ suiviesSeulement: (evenement.target as HTMLInputElement).checked });
  }

  /** Efface tous les filtres et annonce le nouveau nombre d'offres. */
  protected retirerFiltre(): void {
    this.filtres.set(FILTRES_VIDES);
    this.annoncerNombre();
  }

  /**
   * Fusionne le changement dans les filtres, puis annonce le nombre d'offres affichées aux lecteurs d'écran.
   */
  private modifierFiltres(changement: Partial<FiltresOffres>): void {
    this.filtres.update((f) => ({ ...f, ...changement }));
    this.annoncerNombre();
  }

  /** Suit l'employeur : ses offres sont recherchées à chaque collecte et marquées « Entreprise suivie ». */
  protected suivre(offre: OffreSuggeree): void {
    this.serviceVeilles
      .suivreEntreprise(offre.nomEntreprise)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.offres.update((liste) =>
          // Toutes les offres du même employeur sont marquées, même si son nom s'écrit un peu autrement.
          liste.map((o) => (memeEmployeur(o.nomEntreprise, offre.nomEntreprise) ? { ...o, entrepriseSuivie: true } : o)),
        );
        this.notifications.succes(`Vous suivez maintenant « ${offre.nomEntreprise} ».`);
      });
  }

  /**
   * Charge les offres de l'onglet actif. Une réponse qui arrive après un changement d'onglet est ignorée, pour
   * ne pas afficher les offres d'un onglet sous un autre.
   */
  protected charger(): void {
    const statut = this.ongletActif();
    this.etat.set('chargement');
    this.service
      .lister(statut)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (offres) => {
          if (statut !== this.ongletActif()) {
            return;
          }
          this.offres.set(offres);
          this.etat.set('pret');
          this.annoncerNombre();
        },
        error: () => this.etat.set('erreur'),
      });
  }

  /**
   * Lance une collecte tout de suite, sans attendre la collecte quotidienne. En cas d'erreurs partielles, la
   * notification donne le bilan et la première erreur ; l'onglet « Nouvelles » est relu s'il est affiché.
   */
  protected actualiser(): void {
    if (this.actualisation()) {
      return;
    }
    this.actualisation.set(true);
    this.service
      .actualiser()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (resultat) => {
          this.actualisation.set(false);
          if (resultat.erreurs.length > 0) {
            this.notifications.avertissement(
              `${messageCollecte(resultat)}. ${pluriel(resultat.erreurs.length, 'erreur', 'erreurs')} : ${resultat.erreurs[0]}`,
            );
          } else {
            this.notifications.succes(messageCollecte(resultat));
          }
          if (this.ongletActif() === 'Nouvelle') {
            this.charger();
          }
        },
        error: () => this.actualisation.set(false),
      });
  }

  /** Ajoute l'offre aux candidatures (en brouillon) ; la notification permet d'ouvrir la candidature créée. */
  protected ajouter(offre: OffreSuggeree): void {
    this.executer(offre, this.service.ajouter(offre.id), (resultat) => {
      const notification = this.notifications.succes(
        `« ${offre.titre} » ajoutée à vos candidatures (brouillon).`,
        'Voir la candidature',
      );
      notification
        .onAction()
        .subscribe(() => void this.router.navigate(['/candidatures', resultat.candidatureId]));
    });
  }

  /** Ignore l'offre ; « Annuler » dans la notification la restaure aussitôt. */
  protected ignorer(offre: OffreSuggeree): void {
    this.executer(offre, this.service.ignorer(offre.id), () => {
      const notification = this.notifications.info(`« ${offre.titre} » ignorée.`, 'Annuler');
      notification.onAction().subscribe(() => {
        this.service.restaurer(offre.id).subscribe(() => {
          if (this.ongletActif() === 'Nouvelle') {
            this.charger();
          }
        });
      });
    });
  }

  /** Remet une offre ignorée parmi les nouvelles. */
  protected restaurer(offre: OffreSuggeree): void {
    this.executer(offre, this.service.restaurer(offre.id), () =>
      this.notifications.info(`« ${offre.titre} » remise parmi les nouvelles offres.`),
    );
  }

  /** Vrai pendant qu'une action sur cette offre attend la réponse de l'API. */
  protected estOccupee(id: string): boolean {
    return this.occupees().has(id);
  }

  /** Lance l'action, retire la carte de la liste en cas de succès et déplace le focus sur la carte suivante. */
  private executer<T>(
    offre: OffreSuggeree,
    action: Observable<T>,
    succes: (resultat: T) => void,
  ): void {
    if (this.estOccupee(offre.id)) {
      return;
    }
    // La position est notée avant le retrait : la carte suivante prendra cette place dans la liste.
    const index = this.visibles().findIndex((o) => o.id === offre.id);
    this.basculerOccupee(offre.id, true);
    action.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (resultat) => {
        this.basculerOccupee(offre.id, false);
        this.offres.update((liste) => liste.filter((o) => o.id !== offre.id));
        succes(resultat);
        this.focaliserApres(index);
      },
      error: () => this.basculerOccupee(offre.id, false),
    });
  }

  /** Marque l'offre comme occupée ou libre ; un nouvel ensemble est créé pour que le signal change. */
  private basculerOccupee(id: string, occupee: boolean): void {
    this.occupees.update((courant) => {
      const suivant = new Set(courant);
      if (occupee) {
        suivant.add(id);
      } else {
        suivant.delete(id);
      }
      return suivant;
    });
  }

  /** Après le retrait d'une carte : focus sur le titre de la carte qui prend sa place, sinon sur le panneau. */
  private focaliserApres(index: number): void {
    afterNextRender(
      () => {
        const racine = this.hote.nativeElement;
        const liens = racine.querySelectorAll<HTMLElement>('.liste-offres .titre__lien');
        // Si c'était la dernière carte, le focus va à la précédente ; sans carte, au panneau de l'onglet.
        const cible = liens[Math.min(Math.max(index, 0), liens.length - 1)];
        (cible ?? racine.querySelector<HTMLElement>(`#panneau-${this.ongletActif()}`))?.focus();
      },
      { injector: this.injecteur },
    );
  }

  /** Annonce poliment le nombre d'offres affichées, puisque la liste change sans que le focus bouge. */
  private annoncerNombre(): void {
    const nombre = this.visibles().length;
    void this.annonceur.announce(
      nombre === 0 ? 'Aucune offre affichée' : pluriel(nombre, 'offre affichée', 'offres affichées'),
      'polite',
    );
  }
}
