import { HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  effect,
  linkedSignal,
  DestroyRef,
  ElementRef,
  Injector,
  afterNextRender,
  computed,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';

import { messageErreur } from '../../core/http/message-erreur';
import { DateIso, EntrepriseRadar, EvenementRadar } from '../../core/models/api.models';
import { ETAPES_RADAR, EtapeRadar, StatutRadar } from '../../core/models/enums';
import { ServiceRadar } from '../../core/services/radar.service';
import { versDateIso } from '../../shared/dates';
import { Bouton } from '../../shared/ui/bouton';
import { Icone } from '../../shared/ui/icone';
import { ServiceConfirmation } from '../../shared/ui/service-confirmation';
import { ETAPES, Suggestion, dateCourte, dateEtape, echeance, grouperParJour, suggestionApres, titreEtape } from './etapes-radar';

/** Ce que la chronologie a changé dans la fiche : la page et le formulaire de la fiche doivent suivre. */
export interface ChangementChronologie {
  evenements: EvenementRadar[];
  statut: StatutRadar;
  prochaineAction: string | null;
  prochaineActionLe: DateIso | null;
}

/**
 * Timeline de la démarche auprès d'une entreprise : ajouter une étape (CV envoyé, entretien…) à sa vraie date,
 * prévoir la prochaine, et relire tout le parcours jour par jour. Chaque jalon a l'icône et la couleur de sa
 * famille (ce que vous avez envoyé, ce qui revient, les entretiens et offres, la fin) ; les changements de statut
 * restent discrets entre deux jalons. Chaque action est enregistrée tout de suite, sans attendre « Enregistrer ».
 */
@Component({
  selector: 'app-chronologie-radar',
  imports: [Bouton, Icone],
  changeDetection: ChangeDetectionStrategy.OnPush,
  // La timeline est dans le formulaire de la fiche : Entrée dans un de ses champs ne doit jamais l'enregistrer.
  host: { '(keydown.enter)': 'entree($event)' },
  template: `
    <fieldset class="ajout" [disabled]="ajoutEnCours()">
      <legend class="ajout__titre">Ajouter une étape</legend>
      <div class="pastilles" role="radiogroup" aria-label="Type d’étape">
        @for (e of etapes; track e) {
          <label class="pastille" [attr.data-famille]="definition(e).famille">
            <input type="radio" name="chronologie-etape" [value]="e" [checked]="etape() === e" (change)="choisir(e)"
              [attr.aria-label]="definition(e).libelle" />
            <app-icone [nom]="definition(e).icone" [taille]="14" /><span aria-hidden="true">{{ definition(e).court }}</span>
          </label>
        }
      </div>
      <div class="ajout__details">
        <div class="champ ajout__detail">
          <label class="champ__libelle" for="chronologie-detail">
            Détail @if (etape() !== 'Note') { <span class="champ__facultatif">facultatif</span> }
          </label>
          <input id="chronologie-detail" class="saisie" type="text" maxlength="1000" autocomplete="off"
            [value]="detail()" (input)="detail.set($any($event.target).value)"
            [placeholder]="etape() === 'Entretien' ? 'Avec Julie Roy, 45 minutes' : 'Pour le poste de développeur .NET'" />
        </div>
        <div class="champ">
          <label class="champ__libelle" for="chronologie-date">Date</label>
          <input id="chronologie-date" class="saisie" type="date" [max]="aujourdhui" [value]="jour()"
            [attr.aria-invalid]="dateFuture() ? 'true' : null" [attr.aria-describedby]="dateFuture() ? 'chronologie-date-erreur' : null"
            (change)="changerJour($any($event.target))" />
          @if (dateFuture()) {
            <p class="champ__erreur" id="chronologie-date-erreur"><app-icone nom="alerte" />Une étape faite ne peut pas être dans le futur.</p>
          }
        </div>
        <button appBouton variante="primaire" icone="ajouter" type="button" class="ajout__bouton"
          [chargement]="ajoutEnCours()" [disabled]="!peutAjouter()" (click)="ajouter()">
          Ajouter l’étape
        </button>
      </div>
    </fieldset>

    <ol class="fil" aria-label="Parcours avec l’entreprise, du plus récent au plus ancien">
      <li class="jalon jalon--avenir">
        <span class="jalon__date">{{ prochaineLe() ? dateCourteIso(prochaineLe()!) : 'À venir' }}</span>
        <span class="jalon__noeud" aria-hidden="true"><app-icone nom="enAttente" [taille]="16" /></span>
        <div class="jalon__contenu" id="chronologie-prochaine" tabindex="-1">
          @if (edition()) {
            <div class="prochaine__edition">
              <div class="champ">
                <label class="champ__libelle" for="chronologie-prochaine-action">Prochaine étape</label>
                <input id="chronologie-prochaine-action" class="saisie" type="text" maxlength="200" autocomplete="off"
                  placeholder="Relancer Julie, préparer l’entretien…" [value]="actionSaisie()"
                  (input)="actionSaisie.set($any($event.target).value)" />
              </div>
              <div class="champ">
                <label class="champ__libelle" for="chronologie-prochaine-date">Pour le <span class="champ__facultatif">facultatif</span></label>
                <input id="chronologie-prochaine-date" class="saisie" type="date" [min]="aujourdhui" [value]="dateSaisie()"
                  (change)="dateSaisie.set($any($event.target).value)" />
              </div>
              <div class="prochaine__boutons">
                <button appBouton taille="sm" variante="primaire" type="button" [chargement]="prevision()" [disabled]="prevision()"
                  (click)="prevoir(actionSaisie(), dateSaisie() || null)">Enregistrer</button>
                <button appBouton taille="sm" type="button" (click)="annulerEdition()">Annuler</button>
              </div>
            </div>
          } @else if (prochaineAction(); as action) {
            <p class="jalon__titre">{{ action }}</p>
            @if (delai(); as d) {
              <p class="jalon__detail" [class.en-retard]="d.enRetard">
                @if (d.enRetard) { <app-icone nom="alerte" [taille]="14" /> }{{ d.texte }}
              </p>
            }
            <div class="jalon__actions">
              <button appBouton taille="sm" variante="fantome" icone="modifier" type="button" (click)="modifier()">Modifier</button>
              <button appBouton taille="sm" variante="fantome" icone="coche" type="button" [disabled]="prevision()" (click)="prevoir(null, null)">
                C’est fait
              </button>
            </div>
          } @else if (suggestion(); as s) {
            <p class="jalon__titre">{{ s.action }} ?</p>
            <p class="jalon__detail">Proposé pour le {{ dateCourteIso(s.le) }}</p>
            <div class="jalon__actions">
              <button appBouton taille="sm" variante="secondaire" icone="calendrier" type="button" [disabled]="prevision()"
                (click)="prevoir(s.action, s.le)">Prévoir</button>
              <button appBouton taille="sm" variante="fantome" type="button" (click)="ignorerSuggestion()">Ignorer</button>
            </div>
          } @else {
            <button appBouton taille="sm" variante="fantome" icone="calendrier" type="button" class="prochaine__vide" (click)="modifier()">
              Prévoir la prochaine étape
            </button>
          }
        </div>
      </li>

      @for (jour of jours(); track jour.cle) {
        @for (e of jour.evenements; track e.id; let premier = $first) {
          <li class="jalon" [class.jalon--statut]="e.automatique" [class.jalon--nouveau]="e.id === dernierAjout()" [attr.data-famille]="famille(e)">
            <span class="jalon__date">
              @if (premier) {
                <time [attr.datetime]="jour.cle"><span aria-hidden="true">{{ jour.date }}</span><span class="cdk-visually-hidden">{{ jour.dateLongue }}</span></time>
              }
            </span>
            <span class="jalon__noeud" aria-hidden="true">
              @if (!e.automatique) { <app-icone [nom]="icone(e)" [taille]="16" /> }
            </span>
            <div class="jalon__contenu">
              <p class="jalon__titre">{{ titre(e) }}</p>
              @if (!e.automatique && e.description) {
                <p class="jalon__detail">{{ e.description }}</p>
              }
              @if (!e.automatique) {
                <button type="button" class="jalon__retirer" [disabled]="retraitEnCours() === e.id"
                  [attr.aria-label]="'Retirer l’étape « ' + titre(e) + ' » du ' + jour.dateLongue" (click)="retirer(e, jour.dateLongue)">
                  <app-icone nom="supprimer" [taille]="14" />
                </button>
              }
            </div>
          </li>
        }
      } @empty {
        <li class="jalon jalon--vide">
          <span class="jalon__date"></span>
          <span class="jalon__noeud" aria-hidden="true"></span>
          <p class="jalon__contenu aide">Rien encore. Notez votre première démarche : un CV envoyé, un appel, un message sur LinkedIn.</p>
        </li>
      }
    </ol>

    @if (erreur(); as m) {
      <p class="champ__erreur" role="alert"><app-icone nom="alerte" />{{ m }}</p>
    }
    <p class="cdk-visually-hidden" aria-live="polite">{{ annonce() }}</p>
  `,
  styles: `
    :host {
      --colonne-date: 4.75rem;
      --noeud: 30px;
      --ecart: var(--espace-3);
      /* Fond du panneau de la fiche : l'anneau qui détache chaque jalon du rail se confond avec lui. */
      --fond-fil: var(--couleur-surface-superposee);
      display: flex; flex-direction: column; gap: var(--espace-4);
    }

    /* Sélecteur d'étape : des pastilles, la couleur de la famille apparaît au choix. */
    .ajout { margin: 0; padding: var(--espace-3); border: 1px solid var(--couleur-bordure-discrete); border-radius: var(--rayon-lg);
      background: var(--couleur-surface-creuse); display: flex; flex-direction: column; gap: var(--espace-3); min-width: 0; }
    .ajout__titre { padding: 0; float: left; font-size: var(--texte-sm); font-weight: var(--graisse-demi); }
    .pastilles { clear: both; display: flex; flex-wrap: wrap; gap: var(--espace-1-5); }
    .pastille {
      position: relative; display: inline-flex; align-items: center; gap: var(--espace-1); min-height: 32px;
      padding: 0 var(--espace-2-5, 10px); border: 1px solid var(--couleur-bordure); border-radius: var(--rayon-plein);
      background: var(--couleur-surface); font-size: var(--texte-sm); cursor: pointer; user-select: none;
    }
    .pastille input { position: absolute; inset: 0; margin: 0; opacity: 0; cursor: pointer; }
    .pastille:hover { border-color: var(--couleur-bordure-forte); }
    .pastille:has(input:focus-visible) { outline: 2px solid var(--couleur-focus); outline-offset: 2px; }
    .pastille:has(input:checked) { border-color: transparent; background: var(--fond); color: var(--texte); font-weight: var(--graisse-moyenne);
      box-shadow: inset 0 0 0 1.5px var(--point); }
    .ajout__details { display: grid; grid-template-columns: minmax(0, 1fr) 9.5rem auto; gap: var(--espace-2); align-items: end; }
    .ajout__details .champ__libelle { font-size: var(--texte-xs); }

    /* Le fil : date à gauche, rail et jalons au centre, contenu à droite. */
    .fil { margin: 0; padding: 0; list-style: none; }
    .jalon {
      position: relative; display: grid; grid-template-columns: var(--colonne-date) var(--noeud) minmax(0, 1fr);
      column-gap: var(--ecart); padding-bottom: var(--espace-4);
    }
    .jalon::before {
      content: ''; position: absolute; top: 0; bottom: 0; width: 2px;
      left: calc(var(--colonne-date) + var(--ecart) + var(--noeud) / 2 - 1px); background: var(--couleur-bordure);
    }
    .jalon:first-child::before { top: calc(var(--noeud) / 2); }
    .jalon:last-child::before { bottom: auto; height: calc(var(--noeud) / 2); }
    .jalon:only-child::before { display: none; }
    .jalon__date {
      padding-top: 6px; text-align: right; font-size: var(--texte-sm); font-weight: var(--graisse-demi);
      font-variant-numeric: tabular-nums; color: var(--couleur-texte); overflow-wrap: anywhere; line-height: 1.3;
    }
    .jalon__noeud {
      position: relative; z-index: 1; display: grid; place-items: center; width: var(--noeud); height: var(--noeud);
      border-radius: 50%; background: var(--fond); color: var(--texte); box-shadow: 0 0 0 4px var(--fond-fil);
    }
    .jalon__contenu { position: relative; min-width: 0; padding-top: 5px; padding-right: var(--espace-6); }
    .jalon__contenu:focus { outline: none; }
    .jalon__titre { font-weight: var(--graisse-demi); line-height: 1.35; }
    .jalon__detail { margin-top: 2px; font-size: var(--texte-sm); color: var(--couleur-texte-secondaire); overflow-wrap: anywhere; }
    .jalon__actions { display: flex; flex-wrap: wrap; gap: var(--espace-1); margin-top: var(--espace-1-5); margin-left: calc(-1 * var(--espace-2)); }
    .jalon__retirer {
      position: absolute; top: 2px; right: 0; display: grid; place-items: center; width: 28px; height: 28px;
      border: 0; border-radius: var(--rayon-md); background: none; color: var(--couleur-texte-secondaire); cursor: pointer;
    }
    .jalon__retirer:hover { background: var(--couleur-surface-survol); color: var(--danger-texte); }
    .jalon__retirer:focus-visible { outline: 2px solid var(--couleur-focus); outline-offset: 1px; }

    /* Le jalon à venir : anneau en pointillé, rail en pointillé jusqu'au premier jalon passé. */
    .jalon--avenir { --fond: var(--fond-fil); --texte: var(--couleur-accent-texte); }
    .jalon--avenir::before { background: repeating-linear-gradient(to bottom, var(--couleur-bordure-forte) 0 4px, transparent 4px 8px); }
    .jalon--avenir .jalon__noeud { box-shadow: 0 0 0 4px var(--fond-fil), inset 0 0 0 2px var(--couleur-accent-bordure); }
    .jalon--avenir .jalon__date { color: var(--couleur-accent-texte); }
    .en-retard { display: inline-flex; align-items: center; gap: var(--espace-1); color: var(--avertissement-texte); font-weight: var(--graisse-moyenne); }
    .prochaine__vide { margin-left: calc(-1 * var(--espace-2)); }
    .prochaine__edition { display: grid; grid-template-columns: minmax(0, 1fr) 9.5rem; gap: var(--espace-2); align-items: end; }
    .prochaine__boutons { grid-column: 1 / -1; display: flex; gap: var(--espace-2); }

    /* Changement de statut : un petit point sur le rail, texte discret. */
    .jalon--statut { padding-bottom: var(--espace-3); }
    .jalon--statut .jalon__noeud { width: 10px; height: 10px; margin: 6px auto 0; background: var(--couleur-bordure-forte); }
    .jalon--statut .jalon__contenu { padding-top: 0; }
    .jalon--statut .jalon__titre { font-size: var(--texte-sm); font-weight: var(--graisse-normale, 400); color: var(--couleur-texte-secondaire); }
    .jalon--vide .jalon__noeud { width: 10px; height: 10px; margin: 6px auto 0; background: var(--couleur-bordure); }

    /* Familles : mêmes teintes que les statuts de candidature, pour un vocabulaire visuel commun. */
    [data-famille='envoi'] { --fond: var(--statut-postulee-fond); --texte: var(--statut-postulee-texte); --point: var(--statut-postulee-point); }
    [data-famille='echange'] { --fond: var(--statut-acceptee-fond); --texte: var(--statut-acceptee-texte); --point: var(--statut-acceptee-point); }
    [data-famille='entretien'] { --fond: var(--statut-entrevue-fond); --texte: var(--statut-entrevue-texte); --point: var(--statut-entrevue-point); }
    [data-famille='offre'] { --fond: var(--statut-offre-fond); --texte: var(--statut-offre-texte); --point: var(--statut-offre-point); }
    [data-famille='refus'] { --fond: var(--statut-refusee-fond); --texte: var(--statut-refusee-texte); --point: var(--statut-refusee-point); }
    [data-famille='note'], [data-famille='statut'] { --fond: var(--statut-brouillon-fond); --texte: var(--statut-brouillon-texte); --point: var(--statut-brouillon-point); }

    /* Les moments forts ressortent : jalon plus grand pour un entretien ou une offre. */
    .jalon[data-famille='entretien'] .jalon__noeud, .jalon[data-famille='offre'] .jalon__noeud {
      box-shadow: 0 0 0 4px var(--fond-fil), 0 0 0 6px var(--point);
    }

    @media (max-width: 560px) {
      :host { --colonne-date: 3.5rem; --ecart: var(--espace-2); }
      .ajout__details, .prochaine__edition { grid-template-columns: 1fr; }
      .ajout__bouton { justify-self: start; }
    }
    @media (prefers-reduced-motion: no-preference) {
      .jalon--nouveau .jalon__noeud { animation: apparition 420ms var(--courbe-standard, ease-out); }
    }
    @keyframes apparition { from { transform: scale(0.4); opacity: 0; } to { transform: scale(1); opacity: 1; } }
  `,
})
export class ChronologieRadar {
  /** Favori dont on affiche le parcours ; un nouveau favori réinitialise l'état local. */
  readonly favori = input.required<EntrepriseRadar>();
  /** Statut et chronologie à jour, après chaque action. */
  readonly change = output<ChangementChronologie>();
  /** Vrai pendant un enregistrement : la fiche attend avant d'enregistrer ou de se fermer. */
  readonly occupe = output<boolean>();

  private readonly service = inject(ServiceRadar);
  private readonly confirmation = inject(ServiceConfirmation);
  private readonly destroyRef = inject(DestroyRef);
  private readonly hote = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injecteur = inject(Injector);

  /** Étapes proposées dans les pastilles, dans l'ordre de l'énumération. */
  protected readonly etapes = ETAPES_RADAR;
  /** Date du jour (heure locale) : borne haute d'une étape faite, borne basse de la prochaine étape. */
  protected readonly aujourdhui = versDateIso(new Date());

  /** État local : repart du favori quand il change, puis suit les réponses de l'API. */
  private readonly courant = linkedSignal<ChangementChronologie>(() => ({
    evenements: this.favori().evenements ?? [],
    statut: this.favori().statut,
    prochaineAction: this.favori().prochaineAction ?? null,
    prochaineActionLe: this.favori().prochaineActionLe ?? null,
  }));
  /** Parcours regroupé par jour, du plus récent au plus ancien. */
  protected readonly jours = computed(() => grouperParJour(this.courant().evenements));
  /** Prochaine étape prévue (« Relancer Julie »), null s'il n'y en a pas. */
  protected readonly prochaineAction = computed(() => this.courant().prochaineAction);
  /** Date de la prochaine étape, si elle en a une. */
  protected readonly prochaineLe = computed(() => this.courant().prochaineActionLe);
  /** Échéance de la prochaine étape (« demain », « en retard de 2 jours »). */
  protected readonly delai = computed(() => echeance(this.prochaineLe()));

  /** Type d'étape choisi dans les pastilles. */
  protected readonly etape = signal<EtapeRadar | null>(null);
  /** Détail saisi pour l'étape ; obligatoire pour une note. */
  protected readonly detail = signal('');
  /** Jour où l'étape a eu lieu, pour noter après coup un appel de la semaine passée. */
  protected readonly jour = signal<DateIso>(this.aujourdhui);
  /** Ajout d'étape en cours : le fieldset est désactivé le temps de la requête. */
  protected readonly ajoutEnCours = signal(false);
  /**
   * Date choisie dans le futur. L'API refuse une étape faite datée plus tard qu'aujourd'hui : ce qui est à
   * venir se note comme prochaine étape.
   */
  protected readonly dateFuture = computed(() => this.jour() > this.aujourdhui);
  /** Conditions pour ajouter : un type choisi, une date passée ou du jour, et un texte si c'est une note. */
  protected readonly peutAjouter = computed(
    () =>
      !this.ajoutEnCours() &&
      !this.dateFuture() &&
      this.etape() !== null &&
      (this.etape() !== 'Note' || this.detail().trim().length > 0),
  );

  /** Suite proposée après l'ajout d'une étape, seulement quand aucune prochaine étape n'est déjà prévue. */
  protected readonly suggestion = signal<Suggestion | null>(null);
  /** Formulaire de la prochaine étape ouvert. */
  protected readonly edition = signal(false);
  /** Action saisie dans le formulaire de la prochaine étape. */
  protected readonly actionSaisie = signal('');
  /** Date saisie pour la prochaine étape (facultative). */
  protected readonly dateSaisie = signal('');
  /** Enregistrement de la prochaine étape en cours. */
  protected readonly prevision = signal(false);
  /** Identifiant de l'étape en train d'être retirée, pour désactiver son seul bouton. */
  protected readonly retraitEnCours = signal<string | null>(null);
  /** Dernière erreur d'API, affichée dans la chronologie (les requêtes sont silencieuses). */
  protected readonly erreur = signal<string | null>(null);
  /** Texte de la région vivante lue par les lecteurs d'écran après chaque action. */
  protected readonly annonce = signal('');
  /** Dernière étape ajoutée : son jalon apparaît avec une courte animation (sauf mouvement réduit). */
  protected readonly dernierAjout = signal<string | null>(null);

  constructor() {
    // La fiche est prévenue de toute requête en cours : elle ne doit pas se fermer avant la réponse.
    effect(() => this.occupe.emit(this.ajoutEnCours() || this.prevision() || this.retraitEnCours() !== null));
  }

  /** Définition d'affichage d'un type d'étape (libellé, icône, famille). */
  protected definition(etape: EtapeRadar) {
    return ETAPES[etape];
  }

  /** Famille de couleur du jalon, déduite du type d'étape. */
  protected famille(e: EvenementRadar): string {
    return ETAPES[e.etape].famille;
  }

  /** Icône Lucide du jalon, selon le type d'étape. */
  protected icone(e: EvenementRadar) {
    return ETAPES[e.etape].icone;
  }

  /** Titre du jalon ; pour un changement de statut, le nouveau statut. */
  protected titre(e: EvenementRadar): string {
    return titreEtape(e);
  }

  /** « 2 déc. » à partir d'une date ISO, lue en heure locale pour ne pas glisser à la veille. */
  protected dateCourteIso(iso: DateIso): string {
    const [a, m, j] = iso.split('-').map(Number);
    return dateCourte(new Date(a, m - 1, j));
  }

  /**
   * Entrée dans la chronologie : ajoute l'étape (pastille, détail, date) ou enregistre la prochaine étape (ses deux
   * champs), sans jamais soumettre le formulaire de la fiche.
   */
  protected entree(evenement: Event): void {
    const cible = evenement.target;
    if (!(cible instanceof HTMLInputElement)) return;
    evenement.preventDefault();
    if (cible.id.startsWith('chronologie-prochaine')) {
      this.prevoir(this.actionSaisie(), this.dateSaisie() || null);
    } else {
      this.ajouter();
    }
  }

  /** Date vidée : retour à aujourd'hui, réaffiché même si la valeur ne change pas. */
  protected changerJour(champ: HTMLInputElement): void {
    const valeur = champ.value || this.aujourdhui;
    champ.value = valeur;
    this.jour.set(valeur);
  }

  /** Écarte la suggestion et rend le focus au bloc de la prochaine étape, qui remplace le bouton disparu. */
  protected ignorerSuggestion(): void {
    this.suggestion.set(null);
    this.focaliser('#chronologie-prochaine');
  }

  /** Sélectionne un type d'étape et efface l'erreur précédente, devenue sans objet. */
  protected choisir(etape: EtapeRadar): void {
    this.etape.set(etape);
    this.erreur.set(null);
  }

  /**
   * Ajoute l'étape choisie à sa date. L'API peut faire avancer le statut en même temps (un CV envoyé fait
   * passer « À contacter » à « Candidature envoyée ») : la liste renvoyée remplace donc la liste locale.
   */
  protected ajouter(): void {
    const etape = this.etape();
    if (!etape || !this.peutAjouter()) return;
    const detail = this.detail().trim();
    this.ajoutEnCours.set(true);
    this.erreur.set(null);
    this.service
      .noterEtape(
        this.favori().id,
        { etape, description: detail || null, survenuLeUtc: dateEtape(this.jour()) },
        { silencieux: true },
      )
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (favori) => {
          this.ajoutEnCours.set(false);
          const statutAvant = this.courant().statut;
          // La nouvelle étape est celle que la liste d'avant ne contenait pas ; c'est elle qui sera animée.
          const connus = new Set(this.courant().evenements.map((x) => x.id));
          this.dernierAjout.set((favori.evenements ?? []).find((x) => !connus.has(x.id) && x.etape === etape)?.id ?? null);
          this.publier({ ...this.courant(), evenements: favori.evenements ?? [], statut: favori.statut });
          this.etape.set(null);
          this.detail.set('');
          this.jour.set(this.aujourdhui);
          if (!this.courant().prochaineAction) {
            this.suggestion.set(suggestionApres(etape, this.favori().contactNom));
          }
          const suivi = favori.statut !== statutAvant ? ' Le statut a suivi.' : '';
          this.annoncer(`Étape « ${ETAPES[etape].libelle} » ajoutée.${suivi}`);
          this.focaliser('.pastilles input');
        },
        error: (e: unknown) => {
          this.ajoutEnCours.set(false);
          this.erreur.set(e instanceof HttpErrorResponse ? messageErreur(e) : 'L’étape n’a pas pu être ajoutée.');
          // Le bouton était désactivé pendant l'envoi : le focus revient dessus plutôt que de se perdre.
          this.focaliser('.ajout__bouton');
        },
      });
  }

  /**
   * Retire une étape après confirmation.
   * @param date date affichée du jalon, reprise dans le message de confirmation.
   */
  protected retirer(e: EvenementRadar, date: string): void {
    this.confirmation
      .confirmer({
        titre: 'Retirer cette étape ?',
        message: `« ${titreEtape(e)} » du ${date} sera retirée du parcours.`,
        libelleConfirmer: 'Retirer',
        danger: true,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((ok) => {
        if (!ok) return;
        this.retraitEnCours.set(e.id);
        this.service
          .retirerEtape(this.favori().id, e.id, { silencieux: true })
          .pipe(takeUntilDestroyed(this.destroyRef))
          .subscribe({
            next: () => {
              this.retraitEnCours.set(null);
              this.publier({ ...this.courant(), evenements: this.courant().evenements.filter((x) => x.id !== e.id) });
              this.annoncer('Étape retirée.');
              this.focaliser('#chronologie-prochaine');
            },
            error: (err: unknown) => {
              this.retraitEnCours.set(null);
              this.erreur.set(err instanceof HttpErrorResponse ? messageErreur(err) : 'L’étape n’a pas pu être retirée.');
            },
          });
      });
  }

  /** Ouvre le formulaire de la prochaine étape, prérempli avec celle qui est prévue. */
  protected modifier(): void {
    this.actionSaisie.set(this.prochaineAction() ?? '');
    this.dateSaisie.set(this.prochaineLe() ?? '');
    this.edition.set(true);
    this.focaliser('#chronologie-prochaine-action');
  }

  /** Ferme le formulaire sans rien enregistrer. */
  protected annulerEdition(): void {
    this.edition.set(false);
    this.focaliser('#chronologie-prochaine');
  }

  /** Enregistre la prochaine étape (action vide : effacée, par exemple après « C'est fait »). */
  protected prevoir(action: string | null, le: DateIso | null): void {
    const texte = action?.trim() || null;
    // Sans action, une date seule n'a pas de sens : elle est effacée avec l'action.
    const date = texte ? le : null;
    this.prevision.set(true);
    this.erreur.set(null);
    this.service
      .prevoirProchaineEtape(this.favori().id, { action: texte, le: date }, { silencieux: true })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.prevision.set(false);
          this.edition.set(false);
          this.suggestion.set(null);
          this.publier({ ...this.courant(), prochaineAction: texte, prochaineActionLe: date });
          this.annoncer(texte ? `Prochaine étape prévue : ${texte}.` : 'Prochaine étape effacée.');
          this.focaliser('#chronologie-prochaine');
        },
        error: (e: unknown) => {
          this.prevision.set(false);
          this.erreur.set(e instanceof HttpErrorResponse ? messageErreur(e) : 'La prochaine étape n’a pas pu être enregistrée.');
        },
      });
  }

  /** Met à jour l'état local et prévient la fiche, qui garde ainsi le même statut et le même parcours. */
  private publier(etat: ChangementChronologie): void {
    this.courant.set(etat);
    this.change.emit(etat);
  }

  /** Vide puis remplit la région vivante : le même message, répété, est quand même lu. */
  private annoncer(message: string): void {
    this.annonce.set('');
    afterNextRender(() => this.annonce.set(message), { injector: this.injecteur });
  }

  /** Place le focus après le prochain rendu, une fois l'élément présent dans le DOM. */
  private focaliser(selecteur: string): void {
    afterNextRender(() => this.hote.nativeElement.querySelector<HTMLElement>(selecteur)?.focus(), { injector: this.injecteur });
  }
}
