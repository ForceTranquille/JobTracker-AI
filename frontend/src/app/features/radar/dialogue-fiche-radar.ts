import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, DestroyRef, ElementRef, Injector, afterNextRender, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';

import { messageErreur } from '../../core/http/message-erreur';
import { CourrielSpontane, DateIso, EntrepriseRadar, EvenementRadar } from '../../core/models/api.models';
import { StatutRadar } from '../../core/models/enums';
import { ServiceRadar } from '../../core/services/radar.service';
import { LIBELLES_STATUT_RADAR } from '../../shared/libelles';
import { Bouton } from '../../shared/ui/bouton';
import { Icone } from '../../shared/ui/icone';
import { ServiceConfirmation } from '../../shared/ui/service-confirmation';
import { ChangementChronologie, ChronologieRadar } from './chronologie-radar';
import { lienCarrieres, lienPageLinkedIn, lienRecruteur, lienRh } from './liens-radar';

/** Statuts d'une démarche active, dans l'ordre du parcours ; « Pas pour moi » est à part. */
const PARCOURS: readonly StatutRadar[] = ['AContacter', 'Contactee', 'CandidatureEnvoyee', 'EnDiscussion'];

/**
 * Résultat de la fiche : favori enregistré, chronologie complétée sans enregistrer la fiche (« actualise »),
 * retiré du radar, ou rien (fermée sans changement).
 */
export type ResultatFiche =
  | { action: 'enregistre'; favori: EntrepriseRadar }
  | { action: 'actualise'; favori: EntrepriseRadar }
  | { action: 'retire'; id: string };

/**
 * Adresse web complète (http ou https), sans espace : même règle pour le profil LinkedIn et la page carrières.
 */
const URL_HTTP = /^https?:\/\/\S+$/i;

/** Au-delà, certaines messageries tronquent ou refusent un lien mailto: : le corps est alors à copier. */
export const LONGUEUR_MAX_MAILTO = 1800;

/** Valeur nettoyée, ou null si vide. */
function ouNull(valeur: string): string | null {
  const v = valeur.trim();
  return v.length > 0 ? v : null;
}

/**
 * Fiche d'une entreprise sous le radar : statut de la démarche, page carrières, contact noté à la main (trouvé
 * avec la recherche LinkedIn) et notes. Les erreurs de l'API s'affichent dans la fiche.
 */
