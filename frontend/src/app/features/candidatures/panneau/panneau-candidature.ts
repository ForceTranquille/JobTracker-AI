import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';

import { Candidature } from '../../../core/models/api.models';
import { Bouton } from '../../../shared/ui/bouton';
import { CandidatureChargee, DetailCandidature } from '../detail/detail-candidature';
import { idCourt } from '../kanban/organisation-tableau';

export interface DonneesPanneauCandidature {
  id: string;
  /** Appelé à chaque modification faite dans le panneau (le tableau se met à jour). */
  surModification?: (candidature: Candidature) => void;
}

export const ID_TITRE_PANNEAU = 'titre-panneau-candidature';

/**
 * Panneau latéral d'une candidature (CDK Dialog ancré à droite, 560 px ; plein écran sur mobile).
 * En-tête : numéro court, titre, « Ouvrir en pleine page », fermer. Corps : le détail en mode « panneau ».
 * Focus piégé, Échap ferme, le focus revient à la carte d'origine (restoreFocus du CDK).
 */
@Component({
  selector: 'app-panneau-candidature',
  imports: [RouterLink, Bouton, DetailCandidature],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <header class="entete">
      <div class="entete__ligne">
        <span class="numero">{{ numero() }}</span>
        <div class="actions">
          <a
            appBouton
            variante="fantome"
            taille="sm"
            icone="lienExterne"
            [routerLink]="['/candidatures', donnees.id]"
            >Ouvrir en pleine page</a
          >
          <button
            appBouton
            variante="fantome"
            taille="sm"
            [seuleIcone]="true"
            icone="fermer"
            type="button"
            aria-label="Fermer le panneau"
            data-fermer
            (click)="reference.close()"
          ></button>
        </div>
      </div>
      <h2 class="titre" [id]="idTitre">{{ titre() }}</h2>
    </header>
    <div class="corps">
      <app-detail-candidature
        [id]="donnees.id"
        mode="panneau"
        (chargee)="charger($event)"
        (modifiee)="modifier($event)"
      />
    </div>
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      height: 100%;
      min-height: 0;
    }
    .entete {
      flex: none;
      display: flex;
      flex-direction: column;
      gap: var(--espace-1);
      padding: var(--espace-3) var(--espace-4) var(--espace-4) var(--espace-6);
      border-bottom: 1px solid var(--couleur-bordure-discrete);
    }
    .entete__ligne {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: var(--espace-2);
      min-height: 32px;
    }
    .numero {
      font-family: var(--police-mono);
      font-size: var(--texte-sm);
      color: var(--couleur-texte-secondaire);
    }
    .actions {
      display: flex;
      align-items: center;
      gap: var(--espace-1);
    }
    .titre {
      padding-right: var(--espace-2);
      font-size: var(--texte-lg);
      letter-spacing: var(--approche-grand-titre);
    }
    .corps {
      flex: 1;
      min-height: 0;
      overflow-y: auto;
      padding: var(--espace-5) var(--espace-6) var(--espace-8);
      overscroll-behavior: contain;
    }
    @media (max-width: 640px) {
      .entete {
        padding-left: var(--espace-4);
      }
      .corps {
        padding: var(--espace-4) var(--espace-4) var(--espace-8);
      }
    }
  `,
})
export class PanneauCandidature {
  protected readonly donnees = inject<DonneesPanneauCandidature>(DIALOG_DATA);
  protected readonly reference = inject(DialogRef);

  protected readonly idTitre = ID_TITRE_PANNEAU;
  protected readonly numero = computed(() => idCourt(this.donnees.id));
  protected readonly titre = signal('Candidature');

  protected charger({ offre }: CandidatureChargee): void {
    if (offre) {
      this.titre.set(offre.titre);
    }
  }

  protected modifier(candidature: Candidature): void {
    this.donnees.surModification?.(candidature);
  }
}
