import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';

import { MODES_TRAVAIL, ModeTravail, TYPES_EMPLOI, TypeEmploi } from '../../../core/models/enums';
import { LIBELLES_MODE_TRAVAIL, LIBELLES_TYPE_EMPLOI } from '../../../shared/libelles';
import { Icone } from '../../../shared/ui/icone';
import { FILTRES_VIDES, FiltresTableau, filtresActifs } from './filtrer-cartes';
import { FiltreMultiple, OptionFiltre } from './filtre-multiple';

/** Filtre actif affiché en puce. « retirer » rend les filtres sans ce critère, ce qui garde la puce indépendante du parent. */
interface Puce {
  cle: string;
  libelle: string;
  retirer: (f: FiltresTableau) => FiltresTableau;
}

/** Seuils offerts dans la liste « Score minimal ». L'adresse en accepte d'autres (1 à 100), mais l'interface reste simple. */
export const SEUILS_SCORE = [50, 75] as const;

/** Options fixes des filtres Type d'emploi et Mode de travail, calculées une seule fois au chargement du module. */
const OPTIONS_TYPES: OptionFiltre[] = TYPES_EMPLOI.map((t) => ({
  valeur: t,
  libelle: LIBELLES_TYPE_EMPLOI[t],
}));
const OPTIONS_MODES: OptionFiltre[] = MODES_TRAVAIL.map((m) => ({
  valeur: m,
  libelle: LIBELLES_MODE_TRAVAIL[m],
}));

/**
 * Barre de filtres de la page Candidatures (commune au Tableau et à la Liste) : mot-clé, entreprises,
 * type d'emploi, mode de travail, score minimal, relance due. Les filtres actifs sont repris en puces
 * retirables, suivies de « Effacer les filtres ». Le composant est sans état : il émet les filtres complets.
 */
