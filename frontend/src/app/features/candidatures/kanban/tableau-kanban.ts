import { CdkDragDrop, DragDropModule } from '@angular/cdk/drag-drop';
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';

import { STATUTS_CANDIDATURE, StatutCandidature } from '../../../core/models/enums';
import { LIBELLES_STATUT } from '../../../shared/libelles';
import { Icone } from '../../../shared/ui/icone';
import { PastilleStatut } from '../../../shared/ui/pastille-statut';
import { CarteKanban } from './carte-kanban';
import { CarteTableau } from './carte-tableau';
import { grouperParStatut } from './grouper-par-statut';
import { etatLimite, grouperParCouloir } from './organisation-tableau';
import { ParametresTableau } from './parametres-tableau';

export interface Deplacement {
  carte: CarteTableau;
  statut: StatutCandidature;
}

interface CouloirAffiche {
  id: string;
  libelle: string;
  nombre: number;
  replie: boolean;
  colonnes: Record<StatutCandidature, CarteTableau[]>;
}

/**
 * Vue Tableau, à la manière d'Azure Boards. Une seule grille CSS : une rangée d'en-têtes de colonnes,
 * puis, pour chaque couloir, une barre de couloir (repliable) et une rangée de cellules. Les colonnes
 * repliées deviennent un bandeau vertical (libellé pivoté + nombre) qui reste une zone de dépôt.
 * Le couloir d'une carte est dérivé (relance due) : déposer dans un autre couloir ne change que le statut.
 */
@Component({
  selector: 'app-tableau-kanban',
  imports: [DragDropModule, Icone, PastilleStatut, CarteKanban],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './tableau-kanban.html',
  styleUrl: './tableau-kanban.scss',
  host: { '[class.avec-couloirs]': 'parametres().couloirs' },
})
export class TableauKanban {
  readonly cartes = input.required<CarteTableau[]>();
  /** Nombre total de candidatures par statut, sans filtre (limites WIP). */
  readonly totaux = input.required<Record<StatutCandidature, number>>();
  readonly parametres = input.required<ParametresTableau>();
  readonly filtrage = input(false);

  readonly deplacer = output<Deplacement>();
  readonly basculerColonne = output<StatutCandidature>();
  readonly basculerCouloir = output<string>();
  readonly nouvelle = output<void>();

  protected readonly statuts = STATUTS_CANDIDATURE;
  protected readonly libelles = LIBELLES_STATUT;

  protected readonly repliees = computed(() => new Set(this.parametres().colonnesRepliees));

  protected readonly gabarit = computed(() =>
    this.statuts
      .map((s) => (this.repliees().has(s) ? '44px' : 'minmax(var(--largeur-colonne), 1fr)'))
      .join(' '),
  );

  protected readonly parColonne = computed(() => grouperParStatut(this.cartes()));

  protected readonly couloirs = computed<CouloirAffiche[]>(() => {
    const p = this.parametres();
    if (!p.couloirs) {
      return [
        {
          id: 'tous',
          libelle: '',
          nombre: this.cartes().length,
          replie: false,
          colonnes: this.parColonne(),
        },
      ];
    }
    return grouperParCouloir(this.cartes()).map((c) => ({
      id: c.id,
      libelle: c.libelle,
      nombre: c.cartes.length,
      replie: p.couloirsReplies.includes(c.id),
      colonnes: grouperParStatut(c.cartes),
    }));
  });

  protected readonly limites = computed(() => {
    const p = this.parametres();
    const totaux = this.totaux();
    return Object.fromEntries(
      this.statuts.map((s) => [
        s,
        etatLimite(p.limites[s] ? totaux[s] : this.parColonne()[s].length, p.limites[s]),
      ]),
    ) as Record<StatutCandidature, ReturnType<typeof etatLimite>>;
  });

  protected libelleListe(statut: StatutCandidature, couloir: CouloirAffiche): string {
    return couloir.libelle
      ? `${this.libelles[statut]}, couloir ${couloir.libelle}`
      : this.libelles[statut];
  }

  protected deposer(
    evenement: CdkDragDrop<StatutCandidature, StatutCandidature, CarteTableau>,
  ): void {
    if (evenement.previousContainer.data === evenement.container.data) {
      return;
    }
    this.deplacer.emit({ carte: evenement.item.data, statut: evenement.container.data });
  }
}
