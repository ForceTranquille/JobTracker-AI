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

  protected readonly statuts = STATUTS_SUGGESTION;
  protected readonly seuils = SEUILS_SCORE;
  protected readonly urlAide = URL_AIDE_ADZUNA;

  protected readonly ongletActif = signal<StatutSuggestion>('Nouvelle');
  protected readonly modes = MODES_TRAVAIL;
  protected readonly libellesMode = LIBELLES_MODE_TRAVAIL;
  protected readonly modeNonPrecise = MODE_NON_PRECISE;
  protected readonly libellePays = libellePays;
  protected readonly filtres = signal<FiltresOffres>(FILTRES_VIDES);
  protected readonly scoreMin = computed(() => this.filtres().scoreMin);
  protected readonly nombreFiltres = computed(() => nombreFiltresActifs(this.filtres()));
  protected readonly titreAucuneOffre = computed(() =>
    this.nombreFiltres() === 1 && this.scoreMin() !== null
      ? `Aucune offre avec un score de ${this.scoreMin()} ou plus`
      : 'Aucune offre ne correspond à ces filtres',
  );
  protected readonly etat = signal<Etat>('chargement');
  private readonly offres = signal<OffreSuggeree[]>([]);
  protected readonly actualisation = signal(false);
  protected readonly occupees = signal<ReadonlySet<string>>(new Set());

  protected readonly resume = this.service.resume;
  protected readonly visibles = computed(() => offresVisibles(this.offres(), this.filtres()));
  protected readonly competences = computed(() => competencesDisponibles(this.offres()));
  protected readonly paysDisponibles = computed(() => valeursDistinctes(this.offres().map((o) => o.pays ?? 'ca')));
  protected readonly veillesDisponibles = computed(() => valeursDistinctes(this.offres().map((o) => o.nomVeille)));
  protected readonly nombreChargees = computed(() => this.offres().length);
  protected readonly estExemple = computed(
    () =>
      this.resume()?.fournisseur.split(' + ').includes(SOURCE_EXEMPLE) ||
      (this.resume() === null && this.offres().some((o) => o.source === SOURCE_EXEMPLE)),
  );
  protected readonly jamaisCollecte = computed(() => {
    const resume = this.resume();
    return resume !== null && resume.derniereCollecteUtc === null;
  });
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

  protected changerOnglet(id: string): void {
    const statut = id as StatutSuggestion;
    if (statut === this.ongletActif()) {
      return;
    }
    this.ongletActif.set(statut);
    this.charger();
  }

  protected definirScore(evenement: Event): void {
    const valeur = (evenement.target as HTMLSelectElement).value;
    this.modifierFiltres({ scoreMin: valeur ? Number(valeur) : null });
  }

  /** Filtres texte : la valeur vide de la liste retire le filtre. */
  protected definir(cle: 'competence' | 'pays' | 'veille', evenement: Event): void {
    const valeur = (evenement.target as HTMLSelectElement).value;
    this.modifierFiltres({ [cle]: valeur || null });
  }

  protected definirMode(evenement: Event): void {
    const valeur = (evenement.target as HTMLSelectElement).value;
    this.modifierFiltres({ mode: (valeur || null) as FiltreMode | null });
  }

  protected definirSuivies(evenement: Event): void {
    this.modifierFiltres({ suiviesSeulement: (evenement.target as HTMLInputElement).checked });
  }

  protected retirerFiltre(): void {
    this.filtres.set(FILTRES_VIDES);
    this.annoncerNombre();
  }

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
          liste.map((o) => (memeEmployeur(o.nomEntreprise, offre.nomEntreprise) ? { ...o, entrepriseSuivie: true } : o)),
        );
        this.notifications.succes(`Vous suivez maintenant « ${offre.nomEntreprise} ».`);
      });
  }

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

  protected restaurer(offre: OffreSuggeree): void {
    this.executer(offre, this.service.restaurer(offre.id), () =>
      this.notifications.info(`« ${offre.titre} » remise parmi les nouvelles offres.`),
    );
  }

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
        const cible = liens[Math.min(Math.max(index, 0), liens.length - 1)];
        (cible ?? racine.querySelector<HTMLElement>(`#panneau-${this.ongletActif()}`))?.focus();
      },
      { injector: this.injecteur },
    );
  }

  private annoncerNombre(): void {
    const nombre = this.visibles().length;
    void this.annonceur.announce(
      nombre === 0 ? 'Aucune offre affichée' : pluriel(nombre, 'offre affichée', 'offres affichées'),
      'polite',
    );
  }
}
