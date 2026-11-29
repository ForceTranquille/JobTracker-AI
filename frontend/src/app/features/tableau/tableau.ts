import { CdkDragDrop, DragDropModule } from '@angular/cdk/drag-drop';
import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSnackBar } from '@angular/material/snack-bar';
import { Router } from '@angular/router';
import { filter, forkJoin, switchMap } from 'rxjs';

import { Candidature, CreerCandidatureRequete, Entreprise, OffreEmploi } from '../../core/models/api.models';
import { STATUTS_CANDIDATURE, StatutCandidature } from '../../core/models/enums';
import { ServiceCandidatures } from '../../core/services/candidatures.service';
import { ServiceEntreprises } from '../../core/services/entreprises.service';
import { ServiceOffresEmploi } from '../../core/services/offres-emploi.service';
import { LibellePipe } from '../../shared/libelle.pipe';
import { CarteCandidature } from './carte-candidature';
import { CarteTableau } from './carte-tableau';
import { DialogueNouvelleCandidature, OffreSelectionnable } from './dialogue-nouvelle-candidature';
import { grouperParStatut } from './grouper-par-statut';

/** Tableau Kanban des candidatures : une colonne par statut, glisser-déposer pour changer de statut. */
@Component({
  selector: 'app-page-tableau',
  imports: [DragDropModule, MatButtonModule, MatIconModule, MatProgressBarModule, CarteCandidature, LibellePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './tableau.html',
  styleUrl: './tableau.scss',
})
export class PageTableau {
  private readonly serviceCandidatures = inject(ServiceCandidatures);
  private readonly serviceOffres = inject(ServiceOffresEmploi);
  private readonly serviceEntreprises = inject(ServiceEntreprises);
  private readonly dialogue = inject(MatDialog);
  private readonly snackBar = inject(MatSnackBar);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly statuts = STATUTS_CANDIDATURE;
  protected readonly chargement = signal(true);

  private readonly candidatures = signal<Candidature[]>([]);
  private readonly offres = signal<OffreEmploi[]>([]);
  private readonly entreprises = signal<Entreprise[]>([]);

  private readonly cartes = computed<CarteTableau[]>(() => {
    const offresParId = new Map(this.offres().map((o) => [o.id, o]));
    const entreprisesParId = new Map(this.entreprises().map((e) => [e.id, e]));
    return this.candidatures().map((candidature) => {
      const offre = offresParId.get(candidature.offreEmploiId);
      return {
        statut: candidature.statut,
        candidature,
        titreOffre: offre?.titre ?? 'Offre inconnue',
        nomEntreprise: (offre && entreprisesParId.get(offre.entrepriseId)?.nom) ?? '—',
      };
    });
  });

  protected readonly colonnes = computed(() => grouperParStatut(this.cartes()));

  constructor() {
    this.charger();
  }

  protected deposer(evenement: CdkDragDrop<StatutCandidature, StatutCandidature, CarteTableau>): void {
    const nouveauStatut = evenement.container.data;
    const { candidature } = evenement.item.data;
    if (evenement.previousContainer === evenement.container || candidature.statut === nouveauStatut) {
      return;
    }
    const ancienStatut = candidature.statut;

    // Déplacement optimiste ; l'API décide (422 si la transition est interdite) et l'on revient en arrière.
    this.remplacerStatut(candidature.id, nouveauStatut);
    this.serviceCandidatures
      .changerStatut(candidature.id, nouveauStatut)
      .pipe(
        switchMap(() => this.serviceCandidatures.obtenir(candidature.id)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (aJour) => this.candidatures.update((liste) => liste.map((c) => (c.id === aJour.id ? aJour : c))),
        error: () => this.remplacerStatut(candidature.id, ancienStatut),
      });
  }

  protected ouvrirNouvelleCandidature(): void {
    const entreprisesParId = new Map(this.entreprises().map((e) => [e.id, e.nom]));
    const offres: OffreSelectionnable[] = this.offres().map((o) => ({
      id: o.id,
      libelle: `${o.titre} — ${entreprisesParId.get(o.entrepriseId) ?? '?'}`,
    }));
    this.dialogue
      .open<DialogueNouvelleCandidature, OffreSelectionnable[], CreerCandidatureRequete>(DialogueNouvelleCandidature, {
        data: offres,
      })
      .afterClosed()
      .pipe(
        filter((requete): requete is CreerCandidatureRequete => !!requete),
        switchMap((requete) => this.serviceCandidatures.creer(requete)),
        switchMap(({ id }) => this.serviceCandidatures.obtenir(id)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((creee) => {
        this.candidatures.update((liste) => [...liste, creee]);
        this.snackBar
          .open('Candidature créée (Brouillon).', 'Ouvrir', { duration: 5000 })
          .onAction()
          .subscribe(() => void this.router.navigate(['/candidatures', creee.id]));
      });
  }

  private remplacerStatut(id: string, statut: StatutCandidature): void {
    this.candidatures.update((liste) => liste.map((c) => (c.id === id ? { ...c, statut } : c)));
  }

  private charger(): void {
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
          this.chargement.set(false);
        },
        error: () => this.chargement.set(false),
      });
  }
}