@Component({
  selector: 'app-barre-filtres',
  imports: [Icone, FiltreMultiple],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @let f = filtres();
    <div class="barre" role="search" aria-label="Filtrer les candidatures">
      <div class="saisie-recherche recherche">
        <app-icone nom="recherche" />
        <label class="visuellement-masque" for="filtre-recherche"
          >Filtrer par mot-clé (poste ou entreprise)</label
        >
        <input
          id="filtre-recherche"
          class="saisie"
          type="search"
          placeholder="Filtrer par mot-clé"
          autocomplete="off"
          [value]="f.recherche"
          (input)="emettre({ recherche: $any($event.target).value })"
        />
      </div>

      <app-filtre-multiple
        libelle="Entreprise"
        [options]="entreprises()"
        [selection]="f.entreprises ?? []"
        (selectionChange)="emettre({ entreprises: $event })"
      />
      <app-filtre-multiple
        libelle="Type d’emploi"
        [options]="optionsTypes"
        [selection]="f.typesEmploi ?? []"
        (selectionChange)="emettre({ typesEmploi: $any($event) })"
      />
      <app-filtre-multiple
        libelle="Mode de travail"
        [options]="optionsModes"
        [selection]="f.modesTravail ?? []"
        (selectionChange)="emettre({ modesTravail: $any($event) })"
      />

      <label class="visuellement-masque" for="filtre-score">Score minimal</label>
      <select
        id="filtre-score"
        class="saisie score"
        [class.actif]="f.scoreMinimum !== null"
        [value]="f.scoreMinimum ?? ''"
        (change)="emettreScore($any($event.target).value)"
      >
        <option value="">Tous les scores</option>
        @for (s of seuils; track s) {
          <option [value]="s">Score de {{ s }} et plus</option>
        }
      </select>

      <button
        type="button"
        class="btn btn--sm bascule"
        [class.actif]="f.relanceDue"
        [attr.aria-pressed]="f.relanceDue"
        (click)="emettre({ relanceDue: !f.relanceDue })"
      >
        <app-icone nom="relance" [taille]="14" />Relance due
      </button>

      @if (!actifs()) {
        <p class="resume chiffres">{{ resume() }}</p>
      }
    </div>

    @if (actifs()) {
      <div class="puces-actives">
        <ul class="puces" aria-label="Filtres actifs">
          @for (p of puces(); track p.cle) {
            <li>
              <button
                type="button"
                class="puce puce--accent puce-filtre"
                [attr.aria-label]="'Retirer le filtre ' + p.libelle"
                (click)="filtresChange.emit(p.retirer(f))"
              >
                {{ p.libelle }}<app-icone nom="fermer" [taille]="14" />
              </button>
            </li>
          }
        </ul>
        <button type="button" class="btn btn--sm btn--fantome" (click)="filtresChange.emit(vides)">
          Effacer les filtres
        </button>
        <p class="resume chiffres">{{ resume() }}</p>
      </div>
    }
  `,
  styles: `
    :host {
      display: block;
      margin-bottom: var(--espace-4);
    }
    .barre {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: var(--espace-2);
    }
    .recherche {
      flex: 1 1 160px;
      max-width: 260px;
      min-width: 150px;
    }
    .recherche .saisie {
      height: 28px;
      min-height: 28px;
      padding-top: 3px;
      padding-bottom: 3px;
      border-radius: var(--rayon-plein);
      font-size: var(--texte-sm);
    }
    .score {
      width: auto;
      height: 28px;
      min-height: 28px;
      padding-top: 3px;
      padding-bottom: 3px;
      border-radius: var(--rayon-plein);
      font-size: var(--texte-sm);
    }
    .score.actif,
    .bascule.actif {
      border-color: var(--couleur-accent);
      background-color: var(--couleur-accent-discret);
      color: var(--couleur-accent-texte);
    }
    .bascule {
      gap: var(--espace-1);
    }
    .bascule:not(.actif) app-icone {
      color: var(--couleur-texte-secondaire);
    }
    .resume {
      margin-left: auto;
      font-size: var(--texte-sm);
      color: var(--couleur-texte-secondaire);
      white-space: nowrap;
    }
    .puces-actives {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: var(--espace-2);
      margin-top: var(--espace-2-5);
    }
    .puce-filtre {
      gap: var(--espace-1);
      min-height: 24px;
      padding-right: var(--espace-1);
      border: 1px solid transparent;
      cursor: pointer;
    }
    .puce-filtre:hover {
      background: var(--couleur-accent-discret-survol);
    }
    .puce-filtre app-icone {
      opacity: 0.8;
    }
    @media (max-width: 767.98px) {
      .recherche {
        flex: 1 1 100%;
        max-width: none;
      }
      .recherche .saisie,
      .score {
        height: 40px;
        min-height: 40px;
      }
      .resume {
        flex-basis: 100%;
        margin-left: 0;
      }
    }
  `,
})
export class BarreFiltres {
  /** Filtres en vigueur ; le parent les tient synchronisés avec l'adresse. */
  readonly filtres = input.required<FiltresTableau>();
  /** Entreprises proposées dans le filtre (fournies par le parent, qui connaît les candidatures). */
  readonly entreprises = input<OptionFiltre[]>([]);
  /** « 3 candidatures sur 12 ». */
  readonly resume = input('');
  /** Émet toujours l'objet de filtres complet, jamais un fragment, pour que le parent n'ait qu'à le remplacer. */
  readonly filtresChange = output<FiltresTableau>();

  /** Constantes exposées au gabarit. */
  protected readonly optionsTypes = OPTIONS_TYPES;
  protected readonly optionsModes = OPTIONS_MODES;
  protected readonly seuils = SEUILS_SCORE;
  protected readonly vides = FILTRES_VIDES;
  /** Au moins un filtre actif : on montre alors les puces et « Effacer les filtres », et le résumé passe sous les puces. */
  protected readonly actifs = computed(() => filtresActifs(this.filtres()));

  /**
   * Une puce par critère actif, dans l'ordre de la barre. Chaque valeur d'une liste a sa propre puce
   * pour pouvoir la retirer seule. Une entreprise qui n'est plus dans la liste s'affiche « inconnue ».
   */
  protected readonly puces = computed<Puce[]>(() => {
    const f = this.filtres();
    const nomsEntreprises = new Map(this.entreprises().map((e) => [e.valeur, e.libelle]));
    const puces: Puce[] = [];
    if (f.recherche.trim()) {
      puces.push({
        cle: 'q',
        libelle: `Mot-clé : ${f.recherche.trim()}`,
        retirer: (x) => ({ ...x, recherche: '' }),
      });
    }
    for (const id of f.entreprises ?? []) {
      puces.push({
        cle: `e-${id}`,
        libelle: `Entreprise : ${nomsEntreprises.get(id) ?? 'inconnue'}`,
        retirer: (x) => ({ ...x, entreprises: (x.entreprises ?? []).filter((v) => v !== id) }),
      });
    }
    for (const t of f.typesEmploi ?? []) {
      puces.push({
        cle: `t-${t}`,
        libelle: LIBELLES_TYPE_EMPLOI[t],
        retirer: (x) => ({
          ...x,
          typesEmploi: (x.typesEmploi ?? []).filter((v: TypeEmploi) => v !== t),
        }),
      });
    }
    for (const m of f.modesTravail ?? []) {
      puces.push({
        cle: `m-${m}`,
        libelle: LIBELLES_MODE_TRAVAIL[m],
        retirer: (x) => ({
          ...x,
          modesTravail: (x.modesTravail ?? []).filter((v: ModeTravail) => v !== m),
        }),
      });
    }
    if (f.scoreMinimum !== null) {
      puces.push({
        cle: 's',
        libelle: `Score ≥ ${f.scoreMinimum}`,
        retirer: (x) => ({ ...x, scoreMinimum: null }),
      });
    }
    if (f.relanceDue) {
      puces.push({
        cle: 'r',
        libelle: 'Relance due',
        retirer: (x) => ({ ...x, relanceDue: false }),
      });
    }
    return puces;
  });

  /** Fusionne une modification partielle dans les filtres actuels et émet le tout. */
  protected emettre(modification: Partial<FiltresTableau>): void {
    this.filtresChange.emit({ ...this.filtres(), ...modification });
  }

  /** La valeur vide de la liste veut dire « Tous les scores », donc aucun minimum. */
  protected emettreScore(valeur: string): void {
    this.emettre({ scoreMinimum: valeur ? Number(valeur) : null });
  }
}
