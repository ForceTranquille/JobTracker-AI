import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { MatTooltipModule } from '@angular/material/tooltip';
import { RouterLink } from '@angular/router';

import { BadgeScore } from '../../shared/badge-score';
import { CarteTableau } from './carte-tableau';

@Component({
  selector: 'app-carte-candidature',
  imports: [RouterLink, MatIconModule, MatTooltipModule, BadgeScore],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @let c = carte();
    <a class="carte" draggable="false" [routerLink]="['/candidatures', c.candidature.id]">
      <div class="entete">
        <span class="titre">{{ c.titreOffre }}</span>
        @if (c.candidature.score; as score) {
          <app-badge-score [valeur]="score.valeur" />
        }
      </div>
      <div class="entreprise">{{ c.nomEntreprise }}</div>
      @if (c.candidature.relanceEstDue) {
        <div class="relance" matTooltip="La date de relance est atteinte">
          <mat-icon inline>notifications_active</mat-icon> Relance due
        </div>
      }
    </a>
  `,
  styles: `
    :host { display: block; }
    .carte {
      -webkit-user-drag: none;
      display: block;
      padding: 0.75rem;
      border-radius: 8px;
      background: var(--mat-sys-surface);
      box-shadow: var(--mat-sys-level1);
      color: inherit;
      text-decoration: none;
      cursor: grab;
    }
    .entete { display: flex; justify-content: space-between; gap: 0.5rem; align-items: flex-start; }
    .titre { font-weight: 600; }
    .entreprise { margin-top: 0.25rem; color: var(--mat-sys-on-surface-variant); font-size: 0.875rem; }
    .relance {
      margin-top: 0.5rem;
      display: inline-flex;
      align-items: center;
      gap: 0.25rem;
      font-size: 0.8rem;
      font-weight: 600;
      color: #b71c1c;
    }
  `,
})
export class CarteCandidature {
  readonly carte = input.required<CarteTableau>();
}
