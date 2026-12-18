import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, NonNullableFormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';

import { messageErreur } from '../../core/http/message-erreur';
import { CorpsEmploi, OffreFonctionPublique, OffrePubliqueSaisie } from '../../core/models/api.models';
import { ServiceFonctionPublique } from '../../core/services/fonction-publique.service';
import { dateCourte, trouverPeriode } from './fonction-publique';
import { Bouton } from '../../shared/ui/bouton';
import { Icone } from '../../shared/ui/icone';

/** Ce que reçoit la fiche : les corps d'emploi connus et, pour une modification, l'offre. */
export interface DonneesDialogueOffrePublique {
  corps: CorpsEmploi[];
  offre?: OffreFonctionPublique;
}

const URL_HTTP = /^https?:\/\/\S+$/i;

/** Longueur maximale du texte collé dans « Exigences » (la même que l'API). */
const LONGUEUR_MAX_EXIGENCES = 20_000;

/** Champs vérifiés, dans l'ordre de la fiche, pour placer le curseur sur le premier à corriger. */
const CHAMPS_VERIFIES = ['titre', 'organisme', 'url', 'anneesExperienceExigees', 'exigences'] as const;
type ChampVerifie = (typeof CHAMPS_VERIFIES)[number];

/** Identifiant HTML de chaque champ vérifié. */
const ID_CHAMP: Record<ChampVerifie, string> = {
  titre: 'offre-titre',
  organisme: 'offre-organisme',
  url: 'offre-url',
  anneesExperienceExigees: 'offre-experience',
  exigences: 'offre-exigences',
};

/** La fin de l'inscription ne précède pas son début. */
function datesCoherentes(groupe: AbstractControl): ValidationErrors | null {
  const debut = groupe.get('debutInscription')?.value as string;
  const fin = groupe.get('finInscription')?.value as string;
  return debut && fin && fin < debut ? { dates: true } : null;
}

