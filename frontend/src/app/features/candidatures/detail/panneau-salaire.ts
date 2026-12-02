import { ChangeDetectionStrategy, Component, input } from '@angular/core';

import { Icone } from '../../../shared/ui/icone';
import { EstimationSalaire, formaterFourchette, formaterMontant } from './salaires';

/** Salaire : annoncé, repère du marché (offres semblables connues de l'application) et montant à demander. */
@Component({
  selector: 'app-panneau-salaire',
  imports: [Icone],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="panneau" aria-labelledby="titre-salaire">
      <h2 class="titre" id="titre-salaire"><app-icone nom="salaire" />Salaire</h2>
      @if (estimation(); as e) {
        <dl class="lignes">
          <div class="ligne">
            <dt>Annoncé</dt>
            <dd class="chiffres">{{ e.annonce ? fourchette(e.annonce) : 'Non précisé' }}</dd>
          </div>
          <div class="ligne">
            <dt>Marché</dt>
            <dd class="chiffres">
              @if (e.marche; as m) {
                {{ montant(m.bas, e.devise) }} à {{ montant(m.haut, e.devise) }}
                <span class="detail">médiane {{ montant(m.median, e.devise) }}, {{ m.nombre }} offres semblables</span>
              } @else {
                Pas assez d’offres semblables
              }
            </dd>
          </div>
          <div class="ligne ligne--cible">
            <dt>À demander</dt>
            <dd class="chiffres montant">{{ e.aDemander ? montant(e.aDemander, e.devise) : '—' }}</dd>
          </div>
        </dl>
        <p class="explication">{{ e.explication }}</p>
        @if (e.marche; as m) {
          <details class="comparees">
            <summary>Voir les {{ m.nombre }} offres comparées</summary>
            <ul>
              @for (o of m.offres; track $index) {
                <li><span class="comparees__titre">{{ o.titre }}</span><span class="chiffres">{{ montant(o.annuel, e.devise) }}</span></li>
              }
            </ul>
          </details>
        }
      } @else {
        <p class="explication">Le salaire s’affiche une fois l’offre chargée.</p>
      }
    </section>
  `,
  styles: `
    .panneau {
      display: flex;
      flex-direction: column;
      gap: var(--espace-3);
      margin-top: var(--espace-4);
      padding: var(--espace-5);
      border: 1px solid var(--couleur-bordure-discrete);
      border-radius: var(--rayon-lg);
      background: var(--couleur-surface);
      box-shadow: var(--ombre-xs);
    }
    .titre {
      display: flex;
      align-items: center;
      gap: var(--espace-2);
      font-size: var(--texte-md);
    }
    .titre app-icone {
      color: var(--couleur-accent-texte);
    }
    .lignes {
      display: flex;
      flex-direction: column;
      gap: var(--espace-2);
      margin: 0;
    }
    .ligne {
      display: flex;
      justify-content: space-between;
      align-items: baseline;
      gap: var(--espace-3);
    }
    dt {
      color: var(--couleur-texte-secondaire);
    }
    dd {
      margin: 0;
      text-align: right;
    }
    .detail {
      display: block;
      font-size: var(--texte-xs);
      color: var(--couleur-texte-secondaire);
    }
    .ligne--cible {
      padding-top: var(--espace-3);
      border-top: 1px solid var(--couleur-bordure-discrete);
    }
    .ligne--cible dt {
      color: var(--couleur-texte);
      font-weight: var(--graisse-demi);
    }
    .montant {
      font-size: var(--texte-lg);
      font-weight: var(--graisse-forte);
      letter-spacing: var(--approche-titre);
      color: var(--couleur-accent-texte);
    }
    .explication {
      font-size: var(--texte-sm);
      color: var(--couleur-texte-secondaire);
    }
    .comparees summary {
      font-size: var(--texte-sm);
      color: var(--couleur-accent-texte);
      cursor: pointer;
    }
    .comparees summary:focus-visible {
      outline: var(--focus-anneau);
      outline-offset: var(--focus-decalage);
      border-radius: var(--rayon-sm);
    }
    .comparees ul {
      display: flex;
      flex-direction: column;
      gap: var(--espace-1);
      margin: var(--espace-2) 0 0;
      padding: 0;
      list-style: none;
      font-size: var(--texte-sm);
    }
    .comparees li {
      display: flex;
      justify-content: space-between;
      gap: var(--espace-3);
    }
    .comparees__titre {
      min-width: 0;
      overflow: hidden;
      text-overflow: ellipsis;
      white-space: nowrap;
      color: var(--couleur-texte-secondaire);
    }
  `,
})
export class PanneauSalaire {
  /** Estimation calculée par le parent ; null tant que l'offre n'est pas chargée, avec un message d'attente. */
  readonly estimation = input<EstimationSalaire | null>(null);
  /** Fonctions de mise en forme exposées au gabarit. */
  protected readonly fourchette = formaterFourchette;
  protected readonly montant = formaterMontant;
}
