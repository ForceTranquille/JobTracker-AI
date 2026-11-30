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

export type ColonneTri =
  'numero' | 'poste' | 'entreprise' | 'statut' | 'score' | 'relance' | 'activite';
export interface Tri {
  colonne: ColonneTri;
  sens: 'asc' | 'desc';
}

interface Ligne {
  carte: CarteTableau;
  numero: string;
  plage: ReturnType<typeof plageScoreCarte>;
  dateRelance: Date | null;
  quand: string;
}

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
  readonly cartes = input.required<CarteTableau[]>();
  readonly filtrage = input(false);
  readonly ouvrir = output<string>();

  protected readonly colonnes = COLONNES;
  protected readonly tri = signal<Tri>({ colonne: 'activite', sens: 'desc' });
  protected readonly libelleTri = computed(
    () => COLONNES.find((c) => c.id === this.tri().colonne)?.libelle ?? '',
  );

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

  protected libellePlage(plage: Ligne['plage']): string {
    return LIBELLES_PLAGE[plage];
  }

  protected ariaSort(colonne: ColonneTri): 'ascending' | 'descending' | null {
    const t = this.tri();
    return t.colonne === colonne ? (t.sens === 'asc' ? 'ascending' : 'descending') : null;
  }

  protected trier(colonne: ColonneTri): void {
    this.tri.update((t) =>
      t.colonne === colonne
        ? { colonne, sens: t.sens === 'asc' ? 'desc' : 'asc' }
        : { colonne, sens: colonne === 'score' || colonne === 'activite' ? 'desc' : 'asc' },
    );
  }

  /** Clic sur la ligne (hors lien) : même effet que le lien du titre. */
  protected cliquerLigne(evenement: MouseEvent, id: string): void {
    if ((evenement.target as HTMLElement).closest('a, button')) {
      return;
    }
    if (window.getSelection()?.toString()) {
      return;
    }
    this.ouvrir.emit(id);
  }
}