/** Fiche d'une offre de la fonction publique, copiée de la plateforme Emplois en ligne. */
@Component({
  selector: 'app-dialogue-offre-publique',
  imports: [Bouton, Icone, ReactiveFormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <form [formGroup]="formulaire" (ngSubmit)="enregistrer()" novalidate>
      <div class="dialogue__entete">
        <div>
          <h2 id="titre-dialogue-offre-publique">{{ donnees.offre ? 'Modifier l’offre' : 'Nouvelle offre de la fonction publique' }}</h2>
          <p>Recopiez les informations de l’annonce : l’admissibilité est calculée d’après vos diplômes.</p>
        </div>
      </div>

      <div class="dialogue__corps">
        <div class="grille">
          <div class="champ champ--large">
            <label class="champ__libelle" for="offre-titre">Titre de l’emploi</label>
            <input id="offre-titre" class="saisie" type="text" formControlName="titre" autocomplete="off"
              [attr.aria-invalid]="invalide('titre') ? 'true' : null"
              [attr.aria-describedby]="invalide('titre') ? 'offre-titre-erreur' : null" />
            @if (invalide('titre')) {
              <p class="champ__erreur" id="offre-titre-erreur"><app-icone nom="alerte" />Indiquez le titre de l’emploi.</p>
            }
          </div>
          <div class="champ">
            <label class="champ__libelle" for="offre-organisme">Ministère ou organisme</label>
            <input id="offre-organisme" class="saisie" type="text" formControlName="organisme" autocomplete="off"
              placeholder="Revenu Québec"
              [attr.aria-invalid]="invalide('organisme') ? 'true' : null"
              [attr.aria-describedby]="invalide('organisme') ? 'offre-organisme-erreur' : null" />
            @if (invalide('organisme')) {
              <p class="champ__erreur" id="offre-organisme-erreur"><app-icone nom="alerte" />Indiquez l’organisme.</p>
            }
          </div>
          <div class="champ">
            <label class="champ__libelle" for="offre-lieu">Lieu <span class="champ__facultatif">facultatif</span></label>
            <input id="offre-lieu" class="saisie" type="text" formControlName="lieu" autocomplete="off" />
          </div>
          <div class="champ champ--large">
            <label class="champ__libelle" for="offre-corps">Corps d’emploi</label>
            <select id="offre-corps" class="saisie" formControlName="codeCorps" aria-describedby="offre-corps-aide">
              @for (c of donnees.corps; track c.code) {
                <option [value]="c.code">{{ c.libelle }}</option>
              }
            </select>
            <p class="champ__aide" id="offre-corps-aide">{{ conditions() }}</p>
          </div>
          <div class="champ">
            <label class="champ__libelle" for="offre-debut">Début de l’inscription <span class="champ__facultatif">facultatif</span></label>
            <input id="offre-debut" class="saisie" type="date" formControlName="debutInscription" />
          </div>
          <div class="champ">
            <label class="champ__libelle" for="offre-fin">Fin de l’inscription <span class="champ__facultatif">vide si sans date limite</span></label>
            <input id="offre-fin" class="saisie" type="date" formControlName="finInscription"
              [attr.aria-invalid]="datesInvalides() ? 'true' : null"
              [attr.aria-describedby]="datesInvalides() ? 'offre-fin-erreur' : null" />
            @if (datesInvalides()) {
              <p class="champ__erreur" id="offre-fin-erreur"><app-icone nom="alerte" />La fin précède le début.</p>
            }
          </div>
          <div class="champ champ--large">
            <label class="champ__libelle" for="offre-url">Adresse de l’offre <span class="champ__facultatif">facultatif</span></label>
            <input id="offre-url" class="saisie" type="url" formControlName="url" autocomplete="off"
              placeholder="https://emplois.carrieres.gouv.qc.ca/…"
              [attr.aria-invalid]="invalide('url') ? 'true' : null"
              [attr.aria-describedby]="invalide('url') ? 'offre-url-erreur' : null" />
            @if (invalide('url')) {
              <p class="champ__erreur" id="offre-url-erreur"><app-icone nom="alerte" />Collez l’adresse complète (https://…).</p>
            }
          </div>
          <div class="champ">
            <label class="champ__libelle" for="offre-numero">Numéro de l’offre <span class="champ__facultatif">facultatif</span></label>
            <input id="offre-numero" class="saisie" type="text" formControlName="numeroOffre" autocomplete="off" />
          </div>
          <div class="champ">
            <label class="champ__libelle" for="offre-experience">Années d’expérience exigées <span class="champ__facultatif">facultatif</span></label>
            <input id="offre-experience" class="saisie chiffres" type="number" min="0" max="40" inputmode="numeric"
              formControlName="anneesExperienceExigees"
              [attr.aria-invalid]="invalide('anneesExperienceExigees') ? 'true' : null"
              [attr.aria-describedby]="invalide('anneesExperienceExigees') ? 'offre-experience-erreur' : null" />
            @if (invalide('anneesExperienceExigees')) {
              <p class="champ__erreur" id="offre-experience-erreur"><app-icone nom="alerte" />Entre 0 et 40.</p>
            }
          </div>
          <div class="champ champ--large">
            <label class="champ__libelle" for="offre-exigences">Exigences <span class="champ__facultatif">facultatif</span></label>
            <textarea id="offre-exigences" class="saisie" rows="4" formControlName="exigences"
              placeholder="Collez la section « Exigences » ou toute l’annonce : les dates d’inscription seront repérées."
              (input)="chercherDates()"
              [attr.aria-invalid]="invalide('exigences') ? 'true' : null"
              [attr.aria-describedby]="invalide('exigences') ? 'offre-exigences-erreur' : datesTrouvees() ? 'offre-dates-trouvees' : null"></textarea>
            @if (invalide('exigences')) {
              <p class="champ__erreur" id="offre-exigences-erreur"><app-icone nom="alerte" />Texte trop long : {{ formulaire.controls.exigences.value.length }} caractères sur 20 000 au maximum. Gardez la partie utile de l’annonce.</p>
            } @else if (datesTrouvees(); as m) {
              <p class="indice" id="offre-dates-trouvees" role="status"><app-icone nom="calendrier" [taille]="14" />{{ m }}</p>
            }
          </div>
        </div>

        @if (erreur(); as m) {
          <p class="champ__erreur" role="alert"><app-icone nom="alerte" />{{ m }}</p>
        }
      </div>

      <div class="dialogue__pied">
        <button appBouton type="button" [disabled]="envoi()" (click)="reference.close()">Annuler</button>
        <button appBouton variante="primaire" type="submit" [chargement]="envoi()" [disabled]="envoi()">
          {{ donnees.offre ? 'Enregistrer' : 'Ajouter l’offre' }}
        </button>
      </div>
    </form>
  `,
  styles: `
    :host { display: flex; flex-direction: column; max-height: inherit; }
    form { display: flex; flex-direction: column; min-height: 0; max-height: inherit; }
    .grille { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: var(--espace-4); }
    .champ--large { grid-column: 1 / -1; }
    textarea { resize: vertical; }
    .indice {
      display: flex; align-items: center; gap: var(--espace-1-5); margin: var(--espace-1-5) 0 0;
      font-size: var(--texte-sm); color: var(--couleur-texte-secondaire);
    }
    @media (max-width: 640px) { .grille { grid-template-columns: minmax(0, 1fr); } }
  `,
})
export class DialogueOffrePublique {
  protected readonly donnees = inject<DonneesDialogueOffrePublique>(DIALOG_DATA);
  protected readonly reference = inject<DialogRef<OffreFonctionPublique>>(DialogRef);
  private readonly service = inject(ServiceFonctionPublique);
  private readonly destroyRef = inject(DestroyRef);
  private readonly fb = inject(NonNullableFormBuilder);

  protected readonly envoi = signal(false);
  protected readonly erreur = signal<string | null>(null);

  protected readonly formulaire = this.fb.group(
    {
      titre: [this.donnees.offre?.titre ?? '', [Validators.required, Validators.maxLength(200)]],
      organisme: [this.donnees.offre?.organisme ?? '', [Validators.required, Validators.maxLength(200)]],
      codeCorps: [this.donnees.offre?.corps.code ?? this.donnees.corps[0]?.code ?? 'autre'],
      lieu: [this.donnees.offre?.lieu ?? '', [Validators.maxLength(100)]],
      numeroOffre: [this.donnees.offre?.numeroOffre ?? '', [Validators.maxLength(100)]],
      url: [this.donnees.offre?.url ?? '', [Validators.pattern(URL_HTTP), Validators.maxLength(2000)]],
      debutInscription: [this.donnees.offre?.debutInscription ?? ''],
      finInscription: [this.donnees.offre?.finInscription ?? ''],
      anneesExperienceExigees: this.fb.control<number | null>(this.donnees.offre?.anneesExperienceExigees ?? null, [
        Validators.min(0),
        Validators.max(40),
      ]),
      exigences: [this.donnees.offre?.exigences ?? '', [Validators.maxLength(LONGUEUR_MAX_EXIGENCES)]],
    },
    { validators: datesCoherentes },
  );

  private readonly codeCorps = signal(this.formulaire.controls.codeCorps.value);

  /** Message discret quand les dates ont été trouvées dans le texte collé. */
  protected readonly datesTrouvees = signal<string | null>(null);

  constructor() {
    this.formulaire.controls.codeCorps.valueChanges.pipe(takeUntilDestroyed()).subscribe((c) => this.codeCorps.set(c));
  }

  /**
   * Quand le texte de l'annonce est collé dans « Exigences », la période d'inscription qu'il mentionne remplit les
   * dates encore vides (jamais celles déjà saisies).
   */
  protected chercherDates(): void {
    const { debutInscription, finInscription, exigences } = this.formulaire.controls;
    if (finInscription.value) return;
    const periode = trouverPeriode(exigences.value);
    if (!periode) return;
    finInscription.setValue(periode.fin);
    finInscription.markAsDirty();
    if (periode.debut && !debutInscription.value) debutInscription.setValue(periode.debut);
    this.datesTrouvees.set(`Dates d’inscription trouvées dans le texte : ${periode.debut ? `du ${dateCourte(periode.debut)} ` : ''}au ${dateCourte(periode.fin)}. Vérifiez-les.`);
  }

  /** Conditions habituelles du corps choisi, sous la liste. */
  protected conditions(): string {
    return this.donnees.corps.find((c) => c.code === this.codeCorps())?.conditions ?? '';
  }

  protected invalide(champ: ChampVerifie): boolean {
    const c = this.formulaire.controls[champ];
    return c.invalid && (c.touched || c.dirty);
  }

  protected datesInvalides(): boolean {
    return this.formulaire.hasError('dates') && this.formulaire.controls.finInscription.dirty;
  }

  protected enregistrer(): void {
    if (this.envoi()) return;
    this.erreur.set(null);
    if (this.formulaire.invalid) {
      this.formulaire.markAllAsTouched();
      this.formulaire.controls.finInscription.markAsDirty();
      const premier = CHAMPS_VERIFIES.find((c) => this.formulaire.controls[c].invalid);
      document.getElementById(premier ? ID_CHAMP[premier] : 'offre-fin')?.focus();
      return;
    }

    const v = this.formulaire.getRawValue();
    const texte = (s: string) => s.trim() || null;
    const saisie: OffrePubliqueSaisie = {
      titre: v.titre.trim(),
      organisme: v.organisme.trim(),
      codeCorps: v.codeCorps,
      lieu: texte(v.lieu),
      numeroOffre: texte(v.numeroOffre),
      url: texte(v.url),
      debutInscription: v.debutInscription || null,
      finInscription: v.finInscription || null,
      anneesExperienceExigees: v.anneesExperienceExigees ?? null,
      exigences: texte(v.exigences),
    };

    this.envoi.set(true);
    const appel = this.donnees.offre
      ? this.service.modifier(this.donnees.offre.id, saisie, { silencieux: true })
      : this.service.creer(saisie, { silencieux: true });
    appel.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (offre) => this.reference.close(offre),
      error: (e: unknown) => {
        this.envoi.set(false);
        this.erreur.set(e instanceof HttpErrorResponse ? messageErreur(e) : 'L’enregistrement a échoué. Réessayez.');
      },
    });
  }
}
