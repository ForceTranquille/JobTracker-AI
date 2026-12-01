import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, DestroyRef, ElementRef, Injector, afterNextRender, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';

import { messageErreur } from '../../core/http/message-erreur';
import { CourrielSpontane, EntrepriseRadar, EvenementRadar } from '../../core/models/api.models';
import { StatutRadar } from '../../core/models/enums';
import { ServiceRadar } from '../../core/services/radar.service';
import { dateRelative } from '../../shared/dates';
import { LIBELLES_STATUT_RADAR } from '../../shared/libelles';
import { Bouton } from '../../shared/ui/bouton';
import { Icone } from '../../shared/ui/icone';
import { ServiceConfirmation } from '../../shared/ui/service-confirmation';
import { ORDRE_STATUTS, lienCarrieres, lienPageLinkedIn, lienRecruteur, lienRh } from './liens-radar';

/**
 * Résultat de la fiche : favori enregistré, chronologie complétée sans enregistrer la fiche (« actualise »),
 * retiré du radar, ou rien (fermée sans changement).
 */
export type ResultatFiche =
  | { action: 'enregistre'; favori: EntrepriseRadar }
  | { action: 'actualise'; favori: EntrepriseRadar }
  | { action: 'retire'; id: string };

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
  imports: [Bouton, Icone, ReactiveFormsModule],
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
        <div class="champ">
          <label class="champ__libelle" for="fiche-statut">Statut</label>
          <select id="fiche-statut" class="saisie" formControlName="statut">
            @for (s of statuts; track s) {
              <option [value]="s">{{ libelles[s] }}</option>
            }
          </select>
        </div>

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
            <div class="courriel" id="fiche-courriel" tabindex="-1" aria-label="Courriel rédigé">
              <p class="courriel__objet"><span class="neutre">Objet :</span> {{ c.objet }}</p>
              <p class="courriel__corps">{{ c.corps }}</p>
            </div>
            <div class="rangee">
              <button appBouton taille="sm" icone="copier" type="button" (click)="copierCourriel(c)">Copier</button>
              <a appBouton taille="sm" variante="secondaire" icone="lienExterne" [href]="lienMail(c)">
                Ouvrir dans ma messagerie
              </a>
              <button appBouton taille="sm" variante="fantome" type="button" [disabled]="ajoutDemarche()" (click)="noter('Courriel de candidature spontanée envoyé')">
                Noter « courriel envoyé »
              </button>
            </div>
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

        <section class="bloc" aria-labelledby="fiche-titre-chronologie">
          <h3 id="fiche-titre-chronologie">Chronologie</h3>
          <div class="rangee rangee--saisie">
            <label class="cdk-visually-hidden" for="fiche-demarche">Noter une démarche</label>
            <input id="fiche-demarche" class="saisie" type="text" [value]="nouvelleDemarche()" maxlength="1000"
              placeholder="Appel avec la recruteuse, relance envoyée…" autocomplete="off"
              (input)="nouvelleDemarche.set($any($event.target).value)" (keydown.enter)="$event.preventDefault(); noter(nouvelleDemarche())" />
            <button appBouton taille="sm" icone="ajouter" type="button" [chargement]="ajoutDemarche()"
              [disabled]="ajoutDemarche() || !nouvelleDemarche().trim()" (click)="noter(nouvelleDemarche())">
              Ajouter
            </button>
          </div>
          @if (evenements().length === 0) {
            <p class="aide">Aucune démarche pour l’instant. Les changements de statut s’ajoutent ici automatiquement.</p>
          } @else {
            <ol class="chronologie">
              @for (e of evenements(); track e.id) {
                <li [class.automatique]="e.automatique">
                  <span class="chronologie__quand">{{ quand(e.survenuLeUtc) }}</span>
                  <span>{{ e.description }}</span>
                </li>
              }
            </ol>
          }
        </section>

        @if (erreur(); as m) {
          <p class="champ__erreur" role="alert"><app-icone nom="alerte" />{{ m }}</p>
        }
        <p class="cdk-visually-hidden" aria-live="polite">{{ annonce() }}</p>
      </div>

      <div class="dialogue__pied pied">
        <button appBouton variante="fantome" icone="supprimer" type="button" class="retirer" [disabled]="envoi()" (click)="retirer()">
          Retirer du radar
        </button>
        <button appBouton type="button" (click)="fermer()">Annuler</button>
        <button appBouton variante="primaire" type="submit" [chargement]="envoi()" [disabled]="envoi()">Enregistrer</button>
      </div>
    </form>
  `,
  styles: `
    /* La fiche ne dépasse pas l'écran : le corps défile, l'en-tête et les boutons restent visibles. */
    :host { display: flex; flex-direction: column; min-height: 0; max-height: calc(100vh - 48px); }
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
    .chronologie { display: grid; gap: var(--espace-1-5); margin: 0; padding: 0; list-style: none; font-size: var(--texte-sm); }
    .chronologie li { display: grid; grid-template-columns: 110px 1fr; gap: var(--espace-2); }
    .chronologie li.automatique { color: var(--couleur-texte-secondaire); }
    .chronologie__quand { color: var(--couleur-texte-secondaire); }
    @media (max-width: 560px) { .grille { grid-template-columns: 1fr; } }
  `,
})
export class DialogueFicheRadar {
  protected readonly favori = inject<EntrepriseRadar>(DIALOG_DATA);
  protected readonly reference = inject<DialogRef<ResultatFiche>>(DialogRef);
  private readonly service = inject(ServiceRadar);
  private readonly confirmation = inject(ServiceConfirmation);
  private readonly destroyRef = inject(DestroyRef);
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly hote = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injecteur = inject(Injector);

  protected readonly statuts = ORDRE_STATUTS;
  protected readonly libelles = LIBELLES_STATUT_RADAR;
  protected readonly recruteur = lienRecruteur(this.favori.nom);
  protected readonly rh = lienRh(this.favori.nom);
  protected readonly pageLinkedIn = lienPageLinkedIn(this.favori.nom);
  protected readonly envoi = signal(false);
  protected readonly erreur = signal<string | null>(null);
  protected readonly soumis = signal(false);
  protected readonly evenements = signal<EvenementRadar[]>(this.favori.evenements ?? []);
  protected readonly nouvelleDemarche = signal('');
  protected readonly ajoutDemarche = signal(false);
  protected readonly courriel = signal<CourrielSpontane | null>(null);
  protected readonly redaction = signal(false);
  /** Message lu par les lecteurs d'écran après une action (« Démarche ajoutée »). */
  protected readonly annonce = signal('');
  /** Vrai dès qu'une démarche a été notée : la liste de la page doit suivre, même si la fiche n'est pas enregistrée. */
  private chronologieModifiee = false;

  protected readonly formulaire = this.fb.group({
    statut: this.fb.control<StatutRadar>(this.favori.statut),
    contactNom: [this.favori.contactNom ?? '', Validators.maxLength(200)],
    contactPoste: [this.favori.contactPoste ?? '', Validators.maxLength(200)],
    contactCourriel: [this.favori.contactCourriel ?? '', [Validators.email, Validators.maxLength(320)]],
    contactLinkedIn: [this.favori.contactLinkedIn ?? '', [Validators.pattern(URL_HTTP), Validators.maxLength(2000)]],
    siteCarrieres: [this.favori.siteCarrieres ?? '', [Validators.pattern(URL_HTTP), Validators.maxLength(2000)]],
    notes: [this.favori.notes ?? '', Validators.maxLength(4000)],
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

  /** Annuler : la fiche n'est pas enregistrée, mais la chronologie complétée est transmise à la page. */
  protected fermer(): void {
    this.reference.close(this.chronologieModifiee ? { action: 'actualise', favori: { ...this.favori, evenements: this.evenements() } } : undefined);
  }

  protected quand(date: string): string {
    return dateRelative(date);
  }

  protected noter(description: string): void {
    const texte = description.trim();
    if (!texte || this.ajoutDemarche()) return;
    this.ajoutDemarche.set(true);
    this.erreur.set(null);
    this.service
      .noterDemarche(this.favori.id, texte, { silencieux: true })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (evenement) => {
          this.ajoutDemarche.set(false);
          this.evenements.update((liste) => [evenement, ...liste]);
          this.nouvelleDemarche.set('');
          this.chronologieModifiee = true;
          this.annonce.set('Démarche ajoutée à la chronologie.');
          // Le bouton « Ajouter » se désactive (champ vidé) : le focus revient au champ pour noter la suivante.
          this.focaliser('#fiche-demarche');
        },
        error: (e: unknown) => {
          this.ajoutDemarche.set(false);
          this.erreur.set(e instanceof HttpErrorResponse ? messageErreur(e) : 'La démarche n’a pas pu être notée.');
        },
      });
  }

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
          this.annonce.set('Courriel rédigé.');
          // Le bouton « Rédiger » disparaît : le focus va au courriel.
          this.focaliser('#fiche-courriel');
        },
        error: (e: unknown) => {
          this.redaction.set(false);
          this.erreur.set(e instanceof HttpErrorResponse ? messageErreur(e) : 'Le courriel n’a pas pu être rédigé.');
        },
      });
  }

  private focaliser(selecteur: string): void {
    afterNextRender(() => this.hote.nativeElement.querySelector<HTMLElement>(selecteur)?.focus(), { injector: this.injecteur });
  }

  /** Lien mailto: vers le contact (s'il a un courriel), avec l'objet et, s'il n'est pas trop long, le corps. */
  protected lienMail(c: CourrielSpontane): string {
    const debut = this.debutMail(c);
    return this.corpsTropLong(c) ? debut : `${debut}&body=${encodeURIComponent(c.corps)}`;
  }

  protected corpsTropLong(c: CourrielSpontane): boolean {
    return this.debutMail(c).length + encodeURIComponent(c.corps).length + 6 > LONGUEUR_MAX_MAILTO;
  }

  private debutMail(c: CourrielSpontane): string {
    // « @ » reste lisible : certaines messageries ne décodent pas %40 dans l'adresse.
    const destinataire = c.destinataire ? encodeURIComponent(c.destinataire).replace(/%40/g, '@') : '';
    return `mailto:${destinataire}?subject=${encodeURIComponent(c.objet)}`;
  }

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
    if (statut === this.favori.statut) return this.evenements();
    const changement: EvenementRadar = {
      id: `local-${Date.now()}`,
      description: `Statut : ${LIBELLES_STATUT_RADAR[this.favori.statut]} → ${LIBELLES_STATUT_RADAR[statut]}`,
      automatique: true,
      survenuLeUtc: new Date().toISOString(),
    };
    return [changement, ...this.evenements()];
  }

  protected carrieres(): string {
    return lienCarrieres(this.favori.nom, this.formulaire.controls.siteCarrieres.value);
  }

  /** Vrai si le profil LinkedIn saisi est une adresse http(s) complète (lien affiché). */
  protected profilValide(): boolean {
    const valeur = this.formulaire.controls.contactLinkedIn.value.trim();
    return valeur.length > 0 && URL_HTTP.test(valeur) && this.formulaire.controls.contactLinkedIn.valid;
  }

  protected invalide(nom: 'contactCourriel' | 'contactLinkedIn' | 'siteCarrieres'): boolean {
    const c = this.formulaire.controls[nom];
    return c.invalid && (c.touched || this.soumis());
  }

  protected enregistrer(): void {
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
        next: () => this.reference.close({ action: 'enregistre', favori: { ...this.favori, ...requete, evenements: this.evenementsApresEnregistrement(v.statut) } }),
        error: (e: unknown) => {
          this.envoi.set(false);
          this.erreur.set(e instanceof HttpErrorResponse ? messageErreur(e) : 'La fiche n’a pas pu être enregistrée.');
        },
      });
  }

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
