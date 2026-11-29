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
import { forkJoin } from 'rxjs';

import { ModeTravail } from '../../core/models/enums';
import { ServiceEntreprises } from '../../core/services/entreprises.service';
import { ServiceOffresEmploi } from '../../core/services/offres-emploi.service';
import { dateRelative } from '../../shared/dates';
import { LibellePipe } from '../../shared/libelle.pipe';
import { correspond, pluriel } from '../../shared/texte';
import { Avatar } from '../../shared/ui/avatar';
import { Bouton } from '../../shared/ui/bouton';
import { EntetePage } from '../../shared/ui/entete-page';
import { EtatVide } from '../../shared/ui/etat-vide';
import { Icone } from '../../shared/ui/icone';
import { Squelette } from '../../shared/ui/squelette';

interface LigneOffre {
  id: string;
  titre: string;
  entreprise: string;
  localisation: string | null;
  modeTravail: ModeTravail;
  nombreCompetences: number;
  creeeLe: string;
  quand: string;
}

type Colonne = 'titre' | 'entreprise' | 'nombreCompetences' | 'creeeLe';
type Sens = 'asc' | 'desc';
type Etat = 'chargement' | 'pret' | 'erreur';

/** Liste des offres : tableau triable (en-têtes boutons + aria-sort) et recherche. */
@Component({
  selector: 'app-page-liste-offres',
  imports: [RouterLink, LibellePipe, Avatar, Bouton, EntetePage, EtatVide, Icone, Squelette],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './liste-offres.html',
  styleUrl: './liste-offres.scss',
})
export class PageListeOffres {
  private readonly serviceOffres = inject(ServiceOffresEmploi);
  private readonly serviceEntreprises = inject(ServiceEntreprises);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly etat = signal<Etat>('chargement');
  private readonly lignes = signal<LigneOffre[]>([]);
  protected readonly recherche = signal('');
  protected readonly tri = signal<{ colonne: Colonne; sens: Sens }>({
    colonne: 'creeeLe',
    sens: 'desc',
  });

  protected readonly colonnes: { cle: Colonne; libelle: string; classe?: string }[] = [
    { cle: 'titre', libelle: 'Poste' },
    { cle: 'entreprise', libelle: 'Entreprise' },
    { cle: 'nombreCompetences', libelle: 'Compétences', classe: 'num masquable' },
    { cle: 'creeeLe', libelle: 'Ajoutée', classe: 'num' },
  ];

  protected readonly visibles = computed(() => {
    const { colonne, sens } = this.tri();
    const facteur = sens === 'asc' ? 1 : -1;
    return this.lignes()
      .filter((l) => correspond(this.recherche(), l.titre, l.entreprise, l.localisation))
      .sort((a, b) => {
        const va = a[colonne];
        const vb = b[colonne];
        const comparaison =
          typeof va === 'number' && typeof vb === 'number'
            ? va - vb
            : String(va).localeCompare(String(vb), 'fr-CA');
        return comparaison * facteur;
      });
  });
  protected readonly total = computed(() => this.lignes().length);
  protected readonly libelleTri = computed(() => {
    const t = this.tri();
    const libelle = this.colonnes.find((c) => c.cle === t.colonne)?.libelle.toLowerCase() ?? '';
    return `${libelle}, ordre ${t.sens === 'asc' ? 'croissant' : 'décroissant'}`;
  });
  protected readonly resume = computed(() => {
    const total = this.lignes().length;
    const n = this.visibles().length;
    return this.recherche().trim()
      ? `${pluriel(n, 'offre')} sur ${total}`
      : pluriel(total, 'offre');
  });

  constructor() {
    this.charger();
  }

  protected charger(): void {
    this.etat.set('chargement');
    forkJoin({ offres: this.serviceOffres.lister(), entreprises: this.serviceEntreprises.lister() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ offres, entreprises }) => {
          const noms = new Map(entreprises.map((e) => [e.id, e.nom]));
          this.lignes.set(
            offres.map((o) => ({
              id: o.id,
              titre: o.titre,
              entreprise: noms.get(o.entrepriseId) ?? 'Entreprise inconnue',
              localisation: o.localisation,
              modeTravail: o.modeTravail,
              nombreCompetences: o.competences.length,
              creeeLe: o.createdAtUtc,
              quand: dateRelative(o.createdAtUtc),
            })),
          );
          this.etat.set('pret');
        },
        error: () => this.etat.set('erreur'),
      });
  }

  protected trier(colonne: Colonne): void {
    this.tri.update((t) =>
      t.colonne === colonne
        ? { colonne, sens: t.sens === 'asc' ? 'desc' : 'asc' }
        : {
            colonne,
            sens: colonne === 'creeeLe' || colonne === 'nombreCompetences' ? 'desc' : 'asc',
          },
    );
  }

  protected ariaSort(colonne: Colonne): 'ascending' | 'descending' | null {
    const t = this.tri();
    return t.colonne === colonne ? (t.sens === 'asc' ? 'ascending' : 'descending') : null;
  }

  protected saisir(evenement: Event): void {
    this.recherche.set((evenement.target as HTMLInputElement).value);
  }
}
