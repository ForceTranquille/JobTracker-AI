import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input, output, signal } from '@angular/core';
import { RouterLink } from '@angular/router';

import { STATUTS_CANDIDATURE } from '../../../core/models/enums';
import { dateRelative, depuisDateIso } from '../../../shared/dates';
import { Avatar } from '../../../shared/ui/avatar';
import { Icone } from '../../../shared/ui/icone';
import { PastilleStatut } from '../../../shared/ui/pastille-statut';
import { CarteTableau } from './carte-tableau';
import { LIBELLES_PLAGE, idCourt, plageScoreCarte } from './organisation-tableau';

/** Colonnes sur lesquelles la liste peut être triée. */
export type ColonneTri =
  'numero' | 'poste' | 'entreprise' | 'statut' | 'score' | 'relance' | 'activite';
/** Tri en cours de la liste. */
export interface Tri {
  colonne: ColonneTri;
  sens: 'asc' | 'desc';
}

/** Carte enrichie des valeurs dérivées, calculées une fois par ligne plutôt qu'à chaque rendu du gabarit. */
interface Ligne {
  carte: CarteTableau;
  numero: string;
  plage: ReturnType<typeof plageScoreCarte>;
  dateRelance: Date | null;
  quand: string;
}

/** Rang de chaque statut dans le cycle de vie : on trie les statuts par progression, pas par ordre alphabétique. */
const ORDRE_STATUT = new Map(STATUTS_CANDIDATURE.map((s, i) => [s, i]));

/** Valeur de tri ; null (score absent, pas de relance) va toujours en fin de liste. */
function cle(l: Ligne, colonne: ColonneTri): string | number | null {
  const c = l.carte;
  switch (colonne) {
    case 'numero':
      return l.numero;
    case 'poste':
      return c.titreOffre;
    case 'entreprise':
      return c.nomEntreprise;
    case 'statut':
      return ORDRE_STATUT.get(c.statut) ?? 0;
    case 'score':
      return c.candidature.score?.valeur ?? null;
    case 'relance':
      return c.candidature.dateRelance;
    case 'activite':
      return c.activiteLe;
  }
}

/**
 * Trie une copie des lignes. Les valeurs absentes restent en fin de liste quel que soit le sens,
 * pour que « score décroissant » ne commence pas par les candidatures non évaluées.
 * Les textes sont comparés selon le français canadien, sans tenir compte des accents ni de la casse.
 */
export function trierLignes<T extends Ligne>(lignes: readonly T[], tri: Tri): T[] {
  const facteur = tri.sens === 'asc' ? 1 : -1;
  return [...lignes].sort((a, b) => {
    const va = cle(a, tri.colonne);
    const vb = cle(b, tri.colonne);
    if (va === null || vb === null) return va === vb ? 0 : va === null ? 1 : -1;
    const ordre =
      typeof va === 'number' && typeof vb === 'number'
        ? va - vb
        : String(va).localeCompare(String(vb), 'fr-CA', { sensitivity: 'base' });
    return ordre * facteur;
  });
}

/** En-têtes de la liste, dans l'ordre d'affichage. La classe sert à masquer ou dimensionner la colonne en CSS. */
const COLONNES: { id: ColonneTri; libelle: string; classe?: string }[] = [
  { id: 'numero', libelle: 'ID', classe: 'col-numero' },
  { id: 'poste', libelle: 'Poste', classe: 'col-poste' },
  { id: 'entreprise', libelle: 'Entreprise', classe: 'col-entreprise' },
  { id: 'statut', libelle: 'Statut', classe: 'col-statut' },
  { id: 'score', libelle: 'Score', classe: 'col-score num' },
  { id: 'relance', libelle: 'Relance', classe: 'col-relance' },
  { id: 'activite', libelle: 'Mis à jour', classe: 'col-activite' },
];

/**
 * Vue Liste (à la manière du Backlog d'Azure Boards) : tableau dense et triable. Les en-têtes sont des
 * boutons (aria-sort sur la cellule d'en-tête). Le titre de chaque ligne est un lien vers le panneau
 * latéral ; un clic n'importe où sur la ligne fait de même. Sous 768 px, chaque ligne devient une carte.
 */
@Component({
  selector: 'app-liste-candidatures',
  imports: [DatePipe, RouterLink, Avatar, Icone, PastilleStatut],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './liste-candidatures.html',
  styleUrl: './liste-candidatures.scss',
})
export class ListeCandidatures {
  /** Cartes à afficher, déjà filtrées par le parent. */
  readonly cartes = input.required<CarteTableau[]>();
  /** Vrai quand des filtres sont actifs, pour adapter le message de liste vide. */
  readonly filtrage = input(false);
  /** Identifiant de la candidature à ouvrir dans le panneau latéral. */
  readonly ouvrir = output<string>();

  /** En-têtes exposés au gabarit. */
  protected readonly colonnes = COLONNES;
  /** Tri local à la vue (non conservé dans l'adresse). Par défaut, l'activité la plus récente en premier. */
  protected readonly tri = signal<Tri>({ colonne: 'activite', sens: 'desc' });
  /** Nom de la colonne triée, annoncé dans la légende masquée du tableau. */
  protected readonly libelleTri = computed(
    () => COLONNES.find((c) => c.id === this.tri().colonne)?.libelle ?? '',
  );

  /** Lignes prêtes à afficher, triées selon le tri en cours. */
  protected readonly lignes = computed(() =>
    trierLignes(
      this.cartes().map((carte): Ligne => ({
        carte,
        numero: idCourt(carte.candidature.id),
        plage: plageScoreCarte(carte.candidature.score?.valeur),
        dateRelance: depuisDateIso(carte.candidature.dateRelance),
        quand: dateRelative(carte.activiteLe),
      })),
      this.tri(),
    ),
  );

  /** Plage de score en mots, pour que l'information ne passe pas que par la couleur. */
  protected libellePlage(plage: Ligne['plage']): string {
    return LIBELLES_PLAGE[plage];
  }

  /** Valeur d'aria-sort de l'en-tête ; null retire l'attribut sur les colonnes non triées, comme le veut le patron ARIA. */
  protected ariaSort(colonne: ColonneTri): 'ascending' | 'descending' | null {
    const t = this.tri();
    return t.colonne === colonne ? (t.sens === 'asc' ? 'ascending' : 'descending') : null;
  }

  /**
   * Un second clic sur la même colonne inverse le sens. Une nouvelle colonne part en décroissant pour le score
   * et l'activité (le plus utile en premier), en croissant pour le reste.
   */
  protected trier(colonne: ColonneTri): void {
    this.tri.update((t) =>
      t.colonne === colonne
        ? { colonne, sens: t.sens === 'asc' ? 'desc' : 'asc' }
        : { colonne, sens: colonne === 'score' || colonne === 'activite' ? 'desc' : 'asc' },
    );
  }

  /** Clic sur la ligne (hors lien) : même effet que le lien du titre. */
  protected cliquerLigne(evenement: MouseEvent, id: string): void {
    // Le lien et les boutons gèrent déjà leur propre clic.
    if ((evenement.target as HTMLElement).closest('a, button')) {
      return;
    }
    // L'utilisateur sélectionnait du texte (copier un nom d'entreprise) : ne pas ouvrir le panneau.
    if (window.getSelection()?.toString()) {
      return;
    }
    this.ouvrir.emit(id);
  }
}
