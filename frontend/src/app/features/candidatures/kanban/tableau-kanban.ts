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

/**
 * Demande de changement de statut issue d'un glisser-déposer. Le tableau ne modifie rien lui-même :
 * c'est le parent qui appelle l'API et gère l'échec.
 */
export interface Deplacement {
  carte: CarteTableau;
  statut: StatutCandidature;
}

/** Couloir prêt à afficher, ses cartes déjà réparties par colonne. */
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
  /** Cartes à afficher, déjà filtrées par le parent. */
  readonly cartes = input.required<CarteTableau[]>();
  /** Nombre total de candidatures par statut, sans filtre (limites WIP). */
  readonly totaux = input.required<Record<StatutCandidature, number>>();
  /** Préférences d'affichage (champs, couloirs, limites, colonnes et couloirs repliés). */
  readonly parametres = input.required<ParametresTableau>();
  /** Vrai quand des filtres sont actifs : une colonne vide affiche alors « Aucun résultat » plutôt que « Aucune candidature ». */
  readonly filtrage = input(false);

  /** Carte déposée dans une autre colonne. */
  readonly deplacer = output<Deplacement>();
  /** Clic sur le bouton qui replie ou déplie une colonne. Le parent enregistre le nouvel état. */
  readonly basculerColonne = output<StatutCandidature>();
  /** Clic sur la barre d'un couloir pour le replier ou le déplier. */
  readonly basculerCouloir = output<string>();
  /** Bouton « Nouvelle candidature » de la colonne Brouillon. */
  readonly nouvelle = output<void>();

  /** Colonnes dans l'ordre du cycle de vie, et leurs libellés. */
  protected readonly statuts = STATUTS_CANDIDATURE;
  protected readonly libelles = LIBELLES_STATUT;

  /** Ensemble des colonnes repliées, pour un test rapide dans le gabarit. */
  protected readonly repliees = computed(() => new Set(this.parametres().colonnesRepliees));

  /** Valeur de grid-template-columns : 44 px pour une colonne repliée, sinon une largeur minimale qui partage l'espace. */
  protected readonly gabarit = computed(() =>
    this.statuts
      .map((s) => (this.repliees().has(s) ? '44px' : 'minmax(var(--largeur-colonne), 1fr)'))
      .join(' '),
  );

  /** Cartes réparties par statut, tous couloirs confondus. */
  protected readonly parColonne = computed(() => grouperParStatut(this.cartes()));

  /**
   * Couloirs à afficher. Sans l'option Couloirs, un seul couloir sans libellé contient tout,
   * ce qui permet au gabarit de n'avoir qu'une seule boucle.
   */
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

  /**
   * Compteur de chaque colonne. Quand une limite est fixée, on compte toutes les candidatures du statut
   * (sans filtre) : filtrer l'affichage ne doit pas faire disparaître un dépassement réel.
   * Sans limite, le compteur suit les cartes affichées.
   */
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

  /**
   * Nom accessible d'une zone de dépôt. Avec les couloirs, une même colonne apparaît deux fois :
   * on ajoute le couloir pour que le lecteur d'écran les distingue.
   */
  protected libelleListe(statut: StatutCandidature, couloir: CouloirAffiche): string {
    return couloir.libelle
      ? `${this.libelles[statut]}, couloir ${couloir.libelle}`
      : this.libelles[statut];
  }

  /**
   * Fin d'un glisser-déposer. Un dépôt dans la même colonne (même dans un autre couloir) ne change rien :
   * le couloir est dérivé de la relance et ne se choisit pas.
   */
  protected deposer(
    evenement: CdkDragDrop<StatutCandidature, StatutCandidature, CarteTableau>,
  ): void {
    if (evenement.previousContainer.data === evenement.container.data) {
      return;
    }
    this.deplacer.emit({ carte: evenement.item.data, statut: evenement.container.data });
  }
}
