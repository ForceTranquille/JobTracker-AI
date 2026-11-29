import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatTableModule } from '@angular/material/table';
import { RouterLink } from '@angular/router';
import { catchError, forkJoin, map, of } from 'rxjs';

import { ServiceEntreprises } from '../../core/services/entreprises.service';
import { ServiceOffresEmploi } from '../../core/services/offres-emploi.service';
import { LibellePipe } from '../../shared/libelle.pipe';

interface LigneOffre {
  id: string;
  titre: string;
  entreprise: string;
  localisation: string;
  typeEmploi: string;
  modeTravail: string;
  nombreCompetences: number;
  creeeLe: string;
}

@Component({
  selector: 'app-page-liste-offres',
  imports: [DatePipe, MatTableModule, MatButtonModule, MatIconModule, MatProgressBarModule, RouterLink, LibellePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './liste-offres.html',
  styleUrl: './offres.scss',
})
export class PageListeOffres {
  private readonly serviceOffres = inject(ServiceOffresEmploi);
  private readonly serviceEntreprises = inject(ServiceEntreprises);

  protected readonly colonnes = ['titre', 'entreprise', 'localisation', 'typeEmploi', 'modeTravail', 'competences', 'creeeLe'];

  private readonly donnees = toSignal(
    forkJoin({ offres: this.serviceOffres.lister(), entreprises: this.serviceEntreprises.lister() }).pipe(
      map(({ offres, entreprises }) => {
        const noms = new Map(entreprises.map((e) => [e.id, e.nom]));
        return offres.map<LigneOffre>((o) => ({
          id: o.id,
          titre: o.titre,
          entreprise: noms.get(o.entrepriseId) ?? '—',
          localisation: o.localisation ?? '—',
          typeEmploi: o.typeEmploi,
          modeTravail: o.modeTravail,
          nombreCompetences: o.competences.length,
          creeeLe: o.createdAtUtc,
        }));
      }),
      catchError(() => of([] as LigneOffre[])),
    ),
  );

  protected readonly chargement = computed(() => this.donnees() === undefined);
  protected readonly lignes = computed(() => this.donnees() ?? []);
}
