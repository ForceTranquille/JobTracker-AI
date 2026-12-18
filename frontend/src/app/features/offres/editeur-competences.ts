import { LiveAnnouncer } from '@angular/cdk/a11y';
import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  OnInit,
  inject,
  input,
  output,
  signal,
} from '@angular/core';

import { CompetenceRequise } from '../../core/models/api.models';
import { IMPORTANCES_COMPETENCE, ImportanceCompetence } from '../../core/models/enums';
import { LibellePipe } from '../../shared/libelle.pipe';
import { normaliser } from '../../shared/texte';
import { Bouton } from '../../shared/ui/bouton';
import { Icone } from '../../shared/ui/icone';

/** Ligne en cours de modification ; les années restent du texte tant que la saisie n'est pas validée. */
interface Ligne {
  cle: number;
  nom: string;
  importance: ImportanceCompetence;
  annees: string;
}

/** Longueur maximale d'un nom de compétence (la même que l'API). */
const LONGUEUR_MAX_NOM = 100;

/**
 * Éditeur des compétences demandées par une offre : chaque ligne a un nom, une importance et des années
 * minimales facultatives. Les modifications restent locales jusqu'à « Enregistrer », qui émet la liste complète.
 */
@Component({
  selector: 'app-editeur-competences',
  imports: [Bouton, Icone, LibellePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <form class="editeur" (submit)="$event.preventDefault(); valider()" novalidate>
      @if (lignes().length === 0) {
        <p class="neutre">Aucune compétence. Ajoutez celles que l’offre demande.</p>
      } @else {
        <ul class="lignes" aria-label="Compétences demandées">
          @for (l of lignes(); track l.cle; let i = $index) {
            <li class="ligne">
              <label class="visuellement-masque" [for]="'comp-nom-' + l.cle"
                >Compétence {{ i + 1 }}</label
              >
              <input
                [id]="'comp-nom-' + l.cle"
                class="saisie ligne__nom"
                type="text"
                [value]="l.nom"
                [attr.maxlength]="longueurMax"
                placeholder="Ex. C#"
                (input)="changer(i, 'nom', $event)"
              />
              <label class="visuellement-masque" [for]="'comp-imp-' + l.cle"
                >Importance de {{ l.nom || 'la compétence' }}</label
              >
              <select
                [id]="'comp-imp-' + l.cle"
                class="saisie ligne__importance"
                (change)="changer(i, 'importance', $event)"
              >
                @for (imp of importances; track imp) {
                  <option [value]="imp" [selected]="imp === l.importance">
                    {{ imp | libelle: 'importance' }}
                  </option>
                }
              </select>
              <label class="visuellement-masque" [for]="'comp-ans-' + l.cle"
                >Années minimales pour {{ l.nom || 'la compétence' }}</label
              >
              <input
                [id]="'comp-ans-' + l.cle"
                class="saisie ligne__annees chiffres"
                type="number"
                min="0"
                max="60"
                inputmode="numeric"
                placeholder="ans"
                [value]="l.annees"
                (input)="changer(i, 'annees', $event)"
              />
              <button
                appBouton
                variante="fantome"
                taille="sm"
                [seuleIcone]="true"
                icone="supprimer"
                type="button"
                [attr.aria-label]="'Retirer ' + (l.nom || 'cette ligne')"
                (click)="retirer(i)"
              ></button>
            </li>
          }
        </ul>
      }
      @if (erreur(); as m) {
        <p class="champ__erreur" role="alert"><app-icone nom="alerte" />{{ m }}</p>
      }
      <button
        appBouton
        class="ajouter"
        variante="fantome"
        taille="sm"
        icone="ajouter"
        type="button"
        (click)="ajouter()"
      >
        Ajouter une compétence
      </button>
      <div class="actions">
        <button appBouton variante="fantome" taille="sm" type="button" (click)="annule.emit()">
          Annuler
        </button>
        <button
          appBouton
          variante="primaire"
          taille="sm"
          type="submit"
          [chargement]="enregistrement()"
          [disabled]="enregistrement()"
        >
          Enregistrer
        </button>
      </div>
    </form>
  `,
  styles: `
    .editeur {
      display: flex;
      flex-direction: column;
      gap: var(--espace-3);
    }
    .lignes {
      display: flex;
      flex-direction: column;
      gap: var(--espace-3);
      margin: 0;
      padding: 0;
      list-style: none;
    }
    /* Le nom prend toute la largeur (la carte est étroite) ; importance, années et retrait se partagent la 2e ligne. */
    .ligne {
      display: grid;
      grid-template-columns: minmax(0, 1fr) 5rem auto;
      gap: var(--espace-2);
      align-items: center;
      padding-bottom: var(--espace-3);
      border-bottom: 1px solid var(--couleur-bordure-discrete);
    }
    .ligne__nom {
      grid-column: 1 / -1;
    }
    .ajouter {
      align-self: flex-start;
    }
    .actions {
      display: flex;
      justify-content: flex-end;
      gap: var(--espace-2);
    }
    .neutre {
      margin: 0;
      color: var(--couleur-texte-secondaire);
      font-size: var(--texte-sm);
    }
  `,
})
export class EditeurCompetences implements OnInit {
  private readonly annonceur = inject(LiveAnnouncer);
  private readonly hote = inject<ElementRef<HTMLElement>>(ElementRef);

  /** Compétences de départ (celles de l'offre). */
  readonly competences = input.required<readonly CompetenceRequise[]>();
  /** Enregistrement en cours côté parent. */
  readonly enregistrement = input(false);
  /** Liste validée, prête à envoyer. */
  readonly enregistre = output<CompetenceRequise[]>();
  readonly annule = output<void>();

  protected readonly importances = IMPORTANCES_COMPETENCE;
  protected readonly longueurMax = LONGUEUR_MAX_NOM;
  protected readonly lignes = signal<Ligne[]>([]);
  protected readonly erreur = signal<string | null>(null);
  private prochaineCle = 0;

  ngOnInit(): void {
    this.lignes.set(
      this.competences().map((c) => ({
        cle: this.prochaineCle++,
        nom: c.nom,
        importance: c.importance,
        annees: c.anneesMinimum === null ? '' : String(c.anneesMinimum),
      })),
    );
  }

  protected changer(index: number, champ: 'nom' | 'importance' | 'annees', evenement: Event): void {
    const valeur = (evenement.target as HTMLInputElement | HTMLSelectElement).value;
    this.lignes.update((lignes) =>
      lignes.map((l, i) => (i === index ? { ...l, [champ]: valeur } : l)),
    );
    this.erreur.set(null);
  }

  /** Ajoute une ligne vide (obligatoire par défaut) et y place le curseur. */
  protected ajouter(): void {
    const cle = this.prochaineCle++;
    this.lignes.update((lignes) => [
      ...lignes,
      { cle, nom: '', importance: 'Obligatoire', annees: '' },
    ]);
    queueMicrotask(() =>
      this.hote.nativeElement.querySelector<HTMLInputElement>(`#comp-nom-${cle}`)?.focus(),
    );
  }

  protected retirer(index: number): void {
    const nom = this.lignes()[index]?.nom;
    this.lignes.update((lignes) => lignes.filter((_, i) => i !== index));
    this.erreur.set(null);
    if (nom) void this.annonceur.announce(`${nom} retirée.`, 'polite');
  }

  /**
   * Vérifie la liste (lignes vides ignorées, noms uniques sans tenir compte de la casse ni des accents, années
   * entre 0 et 60) et l'émet. Une erreur s'affiche sous la liste et place le curseur sur la ligne fautive.
   */
  protected valider(): void {
    const remplies = this.lignes().filter((l) => l.nom.trim() || l.annees.trim());
    const vus = new Set<string>();
    const resultat: CompetenceRequise[] = [];
    for (const l of remplies) {
      const nom = l.nom.trim();
      if (!nom) return this.signaler(l, 'Donnez un nom à chaque compétence, ou retirez la ligne.');
      if (nom.length > LONGUEUR_MAX_NOM)
        return this.signaler(l, `${LONGUEUR_MAX_NOM} caractères au maximum.`);
      const cle = normaliser(nom);
      if (vus.has(cle)) return this.signaler(l, `« ${nom} » apparaît deux fois.`);
      vus.add(cle);
      const annees = l.annees.trim() === '' ? null : Number(l.annees);
      if (annees !== null && (!Number.isInteger(annees) || annees < 0 || annees > 60)) {
        return this.signaler(
          l,
          `Années pour « ${nom} » : un nombre entier entre 0 et 60, ou laissez vide.`,
        );
      }
      resultat.push({ nom, importance: l.importance, anneesMinimum: annees });
    }
    this.enregistre.emit(resultat);
  }

  private signaler(ligne: Ligne, message: string): void {
    this.erreur.set(message);
    this.hote.nativeElement.querySelector<HTMLInputElement>(`#comp-nom-${ligne.cle}`)?.focus();
  }
}
