import { CdkMenu, CdkMenuItem, CdkMenuTrigger } from '@angular/cdk/menu';
import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';

import { StatutCandidature } from '../../../core/models/enums';
import { dateRelative, depuisDateIso } from '../../../shared/dates';
import { LIBELLES_MODE_TRAVAIL, LIBELLES_STATUT } from '../../../shared/libelles';
import { transitionsPossibles } from '../../../shared/transitions';
import { Avatar } from '../../../shared/ui/avatar';
import { Icone } from '../../../shared/ui/icone';
import { CarteTableau } from './carte-tableau';
import { LIBELLES_PLAGE, extraireEtiquettes, idCourt, plageScoreCarte } from './organisation-tableau';
import { ChampCarte, parametresParDefaut } from './parametres-tableau';

/**
 * Carte du tableau, à la manière d'Azure Boards : barre de couleur selon la plage de score (le score est
 * aussi écrit), numéro court, titre, entreprise, champs choisis dans « Paramètres du tableau » et
 * étiquettes des compétences manquantes.
 *
 * Le titre est un lien étendu (::after) qui ouvre le panneau latéral (?detail=<id>). Le bouton
 * « Déplacer vers… » reste un contrôle distinct au-dessus du lien : aucun élément interactif n'est
 * imbriqué. Son menu (CDK Menu) est l'alternative clavier au glisser-déposer (WCAG 2.5.7).
 */
@Component({
  selector: 'app-carte-kanban',
  imports: [RouterLink, DatePipe, CdkMenu, CdkMenuItem, CdkMenuTrigger, Avatar, Icone],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @let c = carte();
    @let ch = champs();
    <article
      [class]="'carte plage-' + plage()"
      [attr.aria-labelledby]="'titre-' + c.candidature.id"
    >
      @if (ch.numero || ch.date) {
        <div class="meta">
          @if (ch.numero) {
            <span class="numero">{{ numero() }}</span>
          }
          @if (ch.date) {
            <time
              class="date"
              [attr.datetime]="c.activiteLe"
              [attr.title]="c.activiteLe | date: 'long'"
            >
              <span class="visuellement-masque">Dernière activité </span>{{ quand() }}
            </time>
          }
        </div>
      }
      <h3 class="titre" [id]="'titre-' + c.candidature.id">
        <a
          class="lien"
          draggable="false"
          [routerLink]="[]"
          [queryParams]="{ detail: c.candidature.id }"
          queryParamsHandling="merge"
          >{{ c.titreOffre }}</a
        >
      </h3>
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

      <p class="entreprise"><app-avatar [nom]="c.nomEntreprise" [taille]="18" />{{ c.nomEntreprise }}</p>

      @if (afficherChamps()) {
        <dl class="champs">
          @if (ch.score) {
            <div class="champ-carte">
              <dt>Score </dt>
              <dd>
                @if (c.candidature.score; as s) {
                  <span class="score chiffres">{{ s.valeur }}</span
                  ><span class="visuellement-masque"> sur 100, {{ libellePlage() }}</span>
                } @else {
                  <span class="neutre">Non calculé</span>
                }
              </dd>
            </div>
          }
          @if (ch.relance && c.candidature.dateRelance) {
            <div class="champ-carte">
              <dt>Relance</dt>
              <dd [class.due]="c.candidature.relanceEstDue">
                @if (c.candidature.relanceEstDue) {
                  <app-icone nom="relance" [taille]="14" />
                }
                <time [attr.datetime]="c.candidature.dateRelance">{{
                  dateRelance() | date: 'd MMM'
                }}</time>
                @if (c.candidature.relanceEstDue) {
                  <span class="due__texte">· due</span>
                }
              </dd>
            </div>
          }
          @if (ch.modeTravail && c.modeTravail) {
            <div class="champ-carte">
              <dt>Mode</dt>
              <dd>{{ libellesMode[c.modeTravail] }}</dd>
            </div>
          }
        </dl>
      }

      @if (ch.etiquettes && etiquettes().visibles.length > 0) {
        <ul class="etiquettes" aria-label="Compétences manquantes">
          @for (e of etiquettes().visibles; track e) {
            <li class="etiquette" [attr.title]="e">{{ e }}</li>
          }
          @if (etiquettes().reste > 0) {
            <li class="etiquette etiquette--reste" [attr.title]="toutesEtiquettes()">
              <span aria-hidden="true">+{{ etiquettes().reste }}</span
              ><span class="visuellement-masque"
                >et {{ etiquettes().reste }} autre{{ etiquettes().reste > 1 ? 's' : '' }}</span
              >
            </li>
          }
        </ul>
      }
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
  /** Candidature affichée, avec son offre et son entreprise déjà jointes. */
  readonly carte = input.required<CarteTableau>();
  /** Champs affichés (Paramètres du tableau). */
  readonly champs = input<Record<ChampCarte, boolean>>(parametresParDefaut().champs);
  /** Statut choisi dans le menu « Déplacer vers… ». Le parent traite ce choix comme un glisser-déposer. */
  readonly deplacer = output<StatutCandidature>();

  /** Libellés exposés au gabarit. */
  protected readonly libelles = LIBELLES_STATUT;
  protected readonly libellesMode = LIBELLES_MODE_TRAVAIL;
  /** Statuts permis depuis le statut actuel. Vide pour une candidature terminée : le menu affiche alors un élément désactivé. */
  protected readonly destinations = computed(() => transitionsPossibles(this.carte().statut));
  /** Dernière activité en format relatif (« il y a 3 j ») ; la date complète reste dans l'infobulle. */
  protected readonly quand = computed(() => dateRelative(this.carte().activiteLe));
  /** Numéro court affiché en haut de la carte. */
  protected readonly numero = computed(() => idCourt(this.carte().candidature.id));
  /** Plage de score, qui donne la couleur de la barre latérale. */
  protected readonly plage = computed(() => plageScoreCarte(this.carte().candidature.score?.valeur));
  /** Plage en mots pour les lecteurs d'écran, puisque la barre n'est qu'une couleur. */
  protected readonly libellePlage = computed(() => LIBELLES_PLAGE[this.plage()]);
  /** Date de relance convertie en date locale, pour éviter qu'un « yyyy-MM-dd » lu en UTC recule d'un jour au Québec. */
  protected readonly dateRelance = computed(() => depuisDateIso(this.carte().candidature.dateRelance));
  /** Trois étiquettes au plus sur la carte. */
  protected readonly etiquettes = computed(() => extraireEtiquettes(this.carte().candidature.score));
  /** Liste complète des compétences manquantes, montrée en infobulle sur la pastille « +N ». */
  protected readonly toutesEtiquettes = computed(() =>
    extraireEtiquettes(this.carte().candidature.score, 99).visibles.join(', '),
  );

  /** Faux quand aucun champ coché n'a de valeur pour cette carte : on évite d'afficher une liste de définitions vide. */
  protected readonly afficherChamps = computed(() => {
    const ch = this.champs();
    const c = this.carte();
    return ch.score || (ch.relance && !!c.candidature.dateRelance) || (ch.modeTravail && !!c.modeTravail);
  });
}
