import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { catchError, forkJoin, of } from 'rxjs';

import {
  Candidature,
  EntrepriseRadar,
  FonctionPublique,
  OffreEmploi,
  OffreSuggeree,
} from '../../core/models/api.models';
import { ServiceCandidatures } from '../../core/services/candidatures.service';
import { ServiceEntreprises } from '../../core/services/entreprises.service';
import { ServiceFonctionPublique } from '../../core/services/fonction-publique.service';
import { ServiceOffresEmploi } from '../../core/services/offres-emploi.service';
import { ServiceOffresSuggerees } from '../../core/services/offres-suggerees.service';
import { ServiceRadar } from '../../core/services/radar.service';
import { dateRelative } from '../../shared/dates';
import { pluriel } from '../../shared/texte';
import { Bouton } from '../../shared/ui/bouton';
import { Carte } from '../../shared/ui/carte';
import { EntetePage } from '../../shared/ui/entete-page';
import { EtatVide } from '../../shared/ui/etat-vide';
import { Icone } from '../../shared/ui/icone';
import { Squelette } from '../../shared/ui/squelette';
import { MINIMUM_ENVOIS_FIABLE, statistiquesParSource } from '../tableau-de-bord/indicateurs';
import {
  LIBELLES_VOLET,
  Volet,
  activiteParSemaine,
  entonnoir,
  historique,
  libelleSemaine,
} from './rapports';

type Etat = 'chargement' | 'pret' | 'erreur';
type Filtre = 'tous' | Volet;

/** Nombre de démarches affichées avant « Voir plus ». */
const PAS_HISTORIQUE = 15;

/**
 * Rapports de la recherche d'emploi : activité par semaine, entonnoir des candidatures, taux de réponse par
 * source et historique de toutes les démarches (candidatures, fonction publique, radar). Les diagrammes sont en
 * SVG, chacun doublé d'un tableau lisible par les lecteurs d'écran.
 */
@Component({
  selector: 'app-page-rapports',
  imports: [Bouton, Carte, EntetePage, EtatVide, Icone, RouterLink, Squelette],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './page-rapports.html',
  styleUrl: './page-rapports.scss',
})
export class PageRapports {
  private readonly serviceCandidatures = inject(ServiceCandidatures);
  private readonly serviceOffres = inject(ServiceOffresEmploi);
  private readonly serviceEntreprises = inject(ServiceEntreprises);
  private readonly serviceRadar = inject(ServiceRadar);
  private readonly serviceFonctionPublique = inject(ServiceFonctionPublique);
  private readonly serviceSuggestions = inject(ServiceOffresSuggerees);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly libellesVolet = LIBELLES_VOLET;
  protected readonly volets: Volet[] = ['candidatures', 'fonctionPublique', 'radar'];
  protected readonly filtres: Filtre[] = ['tous', 'candidatures', 'fonctionPublique', 'radar'];

  protected readonly etat = signal<Etat>('chargement');
  private readonly candidatures = signal<Candidature[]>([]);
  private readonly offres = signal<OffreEmploi[]>([]);
  private readonly noms = signal<Map<string, string>>(new Map());
  private readonly favoris = signal<EntrepriseRadar[]>([]);
  private readonly publiques = signal<FonctionPublique['offres']>([]);
  private readonly ajoutees = signal<OffreSuggeree[]>([]);
  protected readonly filtre = signal<Filtre>('tous');
  protected readonly limite = signal(PAS_HISTORIQUE);

  protected readonly demarches = computed(() =>
    historique(this.candidatures(), this.offres(), this.noms(), this.favoris(), this.publiques()),
  );

  protected readonly semaines = computed(() => activiteParSemaine(this.demarches(), new Date()));
  protected readonly maxSemaine = computed(() => Math.max(1, ...this.semaines().map((s) => s.total)));
  protected readonly totalSemaines = computed(() => this.semaines().reduce((n, s) => n + s.total, 0));

  protected readonly marches = computed(() => entonnoir(this.candidatures(), this.publiques()));

  protected readonly sources = computed(() =>
    statistiquesParSource(this.candidatures(), this.ajoutees()).map((s) => ({
      ...s,
      peuDeDonnees: s.envoyees < MINIMUM_ENVOIS_FIABLE,
    })),
  );

  protected readonly filtrees = computed(() => {
    const f = this.filtre();
    return f === 'tous' ? this.demarches() : this.demarches().filter((d) => d.volet === f);
  });

  /** Démarches affichées, regroupées par jour (le plus récent d'abord). */
  protected readonly jours = computed(() => {
    const groupes: { jour: string; demarches: ReturnType<typeof historique> }[] = [];
    for (const d of this.filtrees().slice(0, this.limite())) {
      const jour = new Date(d.le).toLocaleDateString('fr-CA', { weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' });
      const dernier = groupes.at(-1);
      if (dernier?.jour === jour) dernier.demarches.push(d);
      else groupes.push({ jour, demarches: [d] });
    }
    return groupes;
  });

  protected readonly libelleSemaine = libelleSemaine;
  protected readonly quand = dateRelative;

  constructor() {
    this.charger();
  }

  protected charger(): void {
    this.etat.set('chargement');
    forkJoin({
      candidatures: this.serviceCandidatures.lister(),
      offres: this.serviceOffres.lister(),
      entreprises: this.serviceEntreprises.lister(),
      // Les autres volets sont un plus : leur échec n'empêche pas d'afficher les candidatures.
      favoris: this.serviceRadar.favoris().pipe(catchError(() => of([] as EntrepriseRadar[]))),
      publiques: this.serviceFonctionPublique.lister({ silencieux: true }).pipe(catchError(() => of(null))),
      ajoutees: this.serviceSuggestions.lister('Ajoutee').pipe(catchError(() => of([] as OffreSuggeree[]))),
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (r) => {
          this.candidatures.set(r.candidatures);
          this.offres.set(r.offres);
          this.noms.set(new Map(r.entreprises.map((e) => [e.id, e.nom])));
          this.favoris.set(r.favoris);
          this.publiques.set(r.publiques?.offres ?? []);
          this.ajoutees.set(r.ajoutees);
          this.etat.set('pret');
        },
        error: () => this.etat.set('erreur'),
      });
  }

  protected choisirFiltre(f: Filtre): void {
    this.filtre.set(f);
    this.limite.set(PAS_HISTORIQUE);
  }

  protected voirPlus(): void {
    this.limite.update((n) => n + PAS_HISTORIQUE);
  }

  protected libelleFiltre(f: Filtre): string {
    return f === 'tous' ? 'Tout' : LIBELLES_VOLET[f];
  }

  protected nombre(n: number, mot: string): string {
    return pluriel(n, mot);
  }

  /** Hauteur d'un segment de barre, en % de la plus haute semaine. */
  protected hauteur(n: number): number {
    return (n / this.maxSemaine()) * 100;
  }
}
