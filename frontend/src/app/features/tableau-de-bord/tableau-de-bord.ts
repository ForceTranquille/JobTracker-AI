import { DatePipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { catchError, forkJoin, of } from 'rxjs';

import { ServiceNouvelleCandidature } from '../../core/actions/service-nouvelle-candidature';
import {
  Candidature,
  CompetenceAApprendre,
  Entreprise,
  OffreEmploi,
  OffreSuggeree,
  Profil,
} from '../../core/models/api.models';
import { STATUTS_CANDIDATURE } from '../../core/models/enums';
import { ServiceCandidatures } from '../../core/services/candidatures.service';
import { ServiceCompetences } from '../../core/services/competences.service';
import { ServiceEntreprises } from '../../core/services/entreprises.service';
import { ServiceOffresSuggerees } from '../../core/services/offres-suggerees.service';
import { ServiceOffresEmploi } from '../../core/services/offres-emploi.service';
import { ServiceProfil } from '../../core/services/profil.service';
import { dateRelative } from '../../shared/dates';
import { LIBELLES_STATUT } from '../../shared/libelles';
import { pluriel } from '../../shared/texte';
import { Avatar } from '../../shared/ui/avatar';
import { Bouton } from '../../shared/ui/bouton';
import { Carte } from '../../shared/ui/carte';
import { EntetePage } from '../../shared/ui/entete-page';
import { EtatVide } from '../../shared/ui/etat-vide';
import { Icone } from '../../shared/ui/icone';
import { PastilleScore } from '../../shared/ui/pastille-score';
import { PastilleStatut } from '../../shared/ui/pastille-statut';
import { Squelette } from '../../shared/ui/squelette';
import { MINIMUM_ENVOIS_FIABLE, calculerIndicateurs, statistiquesParSource } from './indicateurs';
import { RecapitulatifDuJour } from './recapitulatif-du-jour';

/** État du chargement des données principales. */
type Etat = 'chargement' | 'pret' | 'erreur';

/** Ligne de liste : la candidature avec le titre de son offre et le nom de l'entreprise. */
interface Ligne {
  candidature: Candidature;
  titre: string;
  entreprise: string;
  quand: string;
}

/** Page d'accueil après connexion : indicateurs, relances dues, dernières candidatures, compétences. */
@Component({
  selector: 'app-page-tableau-de-bord',
  imports: [
    RecapitulatifDuJour,
    DatePipe,
    RouterLink,
    Avatar,
    Bouton,
    Carte,
    EntetePage,
    EtatVide,
    Icone,
    PastilleScore,
    PastilleStatut,
    Squelette,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './tableau-de-bord.html',
  styleUrl: './tableau-de-bord.scss',
})
export class PageTableauDeBord {
  private readonly serviceCandidatures = inject(ServiceCandidatures);
  private readonly serviceOffres = inject(ServiceOffresEmploi);
  private readonly serviceEntreprises = inject(ServiceEntreprises);
  private readonly serviceCompetences = inject(ServiceCompetences);
  private readonly serviceProfil = inject(ServiceProfil);
  private readonly serviceSuggestions = inject(ServiceOffresSuggerees);
  private readonly destroyRef = inject(DestroyRef);
  /** Ouvre l'assistant de nouvelle candidature depuis la page. */
  protected readonly nouvelleCandidature = inject(ServiceNouvelleCandidature);

  /** État des données principales ; compétences, profil et suggestions arrivent à part. */
  protected readonly etat = signal<Etat>('chargement');
  private readonly candidatures = signal<Candidature[]>([]);
  /** Candidatures dont la relance est due, lues à part auprès de l'API. */
  private readonly relances = signal<Candidature[]>([]);
  private readonly offres = signal<OffreEmploi[]>([]);
  private readonly entreprises = signal<Entreprise[]>([]);
  /** Compétences à apprendre ; null pendant le chargement, liste vide si l'appel échoue. */
  protected readonly competences = signal<CompetenceAApprendre[] | null>(null);
  /** undefined pendant le chargement, null s'il n'existe pas encore : la liste de démarrage en dépend. */
  protected readonly profil = signal<Profil | null | undefined>(undefined);
  /** Offres suggérées déjà ajoutées aux candidatures, pour attribuer une source à chaque candidature. */
  private readonly ajoutees = signal<OffreSuggeree[]>([]);
  /** Résumé des offres suggérées (carte « Offres suggérées ») ; null tant qu'il n'est pas chargé. */
  protected readonly suggestions = this.serviceSuggestions.resume;

  /** Statuts dans l'ordre du parcours. */
  protected readonly statuts = STATUTS_CANDIDATURE;
  /** Libellés des statuts, exposés au gabarit. */
  protected readonly libellesStatut = LIBELLES_STATUT;
  /** Chiffres clés calculés à partir des candidatures. */
  protected readonly indicateurs = computed(() => calculerIndicateurs(this.candidatures()));
  /** Taux de réponse par source, avec une mise en garde sous MINIMUM_ENVOIS_FIABLE envois. */
  protected readonly sources = computed(() =>
    statistiquesParSource(this.candidatures(), this.ajoutees()).map((s) => ({
      ...s,
      texte:
        `${s.taux} % · ${s.reponses} sur ${pluriel(s.envoyees, 'envoi')}` +
        (s.envoyees < MINIMUM_ENVOIS_FIABLE ? ' (encore peu de données)' : ''),
    })),
  );
  /** Nombre total de candidatures. */
  protected readonly total = computed(() => this.candidatures().length);

  /** « Bonjour Julie » avec le premier mot du nom complet, sinon le titre de la page. */
  protected readonly salutation = computed(() => {
    const prenom = this.profil()?.nomComplet.trim().split(/\s+/)[0];
    return prenom ? `Bonjour ${prenom}` : 'Tableau de bord';
  });

  /**
   * Fabrique de lignes : les tables offre et entreprise sont construites une fois par changement de données,
   * pas une fois par candidature.
   */
  private readonly lignes = computed(() => {
    const offres = new Map(this.offres().map((o) => [o.id, o]));
    const noms = new Map(this.entreprises().map((e) => [e.id, e.nom]));
    return (c: Candidature): Ligne => {
      const offre = offres.get(c.offreEmploiId);
      return {
        candidature: c,
        titre: offre?.titre ?? 'Offre inconnue',
        entreprise: (offre && noms.get(offre.entrepriseId)) ?? 'Entreprise inconnue',
        quand: dateRelative(c.updatedAtUtc ?? c.createdAtUtc),
      };
    };
  });

  /** Les six candidatures modifiées le plus récemment. */
  protected readonly dernieres = computed(() =>
    [...this.candidatures()]
      .sort((a, b) =>
        (b.updatedAtUtc ?? b.createdAtUtc).localeCompare(a.updatedAtUtc ?? a.createdAtUtc),
      )
      .slice(0, 6)
      .map(this.lignes()),
  );
  /** Relances dues, la plus ancienne date de relance en premier. */
  protected readonly relancesDues = computed(() =>
    [...this.relances()]
      .sort((a, b) => (a.dateRelance ?? '').localeCompare(b.dateRelance ?? ''))
      .map(this.lignes()),
  );
  /** Cinq compétences les plus demandées, avec une barre relative à la première. */
  protected readonly top5 = computed(() => {
    const liste = (this.competences() ?? []).slice(0, 5);
    const max = Math.max(1, ...liste.map((c) => c.nombreOffres));
    return liste.map((c) => ({
      ...c,
      part: Math.round((c.nombreOffres / max) * 100),
      texte: pluriel(c.nombreOffres, 'offre'),
    }));
  });
  /** Part de chaque statut pour la barre de répartition ; les statuts vides sont omis. */
  protected readonly repartition = computed(() => {
    const ind = this.indicateurs();
    return this.statuts
      .map((s) => ({
        statut: s,
        nombre: ind.parStatut[s],
        part: this.total() ? (ind.parStatut[s] / this.total()) * 100 : 0,
      }))
      .filter((r) => r.nombre > 0);
  });

  constructor() {
    this.charger();
  }

  /**
   * Charge les données. Candidatures, relances, offres et entreprises vont ensemble : sans elles, rien ne
   * s'affiche. Compétences, offres ajoutées et profil sont secondaires et dégradent sans erreur.
   */
  protected charger(): void {
    this.etat.set('chargement');
    this.serviceSuggestions.rafraichirResume();
    forkJoin({
      candidatures: this.serviceCandidatures.lister(),
      relances: this.serviceCandidatures.listerRelancesDues(),
      offres: this.serviceOffres.lister(),
      entreprises: this.serviceEntreprises.lister(),
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ candidatures, relances, offres, entreprises }) => {
          this.candidatures.set(candidatures);
          this.relances.set(relances);
          this.offres.set(offres);
          this.entreprises.set(entreprises);
          this.etat.set('pret');
        },
        error: () => this.etat.set('erreur'),
      });

    this.serviceCompetences
      .listerAApprendre()
      .pipe(
        catchError(() => of([] as CompetenceAApprendre[])),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((liste) => this.competences.set(liste));

    this.serviceSuggestions
      .lister('Ajoutee')
      .pipe(
        catchError(() => of([] as OffreSuggeree[])),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((liste) => this.ajoutees.set(liste));

    this.serviceProfil
      .obtenir()
      .pipe(
        catchError(() => of(null)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((profil) => this.profil.set(profil));
  }
}