@Component({
  selector: 'app-dialogue-fiche-radar',
  imports: [Bouton, ChronologieRadar, Icone, ReactiveFormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <form [formGroup]="formulaire" (ngSubmit)="enregistrer()" novalidate>
      <div class="dialogue__entete">
        <div>
          <h2 id="titre-fiche-radar">{{ favori.nom }}</h2>
          <p>Votre démarche auprès de cette entreprise.</p>
        </div>
      </div>

      <div class="dialogue__corps">
        <fieldset class="parcours" [class.parcours--ecartee]="statutChoisi() === 'PasPourMoi'">
          <legend class="champ__libelle">Statut</legend>
          <div class="parcours__etapes">
            @for (s of parcours; track s; let i = $index) {
              <label class="parcours__etape" [class.parcours__etape--atteinte]="i <= rangChoisi()">
                <input type="radio" formControlName="statut" [value]="s" [attr.value]="s" />
                <span class="parcours__libelle">{{ libelles[s] }}</span>
              </label>
            }
          </div>
          <label class="parcours__ecarter">
            <input type="radio" formControlName="statut" value="PasPourMoi" />
            <span>Pas pour moi</span>
          </label>
        </fieldset>

        <section class="bloc bloc--parcours" aria-labelledby="fiche-titre-chronologie">
          <h3 id="fiche-titre-chronologie">Parcours</h3>
          <app-chronologie-radar [favori]="favori" (change)="chronologieChangee($event)" (occupe)="chronologieOccupee.set($event)" />
        </section>

        <fieldset class="groupe">
          <legend>Contact</legend>
          <p class="aide">
            Trouvez la bonne personne sur LinkedIn :
            <a [href]="recruteur" target="_blank" rel="noopener noreferrer">recruteurs<span class="cdk-visually-hidden"> (ouvre un nouvel onglet)</span></a>,
            <a [href]="rh" target="_blank" rel="noopener noreferrer">ressources humaines<span class="cdk-visually-hidden"> (ouvre un nouvel onglet)</span></a>
            ou <a [href]="pageLinkedIn" target="_blank" rel="noopener noreferrer">page de l’entreprise<span class="cdk-visually-hidden"> (ouvre un nouvel onglet)</span></a>,
            puis notez-la ici.
          </p>
          <div class="grille">
            <div class="champ">
              <label class="champ__libelle" for="fiche-contact-nom">Nom <span class="champ__facultatif">facultatif</span></label>
              <input id="fiche-contact-nom" class="saisie" type="text" formControlName="contactNom" autocomplete="off" />
            </div>
            <div class="champ">
              <label class="champ__libelle" for="fiche-contact-poste">Poste <span class="champ__facultatif">facultatif</span></label>
              <input id="fiche-contact-poste" class="saisie" type="text" formControlName="contactPoste"
                placeholder="Recruteuse TI" autocomplete="off" />
            </div>
            <div class="champ">
              <label class="champ__libelle" for="fiche-contact-courriel">Courriel <span class="champ__facultatif">facultatif</span></label>
              <input id="fiche-contact-courriel" class="saisie" type="email" formControlName="contactCourriel" autocomplete="off"
                [attr.aria-invalid]="invalide('contactCourriel') ? 'true' : null"
                [attr.aria-describedby]="invalide('contactCourriel') ? 'fiche-courriel-erreur' : null" />
              @if (invalide('contactCourriel')) {
                <p class="champ__erreur" id="fiche-courriel-erreur"><app-icone nom="alerte" />Adresse courriel invalide.</p>
              }
            </div>
            <div class="champ">
              <label class="champ__libelle" for="fiche-contact-linkedin">Profil LinkedIn <span class="champ__facultatif">facultatif</span></label>
              <input id="fiche-contact-linkedin" class="saisie" type="url" formControlName="contactLinkedIn"
                placeholder="https://www.linkedin.com/in/…" autocomplete="off"
                [attr.aria-invalid]="invalide('contactLinkedIn') ? 'true' : null"
                [attr.aria-describedby]="invalide('contactLinkedIn') ? 'fiche-linkedin-erreur' : null" />
              @if (invalide('contactLinkedIn')) {
                <p class="champ__erreur" id="fiche-linkedin-erreur"><app-icone nom="alerte" />Collez l’adresse complète (https://…).</p>
              } @else if (profilValide()) {
                <p class="champ__aide">
                  <a [href]="formulaire.controls.contactLinkedIn.value" target="_blank" rel="noopener noreferrer">Ouvrir le profil<span class="cdk-visually-hidden"> (ouvre un nouvel onglet)</span></a>
                </p>
              }
            </div>
          </div>
        </fieldset>

        <div class="champ">
          <label class="champ__libelle" for="fiche-carrieres">Page carrières <span class="champ__facultatif">facultatif</span></label>
          <input id="fiche-carrieres" class="saisie" type="url" formControlName="siteCarrieres"
            placeholder="https://…/carrieres" autocomplete="off"
            [attr.aria-invalid]="invalide('siteCarrieres') ? 'true' : null"
            [attr.aria-describedby]="invalide('siteCarrieres') ? 'fiche-carrieres-erreur' : 'fiche-carrieres-aide'" />
          @if (invalide('siteCarrieres')) {
            <p class="champ__erreur" id="fiche-carrieres-erreur"><app-icone nom="alerte" />Collez l’adresse complète (https://…).</p>
          } @else {
            <p class="champ__aide" id="fiche-carrieres-aide">
              Pas encore notée ? <a [href]="carrieres()" target="_blank" rel="noopener noreferrer">Chercher la page carrières<span class="cdk-visually-hidden"> (ouvre un nouvel onglet)</span></a>.
            </p>
          }
        </div>

        <div class="champ">
          <label class="champ__libelle" for="fiche-notes">Notes <span class="champ__facultatif">facultatif</span></label>
          <textarea id="fiche-notes" class="saisie" rows="4" formControlName="notes"
            placeholder="Appelée le 2 décembre, relancer dans une semaine…"></textarea>
        </div>

        <section class="bloc" aria-labelledby="fiche-titre-courriel">
          <h3 id="fiche-titre-courriel">Candidature spontanée</h3>
          @if (courriel(); as c) {
            <div class="courriel" id="fiche-courriel" tabindex="-1" role="region" aria-label="Courriel rédigé">
              <p class="courriel__objet"><span class="neutre">Objet :</span> {{ c.objet }}</p>
              <p class="courriel__corps">{{ c.corps }}</p>
            </div>
            <div class="rangee">
              <button appBouton taille="sm" icone="copier" type="button" (click)="copierCourriel(c)">Copier</button>
              <a appBouton taille="sm" variante="secondaire" icone="lienExterne" [href]="lienMail(c)">
                Ouvrir dans ma messagerie
              </a>
            </div>
            <p class="aide">Une fois envoyé, ajoutez « Courriel » au parcours : une relance vous sera proposée.</p>
            @if (corpsTropLong(c)) {
              <p class="aide">Le courriel est long : votre messagerie s’ouvrira avec l’objet seulement. Copiez le texte puis collez-le.</p>
            }
          } @else {
            <p class="aide">L’IA rédige un court courriel à partir de votre profil{{ favori.contactNom ? ', adressé à ' + favori.contactNom : '' }}.</p>
            <button appBouton taille="sm" icone="analyser" type="button" [chargement]="redaction()" [disabled]="redaction()" (click)="rediger()">
              {{ redaction() ? 'Rédaction…' : 'Rédiger un courriel' }}
            </button>
          }
        </section>

        @if (erreur(); as m) {
          <p class="champ__erreur" role="alert"><app-icone nom="alerte" />{{ m }}</p>
        }
        <p class="cdk-visually-hidden" id="fiche-annonce" aria-live="polite">{{ annonce() }}</p>
      </div>

      <div class="dialogue__pied pied">
        <button appBouton variante="fantome" icone="supprimer" type="button" class="retirer" [disabled]="envoi()" (click)="retirer()">
          Retirer du radar
        </button>
        <button appBouton type="button" (click)="fermer()">Annuler</button>
        <button appBouton variante="primaire" type="submit" [chargement]="envoi()" [disabled]="envoi() || chronologieOccupee()">Enregistrer</button>
      </div>
    </form>
  `,
  styles: `
    /* La fiche ne dépasse pas l'écran : le corps défile, l'en-tête et les boutons restent visibles. */
    :host { display: flex; flex-direction: column; min-height: 0; max-height: calc(100vh - 48px); max-height: calc(100dvh - 48px); }
    form { display: flex; flex-direction: column; min-height: 0; }
    .courriel:focus { outline: none; }
    .courriel:focus-visible { outline: 2px solid var(--couleur-focus); outline-offset: 2px; }
    .dialogue__entete p { margin-top: var(--espace-1); color: var(--couleur-texte-secondaire); }
    .dialogue__corps { display: flex; flex-direction: column; gap: var(--espace-4); }
    .groupe { margin: 0; padding: 0; border: 0; display: flex; flex-direction: column; gap: var(--espace-3); }
    .groupe legend { padding: 0; font-weight: var(--graisse-demi); }
    .aide { font-size: var(--texte-sm); color: var(--couleur-texte-secondaire); }
    .grille { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: var(--espace-3); }
    .pied .retirer { margin-right: auto; }
    .bloc { display: flex; flex-direction: column; gap: var(--espace-2); padding-top: var(--espace-3); border-top: 1px solid var(--couleur-bordure-discrete); }
    .bloc h3 { font-size: var(--texte-base); font-weight: var(--graisse-demi); }
    .rangee { display: flex; flex-wrap: wrap; align-items: center; gap: var(--espace-2); }
    .rangee--saisie { flex-wrap: nowrap; }
    .rangee--saisie input { flex: 1; min-width: 0; }
    .neutre { color: var(--couleur-texte-secondaire); }
    .courriel { padding: var(--espace-3); border: 1px solid var(--couleur-bordure-discrete); border-radius: var(--rayon-md); background: var(--couleur-surface-creuse); }
    .courriel__objet { font-weight: var(--graisse-moyenne); margin-bottom: var(--espace-2); }
    .courriel__corps { white-space: pre-line; font-size: var(--texte-sm); }
    .bloc > button { align-self: flex-start; }
    .bloc--parcours { gap: var(--espace-3); }

    /* Statut : le parcours en quatre segments qui se remplissent ; « Pas pour moi » à part. */
    .parcours { margin: 0; padding: 0; border: 0; min-width: 0; display: flex; flex-wrap: wrap; align-items: flex-end; gap: var(--espace-2) var(--espace-4); }
    .parcours legend { padding: 0; margin-bottom: var(--espace-1-5); }
    .parcours__etapes { flex: 1 1 22rem; display: grid; grid-template-columns: repeat(4, minmax(0, 1fr)); gap: var(--espace-1); }
    .parcours__etape {
      position: relative; display: flex; flex-direction: column; gap: var(--espace-1-5); padding-top: 4px; cursor: pointer;
      font-size: var(--texte-sm); color: var(--couleur-texte-secondaire);
    }
    .parcours__etape::before { content: ''; height: 6px; border-radius: var(--rayon-plein); background: var(--couleur-surface-active); }
    .parcours__etape--atteinte::before { background: var(--couleur-accent); }
    .parcours__etape--atteinte { color: var(--couleur-texte); }
    .parcours__etape:has(input:checked) .parcours__libelle { font-weight: var(--graisse-demi); }
    .parcours input { position: absolute; inset: 0; margin: 0; opacity: 0; cursor: pointer; }
    .parcours__etape:has(input:focus-visible), .parcours__ecarter:has(input:focus-visible) { outline: 2px solid var(--couleur-focus); outline-offset: 3px; border-radius: var(--rayon-sm, 4px); }
    .parcours__libelle { line-height: 1.25; }
    .parcours__ecarter {
      position: relative; display: inline-flex; align-items: center; min-height: 32px; padding: 0 var(--espace-3);
      border: 1px solid var(--couleur-bordure); border-radius: var(--rayon-plein); font-size: var(--texte-sm); cursor: pointer;
    }
    .parcours__ecarter:has(input:checked) { background: var(--statut-abandonnee-fond); color: var(--statut-abandonnee-texte); border-color: var(--couleur-bordure-forte); font-weight: var(--graisse-demi); }
    .parcours--ecartee .parcours__etape--atteinte::before { background: var(--couleur-bordure-forte); }
    @media (max-width: 560px) { .grille { grid-template-columns: 1fr; } }
  `,
})
export class DialogueFicheRadar {
  /** Favori ouvert, tel que la page le connaissait à l'ouverture. */
  protected readonly favori = inject<EntrepriseRadar>(DIALOG_DATA);
  /** Référence de la boîte de dialogue, fermée avec le résultat de la fiche. */
  protected readonly reference = inject<DialogRef<ResultatFiche>>(DialogRef);
  private readonly service = inject(ServiceRadar);
  private readonly confirmation = inject(ServiceConfirmation);
  private readonly destroyRef = inject(DestroyRef);
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly hote = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injecteur = inject(Injector);

  /** Statuts du parcours, affichés en segments qui se remplissent. */
  protected readonly parcours = PARCOURS;
  /** Libellés des statuts, exposés au gabarit. */
  protected readonly libelles = LIBELLES_STATUT_RADAR;
  /** Recherche LinkedIn des recruteurs, pour trouver un contact à noter. */
  protected readonly recruteur = lienRecruteur(this.favori.nom);
  /** Recherche LinkedIn de la direction RH. */
  protected readonly rh = lienRh(this.favori.nom);
  /** Recherche de la page entreprise sur LinkedIn. */
  protected readonly pageLinkedIn = lienPageLinkedIn(this.favori.nom);
  /** Enregistrement ou retrait en cours : Échap et le clic à côté sont alors ignorés. */
  protected readonly envoi = signal(false);
  /** Message d'erreur affiché dans la fiche (les requêtes sont silencieuses). */
  protected readonly erreur = signal<string | null>(null);
  /** Formulaire déjà soumis : les erreurs s'affichent même sur les champs pas encore visités. */
  protected readonly soumis = signal(false);
  /** Courriel de candidature spontanée rédigé par l'IA, une fois reçu. */
  protected readonly courriel = signal<CourrielSpontane | null>(null);
  /** Rédaction du courriel en cours. */
  protected readonly redaction = signal(false);
  /** Message lu par les lecteurs d'écran après une action (« Courriel rédigé »). */
  protected readonly annonce = signal('');
  /** Ce que la timeline a enregistré (étapes, statut suivi, prochaine étape) ; null tant qu'elle n'a rien changé. */
  private readonly chronologie = signal<ChangementChronologie | null>(null);
  /**
   * Vrai pendant un enregistrement de la timeline : « Enregistrer » attend sa réponse (sinon l'ancien statut
   * pourrait annuler celui que l'étape vient de faire avancer). Fermer reste possible.
   */
  protected readonly chronologieOccupee = signal(false);
  /** Statut tel qu'enregistré dans l'API (la timeline peut le faire avancer). */
  private statutEnregistre: StatutRadar = this.favori.statut;

  /** Champs de la fiche ; les longueurs maximales reprennent celles de l'API pour refuser tôt. */
  protected readonly formulaire = this.fb.group({
    statut: this.fb.control<StatutRadar>(this.favori.statut),
    contactNom: [this.favori.contactNom ?? '', Validators.maxLength(200)],
    contactPoste: [this.favori.contactPoste ?? '', Validators.maxLength(200)],
    contactCourriel: [this.favori.contactCourriel ?? '', [Validators.email, Validators.maxLength(320)]],
    contactLinkedIn: [this.favori.contactLinkedIn ?? '', [Validators.pattern(URL_HTTP), Validators.maxLength(2000)]],
    siteCarrieres: [this.favori.siteCarrieres ?? '', [Validators.pattern(URL_HTTP), Validators.maxLength(2000)]],
    notes: [this.favori.notes ?? '', Validators.maxLength(4000)],
  });

  /** Statut sélectionné, en signal pour colorer le parcours sans attendre l'enregistrement. */
  protected readonly statutChoisi = toSignal(this.formulaire.controls.statut.valueChanges, { initialValue: this.favori.statut });
  /**
   * Nombre de segments remplis moins un ; « Pas pour moi » remplit tout le parcours, qui passe en ton atténué.
   */
  protected readonly rangChoisi = computed(() => {
    const statut = this.statutChoisi();
    return statut === 'PasPourMoi' ? PARCOURS.length - 1 : PARCOURS.indexOf(statut);
  });

  constructor() {
    // La fiche s'ouvre avec disableClose : Échap et le clic à côté passent par fermer(), comme « Annuler ».
    this.reference.keydownEvents.pipe(takeUntilDestroyed()).subscribe((evenement) => {
      if (evenement.key === 'Escape' && !this.envoi()) {
        evenement.preventDefault();
        this.fermer();
      }
    });
    this.reference.backdropClick.pipe(takeUntilDestroyed()).subscribe(() => {
      if (!this.envoi()) this.fermer();
    });
  }

  /** Annuler : la fiche n'est pas enregistrée, mais ce que la timeline a enregistré est transmis à la page. */
  protected fermer(): void {
    const c = this.chronologie();
    this.reference.close(c ? { action: 'actualise', favori: { ...this.favori, ...c } } : undefined);
  }

  /**
   * La timeline a enregistré quelque chose. Si le statut a suivi (CV envoyé → « Candidature envoyée ») et que
   * l'utilisateur n'avait pas déjà choisi un autre statut, le parcours affiché suit aussi.
   */
  protected chronologieChangee(c: ChangementChronologie): void {
    const statutControle = this.formulaire.controls.statut;
    if (c.statut !== this.statutEnregistre && statutControle.value === this.statutEnregistre) {
      statutControle.setValue(c.statut);
    }
    this.statutEnregistre = c.statut;
    this.chronologie.set(c);
  }

  /** Demande à l'API un courriel de candidature spontanée, adressé au contact noté s'il y en a un. */
  protected rediger(): void {
    this.redaction.set(true);
    this.erreur.set(null);
    this.service
      .redigerCourriel(this.favori.id, { silencieux: true })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (courriel) => {
          this.redaction.set(false);
          this.courriel.set(courriel);
          this.annoncer('Courriel rédigé.');
          // Le bouton « Rédiger » disparaît : le focus va au courriel.
          this.focaliser('#fiche-courriel');
        },
        error: (e: unknown) => {
          this.redaction.set(false);
          this.erreur.set(e instanceof HttpErrorResponse ? messageErreur(e) : 'Le courriel n’a pas pu être rédigé.');
        },
      });
  }

  /** Vide puis remplit la région vivante : le même message, répété, est quand même lu. */
  private annoncer(message: string): void {
    this.annonce.set('');
    afterNextRender(() => this.annonce.set(message), { injector: this.injecteur });
  }

  /** Place le focus après le prochain rendu, une fois l'élément visé affiché. */
  private focaliser(selecteur: string): void {
    afterNextRender(() => this.hote.nativeElement.querySelector<HTMLElement>(selecteur)?.focus(), { injector: this.injecteur });
  }

  /** Lien mailto: vers le contact (s'il a un courriel), avec l'objet et, s'il n'est pas trop long, le corps. */
  protected lienMail(c: CourrielSpontane): string {
    const debut = this.debutMail(c);
    return this.corpsTropLong(c) ? debut : `${debut}&body=${encodeURIComponent(c.corps)}`;
  }

  /** Vrai si le lien complet dépasserait LONGUEUR_MAX_MAILTO ; le 6 compte « &body= ». */
  protected corpsTropLong(c: CourrielSpontane): boolean {
    return this.debutMail(c).length + encodeURIComponent(c.corps).length + 6 > LONGUEUR_MAX_MAILTO;
  }

  /** Début du lien mailto: : destinataire et objet encodés. */
  private debutMail(c: CourrielSpontane): string {
    // « @ » reste lisible : certaines messageries ne décodent pas %40 dans l'adresse.
    const destinataire = c.destinataire ? encodeURIComponent(c.destinataire).replace(/%40/g, '@') : '';
    return `mailto:${destinataire}?subject=${encodeURIComponent(c.objet)}`;
  }

  /** Copie objet et corps dans le presse-papiers ; si le navigateur refuse, on invite à copier à la main. */
  protected async copierCourriel(c: CourrielSpontane): Promise<void> {
    try {
      await navigator.clipboard.writeText(`Objet : ${c.objet}\n\n${c.corps}`);
      this.erreur.set(null);
    } catch {
      this.erreur.set('Copie impossible : sélectionnez le texte et copiez-le manuellement.');
    }
  }

  /** Chronologie affichée après un enregistrement : le changement de statut y apparaît tout de suite. */
  private evenementsApresEnregistrement(statut: StatutRadar): EvenementRadar[] {
    const evenements = this.chronologie()?.evenements ?? this.favori.evenements ?? [];
    if (statut === this.statutEnregistre) return evenements;
    const changement: EvenementRadar = {
      // Identifiant provisoire : la vraie étape sera relue au prochain chargement des favoris.
      id: `local-${Date.now()}`,
      etape: 'ChangementStatut',
      description: `${LIBELLES_STATUT_RADAR[this.statutEnregistre]} → ${LIBELLES_STATUT_RADAR[statut]}`,
      automatique: true,
      survenuLeUtc: new Date().toISOString(),
    };
    return [changement, ...evenements];
  }

  /** Prochaine étape à garder dans la page après un enregistrement de la fiche. */
  private prochaine(): { prochaineAction: string | null; prochaineActionLe: DateIso | null } {
    const c = this.chronologie();
    return c
      ? { prochaineAction: c.prochaineAction, prochaineActionLe: c.prochaineActionLe }
      : { prochaineAction: this.favori.prochaineAction ?? null, prochaineActionLe: this.favori.prochaineActionLe ?? null };
  }

  /** Lien carrières recalculé à partir de la saisie courante, pour vérifier une adresse avant d'enregistrer. */
  protected carrieres(): string {
    return lienCarrieres(this.favori.nom, this.formulaire.controls.siteCarrieres.value);
  }

  /** Vrai si le profil LinkedIn saisi est une adresse http(s) complète (lien affiché). */
  protected profilValide(): boolean {
    const valeur = this.formulaire.controls.contactLinkedIn.value.trim();
    return valeur.length > 0 && URL_HTTP.test(valeur) && this.formulaire.controls.contactLinkedIn.valid;
  }

  /** Vrai si le champ est invalide et que l'erreur doit s'afficher (champ visité ou formulaire soumis). */
  protected invalide(nom: 'contactCourriel' | 'contactLinkedIn' | 'siteCarrieres'): boolean {
    const c = this.formulaire.controls[nom];
    return c.invalid && (c.touched || this.soumis());
  }

  /**
   * Enregistre la fiche et renvoie à la page le favori complet. Refusé tant que la timeline enregistre : son
   * nouveau statut pourrait sinon être écrasé par l'ancien. Ville et secteur ne sont pas modifiables ici.
   */
  protected enregistrer(): void {
    if (this.chronologieOccupee()) return;
    this.soumis.set(true);
    this.erreur.set(null);
    if (this.formulaire.invalid) {
      this.formulaire.markAllAsTouched();
      return;
    }
    const v = this.formulaire.getRawValue();
    const requete = {
      statut: v.statut,
      ville: this.favori.ville,
      secteur: this.favori.secteur,
      siteCarrieres: ouNull(v.siteCarrieres),
      contactNom: ouNull(v.contactNom),
      contactPoste: ouNull(v.contactPoste),
      contactCourriel: ouNull(v.contactCourriel),
      contactLinkedIn: ouNull(v.contactLinkedIn),
      notes: ouNull(v.notes),
    };
    this.envoi.set(true);
    this.service
      .modifierFavori(this.favori.id, requete, { silencieux: true })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () =>
          this.reference.close({
            action: 'enregistre',
            favori: { ...this.favori, ...requete, ...this.prochaine(), evenements: this.evenementsApresEnregistrement(v.statut) },
          }),
        error: (e: unknown) => {
          this.envoi.set(false);
          this.erreur.set(e instanceof HttpErrorResponse ? messageErreur(e) : 'La fiche n’a pas pu être enregistrée.');
        },
      });
  }

  /** Retire l'entreprise du radar après confirmation ; la fiche se ferme sur le résultat « retire ». */
  protected retirer(): void {
    this.confirmation
      .confirmer({
        titre: `Retirer ${this.favori.nom} du radar ?`,
        message: 'Le statut, le contact et les notes de cette fiche seront supprimés.',
        libelleConfirmer: 'Retirer',
        danger: true,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((ok) => {
        if (!ok) return;
        this.envoi.set(true);
        this.erreur.set(null);
        this.service
          .supprimerFavori(this.favori.id, { silencieux: true })
          .pipe(takeUntilDestroyed(this.destroyRef))
          .subscribe({
            next: () => this.reference.close({ action: 'retire', id: this.favori.id }),
            error: (e: unknown) => {
              this.envoi.set(false);
              this.erreur.set(e instanceof HttpErrorResponse ? messageErreur(e) : 'L’entreprise n’a pas pu être retirée.');
            },
          });
      });
  }
}
