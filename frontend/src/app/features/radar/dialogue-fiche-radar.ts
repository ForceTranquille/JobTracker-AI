import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';

import { messageErreur } from '../../core/http/message-erreur';
import { EntrepriseRadar } from '../../core/models/api.models';
import { StatutRadar } from '../../core/models/enums';
import { ServiceRadar } from '../../core/services/radar.service';
import { LIBELLES_STATUT_RADAR } from '../../shared/libelles';
import { Bouton } from '../../shared/ui/bouton';
import { Icone } from '../../shared/ui/icone';
import { ServiceConfirmation } from '../../shared/ui/service-confirmation';
import { ORDRE_STATUTS, lienCarrieres, lienPageLinkedIn, lienRecruteur, lienRh } from './liens-radar';

/** Résultat de la fiche : favori enregistré, retiré du radar, ou rien (fermée sans changement). */
export type ResultatFiche = { action: 'enregistre'; favori: EntrepriseRadar } | { action: 'retire'; id: string };

const URL_HTTP = /^https?:\/\/\S+$/i;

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

        @if (erreur(); as m) {
          <p class="champ__erreur" role="alert"><app-icone nom="alerte" />{{ m }}</p>
        }
      </div>

      <div class="dialogue__pied pied">
        <button appBouton variante="fantome" icone="supprimer" type="button" class="retirer" [disabled]="envoi()" (click)="retirer()">
          Retirer du radar
        </button>
        <button appBouton type="button" (click)="reference.close()">Annuler</button>
        <button appBouton variante="primaire" type="submit" [chargement]="envoi()" [disabled]="envoi()">Enregistrer</button>
      </div>
    </form>
  `,
  styles: `
    .dialogue__entete p { margin-top: var(--espace-1); color: var(--couleur-texte-secondaire); }
    .dialogue__corps { display: flex; flex-direction: column; gap: var(--espace-4); }
    .groupe { margin: 0; padding: 0; border: 0; display: flex; flex-direction: column; gap: var(--espace-3); }
    .groupe legend { padding: 0; font-weight: var(--graisse-demi); }
    .aide { font-size: var(--texte-sm); color: var(--couleur-texte-secondaire); }
    .grille { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: var(--espace-3); }
    .pied .retirer { margin-right: auto; }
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

  protected readonly statuts = ORDRE_STATUTS;
  protected readonly libelles = LIBELLES_STATUT_RADAR;
  protected readonly recruteur = lienRecruteur(this.favori.nom);
  protected readonly rh = lienRh(this.favori.nom);
  protected readonly pageLinkedIn = lienPageLinkedIn(this.favori.nom);
  protected readonly envoi = signal(false);
  protected readonly erreur = signal<string | null>(null);
  protected readonly soumis = signal(false);

  protected readonly formulaire = this.fb.group({
    statut: this.fb.control<StatutRadar>(this.favori.statut),
    contactNom: [this.favori.contactNom ?? '', Validators.maxLength(200)],
    contactPoste: [this.favori.contactPoste ?? '', Validators.maxLength(200)],
    contactCourriel: [this.favori.contactCourriel ?? '', [Validators.email, Validators.maxLength(320)]],
    contactLinkedIn: [this.favori.contactLinkedIn ?? '', [Validators.pattern(URL_HTTP), Validators.maxLength(2000)]],
    siteCarrieres: [this.favori.siteCarrieres ?? '', [Validators.pattern(URL_HTTP), Validators.maxLength(2000)]],
    notes: [this.favori.notes ?? '', Validators.maxLength(4000)],
  });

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
        next: () => this.reference.close({ action: 'enregistre', favori: { ...this.favori, ...requete } }),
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
