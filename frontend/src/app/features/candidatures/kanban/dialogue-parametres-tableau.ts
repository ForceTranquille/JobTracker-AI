import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';

import { StatutCandidature } from '../../../core/models/enums';
import { LIBELLES_STATUT } from '../../../shared/libelles';
import { Bouton } from '../../../shared/ui/bouton';
import {
  CHAMPS_CARTE,
  ChampCarte,
  LIBELLES_CHAMPS,
  ParametresTableau,
  STATUTS_AVEC_LIMITE,
  limiteValide,
  parametresParDefaut,
} from './parametres-tableau';

/**
 * « Paramètres du tableau » (CDK Dialog) : champs des cartes, couloirs, limites par colonne.
 * Les changements sont appliqués à « Enregistrer » ; « Annuler » ou Échap les abandonne.
 * Le dialogue se ferme avec les nouveaux paramètres (ou undefined).
 */
@Component({
  selector: 'app-dialogue-parametres-tableau',
  imports: [Bouton],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <form class="formulaire" (submit)="$event.preventDefault(); enregistrer()">
      <div class="dialogue__entete">
        <div>
          <h2 id="titre-parametres-tableau">Paramètres du tableau</h2>
          <p>Choisissez ce que montrent les cartes et comment le tableau est organisé.</p>
        </div>
      </div>

      <div class="dialogue__corps">
        <div class="section">
          <fieldset class="groupe">
            <legend class="groupe__titre">Champs des cartes</legend>
            <div class="cases">
              @for (champ of champs; track champ) {
                <label class="case">
                  <input
                    type="checkbox"
                    [checked]="brouillon().champs[champ]"
                    (change)="basculerChamp(champ, $any($event.target).checked)"
                  />
                  {{ libellesChamps[champ] }}
                </label>
              }
            </div>
          </fieldset>
        </div>

        <div class="section">
          <fieldset class="groupe">
            <legend class="groupe__titre">Couloirs</legend>
            <label class="case case--interrupteur">
              <input
                type="checkbox"
                role="switch"
                [checked]="brouillon().couloirs"
                aria-describedby="aide-couloirs"
                (change)="modifier({ couloirs: $any($event.target).checked })"
              />
              Afficher les couloirs
            </label>
            <p class="champ__aide" id="aide-couloirs">
              Deux rangées : « À relancer » (relance due) et « Autres ». Une carte change de couloir
              d’elle-même quand sa relance devient due.
            </p>
          </fieldset>
        </div>

        <div class="section">
          <fieldset class="groupe">
            <legend class="groupe__titre">Limites par colonne</legend>
            <p class="champ__aide" id="aide-limites">
              Nombre maximal de candidatures en cours. Au-delà, l’en-tête de la colonne le signale.
              Laissez vide pour ne fixer aucune limite.
            </p>
            <div class="limites">
              @for (s of statutsLimite; track s) {
                <div class="champ">
                  <label class="champ__libelle" [for]="'limite-' + s">{{
                    libellesStatut[s]
                  }}</label>
                  <input
                    class="saisie chiffres"
                    type="number"
                    inputmode="numeric"
                    min="1"
                    max="99"
                    step="1"
                    placeholder="Aucune"
                    aria-describedby="aide-limites"
                    [id]="'limite-' + s"
                    [value]="brouillon().limites[s] ?? ''"
                    (input)="modifierLimite(s, $any($event.target).value)"
                  />
                </div>
              }
            </div>
          </fieldset>
        </div>
      </div>

      <div class="dialogue__pied">
        <button
          appBouton
          variante="fantome"
          type="button"
          class="reinitialiser"
          (click)="reinitialiser()"
        >
          Valeurs par défaut
        </button>
        <button appBouton type="button" (click)="reference.close()">Annuler</button>
        <button appBouton variante="primaire" type="submit">Enregistrer</button>
      </div>
    </form>
  `,
  styles: `
    .formulaire {
      display: flex;
      flex-direction: column;
      min-height: 0;
    }
    .groupe {
      display: flex;
      flex-direction: column;
      gap: var(--espace-2);
    }
    .section + .section {
      margin-top: var(--espace-5);
      padding-top: var(--espace-5);
      border-top: 1px solid var(--couleur-bordure-discrete);
    }
    .groupe__titre {
      padding: 0;
      margin-bottom: var(--espace-1);
      font-size: var(--texte-base);
      font-weight: var(--graisse-demi);
    }
    .cases {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(220px, 1fr));
      gap: var(--espace-1) var(--espace-4);
    }
    .limites {
      display: grid;
      grid-template-columns: repeat(4, minmax(0, 1fr));
      gap: var(--espace-3);
    }
    .reinitialiser {
      margin-right: auto;
    }
    @media (max-width: 640px) {
      .limites {
        grid-template-columns: repeat(2, minmax(0, 1fr));
      }
    }
  `,
})
export class DialogueParametresTableau {
  /** Référence du dialogue : sa fermeture renvoie le résultat à l'appelant. */
  protected readonly reference = inject<DialogRef<ParametresTableau>>(DialogRef);
  private readonly initiaux = inject<ParametresTableau>(DIALOG_DATA);

  /** Copie profonde des paramètres reçus, modifiée librement : l'appelant ne voit rien changer avant « Enregistrer ». */
  protected readonly brouillon = signal<ParametresTableau>(structuredClone(this.initiaux));
  /** Listes et libellés exposés au gabarit. */
  protected readonly champs = CHAMPS_CARTE;
  protected readonly libellesChamps = LIBELLES_CHAMPS;
  protected readonly statutsLimite = STATUTS_AVEC_LIMITE;
  protected readonly libellesStatut = LIBELLES_STATUT;

  /** Applique un changement partiel au brouillon. */
  protected modifier(modification: Partial<ParametresTableau>): void {
    this.brouillon.update((p) => ({ ...p, ...modification }));
  }

  /** Affiche ou masque un champ facultatif des cartes. */
  protected basculerChamp(champ: ChampCarte, valeur: boolean): void {
    this.brouillon.update((p) => ({ ...p, champs: { ...p.champs, [champ]: valeur } }));
  }

  /**
   * Une saisie vide ou hors de 1 à 99 retire la limite au lieu de la ramener dans les bornes :
   * l'utilisateur ne se retrouve pas avec une valeur qu'il n'a pas tapée.
   */
  protected modifierLimite(statut: StatutCandidature, texte: string): void {
    const limite = limiteValide(Number(texte));
    this.brouillon.update((p) => {
      const limites = { ...p.limites };
      if (limite === null) {
        delete limites[statut];
      } else {
        limites[statut] = limite;
      }
      return { ...p, limites };
    });
  }

  /**
   * Remet les réglages du dialogue à leurs valeurs par défaut, dans le brouillon seulement : rien n'est enregistré
   * avant « Enregistrer ».
   */
  protected reinitialiser(): void {
    const defaut = parametresParDefaut();
    // Les colonnes et couloirs repliés ne sont pas des réglages de ce dialogue : on les garde.
    this.brouillon.update((p) => ({
      ...defaut,
      colonnesRepliees: p.colonnesRepliees,
      couloirsReplies: p.couloirsReplies,
    }));
  }

  /** Ferme le dialogue en renvoyant le brouillon. C'est l'appelant qui l'écrit dans le stockage local. */
  protected enregistrer(): void {
    this.reference.close(this.brouillon());
  }
}
