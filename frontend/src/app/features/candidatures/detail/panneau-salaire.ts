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
  `,
})
export class PanneauSalaire {
  readonly estimation = input<EstimationSalaire | null>(null);
  protected readonly fourchette = formaterFourchette;
  protected readonly montant = formaterMontant;
}
