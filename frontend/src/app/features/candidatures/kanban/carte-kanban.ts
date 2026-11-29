import { CdkMenu, CdkMenuItem, CdkMenuTrigger } from '@angular/cdk/menu';
import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';

import { StatutCandidature } from '../../../core/models/enums';
import { dateRelative } from '../../../shared/dates';
import { LIBELLES_STATUT } from '../../../shared/libelles';
import { transitionsPossibles } from '../../../shared/transitions';
import { Avatar } from '../../../shared/ui/avatar';
import { Badge } from '../../../shared/ui/badge';
import { Icone } from '../../../shared/ui/icone';
import { PastilleScore } from '../../../shared/ui/pastille-score';
import { CarteTableau } from './carte-tableau';

/**
 * Carte du Kanban. Toute la carte mène au détail (lien étendu par ::after), le bouton « Déplacer vers… »
 * reste un contrôle distinct au-dessus du lien : aucun élément interactif n'est imbriqué dans un autre.
 * Le menu (CDK Menu) est l'alternative clavier et lecteur d'écran au glisser-déposer (WCAG 2.5.7).
 */
@Component({
  selector: 'app-carte-kanban',
  imports: [
    RouterLink,
    DatePipe,
    CdkMenu,
    CdkMenuItem,
    CdkMenuTrigger,
    Avatar,
    Badge,
    Icone,
    PastilleScore,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @let c = carte();
    <article class="carte" [attr.aria-labelledby]="'titre-' + c.candidature.id">
      <div class="haut">
        <app-avatar [nom]="c.nomEntreprise" [taille]="24" />
        <div class="textes">
          <h3 class="titre" [id]="'titre-' + c.candidature.id">
            <a class="lien" draggable="false" [routerLink]="['/candidatures', c.candidature.id]">{{
              c.titreOffre
            }}</a>
          </h3>
          <p class="entreprise">{{ c.nomEntreprise }}</p>
        </div>
        <button
          type="button"
          class="bouton-menu"
          [cdkMenuTriggerFor]="menu"
          [attr.aria-label]="'Déplacer « ' + c.titreOffre + ' » vers…'"
          (pointerdown)="$event.stopPropagation()"
          (mousedown)="$event.stopPropagation()"
          (touchstart)="$event.stopPropagation()"
        >
          <app-icone nom="plus" />
        </button>
      </div>
      <div class="bas">
        @if (c.candidature.score; as score) {
          <app-pastille-score [valeur]="score.valeur" />
        }
        @if (c.candidature.relanceEstDue) {
          <app-badge ton="avertissement"
            ><app-icone nom="relance" [taille]="14" />Relance due</app-badge
          >
        }
        <time
          class="date"
          [attr.datetime]="c.activiteLe"
          [attr.title]="c.activiteLe | date: 'long'"
        >
          <span class="visuellement-masque">Dernière activité </span>{{ quand() }}
        </time>
      </div>
    </article>

    <ng-template #menu>
      <div class="menu" cdkMenu aria-label="Déplacer vers">
        <div class="menu__titre" role="none" aria-hidden="true">Déplacer vers</div>
        @for (s of destinations(); track s) {
          <button
            type="button"
            class="menu__element"
            cdkMenuItem
            (cdkMenuItemTriggered)="deplacer.emit(s)"
          >
            <span [class]="'point statut--' + s.toLowerCase()" aria-hidden="true"></span>
            {{ libelles[s] }}
          </button>
        } @empty {
          <button type="button" class="menu__element" cdkMenuItem disabled>
            Candidature terminée : aucun déplacement
          </button>
        }
      </div>
    </ng-template>
  `,
  styleUrl: './carte-kanban.scss',
})
export class CarteKanban {
  readonly carte = input.required<CarteTableau>();
  readonly deplacer = output<StatutCandidature>();

  protected readonly libelles = LIBELLES_STATUT;
  protected readonly destinations = computed(() => transitionsPossibles(this.carte().statut));
  protected readonly quand = computed(() => dateRelative(this.carte().activiteLe));
}
