import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Observable, of, switchMap } from 'rxjs';

import { messageErreur } from '../../core/http/message-erreur';
import { Diplome, DiplomeSaisie, LectureDiplome } from '../../core/models/api.models';
import { NIVEAUX_SCOLAIRES, NiveauScolaire, TYPES_PIECE_DIPLOME, TypePieceDiplome } from '../../core/models/enums';
import { ServiceDiplomes } from '../../core/services/diplomes.service';
import { LIBELLES_NIVEAU_SCOLAIRE_COMPLET, LIBELLES_TYPE_PIECE } from '../../shared/libelles';
import { Bouton } from '../../shared/ui/bouton';
import { Icone } from '../../shared/ui/icone';
import { estAuCanada, tailleLisible } from './diplomes';

/** Ce que reçoit la fiche : un diplôme à modifier, ou un fichier déposé et ce que l'IA y a lu. */
export interface DonneesDialogueDiplome {
  /** Diplômes déjà enregistrés, auxquels un document peut se rattacher. */
  diplomes: Diplome[];
  /** Diplôme à modifier ; absent pour un nouveau. */
  diplome?: Diplome;
  /** Fichier déposé, à joindre à l'enregistrement. */
  fichier?: File;
  /** Lecture de l'IA, ou null si elle a échoué (la fiche se remplit alors à la main). */
  lecture?: LectureDiplome | null;
  /** Pourquoi le document n'a pas été lu, quand on le sait (photo trop lourde, par exemple). */
  raisonSansLecture?: string;
}

/** Valeur spéciale du choix « Rattacher à » : créer un nouveau diplôme. */
const NOUVEAU = 'nouveau';

/** Année à quatre chiffres entre 1950 et 2100, ou vide. */
const ANNEE = /^(19[5-9]\d|20\d\d|2100)$/;

/**
 * Fiche d'un diplôme. Après un dépôt, elle arrive préremplie par l'IA : l'utilisateur vérifie, choisit s'il s'agit
 * d'un nouveau diplôme ou d'une pièce pour un diplôme existant (une équivalence, un relevé), puis enregistre. La
 * fiche fait elle-même les appels, pour afficher une erreur sans perdre la saisie.
 */
@Component({
  selector: 'app-dialogue-diplome',
  imports: [Bouton, Icone, ReactiveFormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <form [formGroup]="formulaire" (ngSubmit)="enregistrer()" novalidate>
      <div class="dialogue__entete">
        <div>
          <h2 id="titre-dialogue-diplome">{{ titre }}</h2>
          <p>{{ sousTitre }}</p>
        </div>
      </div>

      <div class="dialogue__corps">
        @if (donnees.fichier; as f) {
          <div class="fichier">
            <span class="fichier__icone" aria-hidden="true"><app-icone nom="document" /></span>
            <div class="fichier__texte">
              <p class="fichier__nom">{{ f.name }}</p>
              <p class="fichier__meta">{{ taille(f.size) }}</p>
            </div>
          </div>
          @if (donnees.lecture === null) {
            <div class="alerte alerte--info">
              <app-icone nom="info" />
              <p>{{ donnees.raisonSansLecture ?? 'Le document n’a pas pu être lu automatiquement.' }} Remplissez la fiche : le fichier sera quand même joint.</p>
            </div>
          } @else if (donnees.lecture) {
            <div class="alerte alerte--info">
              <app-icone nom="analyser" />
              <p>Les champs ont été remplis à partir du document. Vérifiez-les avant d’enregistrer.</p>
            </div>
          }

          <fieldset class="segments">
            <legend class="champ__libelle">Ce document est</legend>
            <div class="segments__choix">
              @for (t of typesPiece; track t) {
                <label class="segments__option">
                  <input type="radio" formControlName="typePiece" [value]="t" />
                  <span>{{ libellesPiece[t] }}</span>
                </label>
              }
            </div>
          </fieldset>

          @if (donnees.diplomes.length > 0) {
            <div class="champ">
              <label class="champ__libelle" for="diplome-cible">Rattacher à</label>
              <select id="diplome-cible" class="saisie" formControlName="cible">
                <option [value]="nouveau">Un nouveau diplôme</option>
                @for (d of donnees.diplomes; track d.id) {
                  <option [value]="d.id">{{ d.titre }}{{ d.anneeObtention ? ' (' + d.anneeObtention + ')' : '' }}</option>
                }
              </select>
            </div>
          }
        }

        @if (cibleExistante(); as cible) {
          @if (!cible.estObtenuAuCanada) {
            <div class="champ">
              <label class="champ__libelle" for="diplome-equivalence-existant">
                Repère scolaire québécois <span class="champ__facultatif">selon l’évaluation comparative</span>
              </label>
              <select id="diplome-equivalence-existant" class="saisie" formControlName="niveauEquivalence">
                <option value="">Pas encore connu</option>
                @for (n of niveaux; track n) {
                  <option [value]="n">{{ libellesNiveau[n] }}</option>
                }
              </select>
            </div>
          }
          <p class="aide">Le fichier sera joint à « {{ cible.titre }} ». La fiche du diplôme ne change pas.</p>
        } @else {
          <div class="grille">
            <div class="champ champ--large">
              <label class="champ__libelle" for="diplome-titre">Intitulé du diplôme</label>
              <input id="diplome-titre" class="saisie" type="text" formControlName="titre" autocomplete="off"
                placeholder="AEC Analyste-programmeur"
                [attr.aria-invalid]="invalide('titre') ? 'true' : null"
                [attr.aria-describedby]="invalide('titre') ? 'diplome-titre-erreur' : null" />
              @if (invalide('titre')) {
                <p class="champ__erreur" id="diplome-titre-erreur"><app-icone nom="alerte" />Indiquez l’intitulé du diplôme.</p>
              }
            </div>
            <div class="champ champ--large">
              <label class="champ__libelle" for="diplome-etablissement">Établissement</label>
              <input id="diplome-etablissement" class="saisie" type="text" formControlName="etablissement" autocomplete="off"
                placeholder="Collège de Bois-de-Boulogne"
                [attr.aria-invalid]="invalide('etablissement') ? 'true' : null"
                [attr.aria-describedby]="invalide('etablissement') ? 'diplome-etablissement-erreur' : null" />
              @if (invalide('etablissement')) {
                <p class="champ__erreur" id="diplome-etablissement-erreur"><app-icone nom="alerte" />Indiquez l’établissement.</p>
              }
            </div>
            <div class="champ">
              <label class="champ__libelle" for="diplome-pays">Pays</label>
              <input id="diplome-pays" class="saisie" type="text" formControlName="pays" autocomplete="country-name"
                [attr.aria-invalid]="invalide('pays') ? 'true' : null"
                [attr.aria-describedby]="invalide('pays') ? 'diplome-pays-erreur' : null" />
              @if (invalide('pays')) {
                <p class="champ__erreur" id="diplome-pays-erreur"><app-icone nom="alerte" />Indiquez le pays.</p>
              }
            </div>
            <div class="champ">
              <label class="champ__libelle" for="diplome-annee">Année d’obtention <span class="champ__facultatif">facultatif</span></label>
              <input id="diplome-annee" class="saisie chiffres" type="text" inputmode="numeric" maxlength="4"
                formControlName="annee" autocomplete="off"
                [attr.aria-invalid]="invalide('annee') ? 'true' : null"
                [attr.aria-describedby]="invalide('annee') ? 'diplome-annee-erreur' : null" />
              @if (invalide('annee')) {
                <p class="champ__erreur" id="diplome-annee-erreur"><app-icone nom="alerte" />Une année entre 1950 et 2100.</p>
              }
            </div>
            <div class="champ">
              <label class="champ__libelle" for="diplome-niveau">Niveau</label>
              <select id="diplome-niveau" class="saisie" formControlName="niveau">
                @for (n of niveaux; track n) {
                  <option [value]="n">{{ libellesNiveau[n] }}</option>
                }
              </select>
            </div>
            <div class="champ">
              <label class="champ__libelle" for="diplome-domaine">Domaine <span class="champ__facultatif">facultatif</span></label>
              <input id="diplome-domaine" class="saisie" type="text" formControlName="domaine" autocomplete="off"
                placeholder="Informatique" />
            </div>
            @if (!auCanada()) {
              <div class="champ champ--large">
                <label class="champ__libelle" for="diplome-equivalence">
                  Repère scolaire québécois <span class="champ__facultatif">selon l’évaluation comparative</span>
                </label>
                <select id="diplome-equivalence" class="saisie" formControlName="niveauEquivalence"
                  aria-describedby="diplome-equivalence-aide">
                  <option value="">Pas encore connu</option>
                  @for (n of niveaux; track n) {
                    <option [value]="n">{{ libellesNiveau[n] }}</option>
                  }
                </select>
                <p class="champ__aide" id="diplome-equivalence-aide">
                  Pour un diplôme obtenu hors du Canada, c’est ce niveau que les employeurs du Québec reconnaissent.
                </p>
              </div>
            }
          </div>
        }

        @if (erreur(); as m) {
          <p class="champ__erreur" role="alert"><app-icone nom="alerte" />{{ m }}</p>
        }
      </div>

      <div class="dialogue__pied">
        <button appBouton type="button" [disabled]="envoi()" (click)="fermer()">Annuler</button>
        <button appBouton variante="primaire" type="submit" [chargement]="envoi()" [disabled]="envoi()">
          {{ libelleEnregistrer() }}
        </button>
      </div>
    </form>
  `,
  styles: `
    :host { display: flex; flex-direction: column; max-height: inherit; }
    form { display: flex; flex-direction: column; min-height: 0; max-height: inherit; }
    .dialogue__corps { display: flex; flex-direction: column; gap: var(--espace-4); }
    .fichier {
      display: flex; align-items: center; gap: var(--espace-3);
      padding: var(--espace-3); border-radius: var(--rayon-md);
      background: var(--couleur-surface-discrete);
    }
    .fichier__icone {
      display: grid; place-items: center; flex: none; width: 36px; height: 36px;
      border-radius: var(--rayon-md); background: var(--couleur-accent-discret); color: var(--couleur-accent-texte);
    }
    .fichier__texte { min-width: 0; }
    .fichier__nom { font-weight: var(--graisse-demi); overflow-wrap: anywhere; }
    .fichier__meta, .aide { font-size: var(--texte-sm); color: var(--couleur-texte-secondaire); }
    .grille { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: var(--espace-4); }
    .champ--large { grid-column: 1 / -1; }
    .segments { border: 0; padding: 0; margin: 0; min-width: 0; }
    .segments__choix {
      display: grid; grid-template-columns: repeat(4, minmax(0, 1fr)); gap: 2px; margin-top: var(--espace-1-5);
      padding: 2px; border-radius: var(--rayon-md); background: var(--couleur-remplissage);
    }
    .segments__option { position: relative; display: block; }
    .segments__option input { position: absolute; inset: 0; opacity: 0; margin: 0; cursor: pointer; }
    .segments__option span {
      display: flex; align-items: center; justify-content: center; min-height: 36px; padding: 0 var(--espace-2);
      border-radius: calc(var(--rayon-md) - 2px); font-size: var(--texte-sm); text-align: center;
      color: var(--couleur-texte-secondaire); transition: background var(--duree-rapide) var(--courbe-sortie);
    }
    .segments__option input:checked + span {
      background: var(--couleur-surface); color: var(--couleur-texte); font-weight: var(--graisse-demi);
      box-shadow: var(--ombre-xs);
    }
    .segments__option input:focus-visible + span { outline: 2px solid var(--couleur-focus); outline-offset: 2px; }
    @media (max-width: 640px) {
      .grille { grid-template-columns: minmax(0, 1fr); }
      .segments__choix { grid-template-columns: repeat(2, minmax(0, 1fr)); }
      .segments__option span { min-height: 44px; }
    }
  `,
})
export class DialogueDiplome {
  protected readonly donnees = inject<DonneesDialogueDiplome>(DIALOG_DATA);
  private readonly reference = inject<DialogRef<Diplome>>(DialogRef);
  private readonly service = inject(ServiceDiplomes);
  private readonly destroyRef = inject(DestroyRef);
  private readonly fb = inject(NonNullableFormBuilder);

  protected readonly niveaux = NIVEAUX_SCOLAIRES;
  protected readonly typesPiece = TYPES_PIECE_DIPLOME;
  protected readonly libellesNiveau = LIBELLES_NIVEAU_SCOLAIRE_COMPLET;
  protected readonly libellesPiece = LIBELLES_TYPE_PIECE;
  protected readonly nouveau = NOUVEAU;

  /** Appel en cours (le bouton passe en chargement). */
  protected readonly envoi = signal(false);
  /** Erreur de l'API, affichée au-dessus des boutons. */
  protected readonly erreur = signal<string | null>(null);

  protected readonly formulaire = this.construireFormulaire();

  private readonly valeur = toSignal(this.formulaire.valueChanges, { initialValue: this.formulaire.getRawValue() });

  /** Diplôme existant choisi dans « Rattacher à », ou null pour un nouveau. */
  protected readonly cibleExistante = computed(() => {
    const cible = this.valeur().cible;
    return cible && cible !== NOUVEAU ? (this.donnees.diplomes.find((d) => d.id === cible) ?? null) : null;
  });

  /** Vrai si le pays saisi est le Canada : le repère d'équivalence est alors masqué. */
  protected readonly auCanada = computed(() => estAuCanada(this.valeur().pays ?? ''));

  protected readonly libelleEnregistrer = computed(() =>
    this.cibleExistante() ? 'Joindre le document' : this.donnees.diplome ? 'Enregistrer' : 'Ajouter le diplôme',
  );

  protected readonly titre = this.donnees.diplome
    ? 'Modifier le diplôme'
    : this.donnees.fichier
      ? 'Vérifier le document'
      : 'Nouveau diplôme';

  protected readonly sousTitre = this.donnees.fichier
    ? 'Dites ce qu’est ce document et à quel diplôme il appartient.'
    : 'Ce qu’il atteste, où et quand vous l’avez obtenu.';

  constructor() {
    // Une copie du diplôme crée en principe un nouveau diplôme ; un autre document se rattache plutôt à un existant.
    this.formulaire.controls.typePiece.valueChanges.pipe(takeUntilDestroyed()).subscribe((type) => {
      if (type === 'Diplome' && this.formulaire.controls.cible.value !== NOUVEAU && !this.donnees.lecture?.diplomeCorrespondantId) {
        this.formulaire.controls.cible.setValue(NOUVEAU);
      }
    });
    // Le repère d'un diplôme existant reprend celui déjà saisi, sauf si l'IA vient d'en lire un.
    // On cherche la cible à partir de la valeur émise : le signal du formulaire n'est pas encore à jour ici.
    this.formulaire.controls.cible.valueChanges.pipe(takeUntilDestroyed()).subscribe((id) => {
      const cible = this.donnees.diplomes.find((d) => d.id === id);
      if (cible && !this.donnees.lecture?.niveauEquivalence) {
        this.formulaire.controls.niveauEquivalence.setValue(cible.niveauEquivalence ?? '');
      }
    });
  }

  protected taille(octets: number): string {
    return tailleLisible(octets);
  }

  /** Vrai si le champ est invalide et que l'utilisateur l'a touché ou a tenté d'enregistrer. */
  protected invalide(champ: 'titre' | 'etablissement' | 'pays' | 'annee'): boolean {
    const c = this.formulaire.controls[champ];
    return c.invalid && (c.touched || c.dirty);
  }

  protected fermer(): void {
    this.reference.close();
  }

  /** Enregistre la fiche (ou met à jour le diplôme choisi), puis joint le fichier déposé s'il y en a un. */
  protected enregistrer(): void {
    if (this.envoi()) return;
    this.erreur.set(null);
    const cible = this.cibleExistante();

    if (!cible && this.formulaire.invalid) {
      this.formulaire.markAllAsTouched();
      const premier = ['titre', 'etablissement', 'pays', 'annee'].find((c) =>
        this.formulaire.get(c)?.invalid,
      );
      if (premier) document.getElementById(`diplome-${premier}`)?.focus();
      return;
    }

    this.envoi.set(true);
    this.enregistrerFiche(cible)
      .pipe(
        switchMap((diplome) => this.joindre(diplome)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (diplome) => this.reference.close(diplome),
        error: (e: unknown) => {
          this.envoi.set(false);
          this.erreur.set(e instanceof HttpErrorResponse ? messageErreur(e) : 'L’enregistrement a échoué. Réessayez.');
        },
      });
  }

  /**
   * Crée ou modifie la fiche. Pour un diplôme existant, la fiche n'est réécrite que si le repère d'équivalence a
   * changé.
   */
  private enregistrerFiche(cible: Diplome | null): Observable<Diplome> {
    const v = this.formulaire.getRawValue();
    if (cible) {
      const equivalence = (v.niveauEquivalence || null) as NiveauScolaire | null;
      if (cible.estObtenuAuCanada || equivalence === cible.niveauEquivalence) return of(cible);
      return this.service.modifier(cible.id, { ...saisieDepuis(cible), niveauEquivalence: equivalence }, { silencieux: true });
    }

    const saisie: DiplomeSaisie = {
      titre: v.titre.trim(),
      etablissement: v.etablissement.trim(),
      pays: v.pays.trim(),
      anneeObtention: v.annee.trim() ? Number(v.annee.trim()) : null,
      niveau: v.niveau,
      domaine: v.domaine.trim() || null,
      niveauEquivalence: estAuCanada(v.pays) ? null : ((v.niveauEquivalence || null) as NiveauScolaire | null),
    };
    return this.donnees.diplome
      ? this.service.modifier(this.donnees.diplome.id, saisie, { silencieux: true })
      : this.service.creer(saisie, { silencieux: true });
  }

  /** Joint le fichier déposé ; la page recharge ensuite la liste, qui affiche la pièce. */
  private joindre(diplome: Diplome): Observable<Diplome> {
    const fichier = this.donnees.fichier;
    if (!fichier) return of(diplome);
    const type = this.formulaire.getRawValue().typePiece;
    return this.service
      .ajouterPiece(diplome.id, type, fichier, { silencieux: true })
      .pipe(switchMap((piece) => of({ ...diplome, pieces: [piece, ...diplome.pieces] })));
  }

  private construireFormulaire() {
    const { diplome, lecture, diplomes } = this.donnees;
    const source = diplome ?? null;
    const type: TypePieceDiplome = lecture?.typePiece ?? 'Diplome';
    const cible =
      lecture?.diplomeCorrespondantId && diplomes.some((d) => d.id === lecture.diplomeCorrespondantId)
        ? lecture.diplomeCorrespondantId
        : NOUVEAU;
    const annee = source?.anneeObtention ?? lecture?.anneeObtention ?? null;
    // Rattaché d'emblée à un diplôme existant : son repère est gardé, sauf si l'IA vient d'en lire un.
    const existant = diplomes.find((d) => d.id === cible) ?? null;
    const equivalence = lecture?.niveauEquivalence ?? source?.niveauEquivalence ?? existant?.niveauEquivalence ?? '';

    return this.fb.group({
      typePiece: this.fb.control<TypePieceDiplome>(type),
      cible: this.fb.control<string>(cible),
      titre: this.fb.control(source?.titre ?? lecture?.titre ?? '', [Validators.required, Validators.maxLength(200)]),
      etablissement: this.fb.control(source?.etablissement ?? lecture?.etablissement ?? '', [
        Validators.required,
        Validators.maxLength(200),
      ]),
      pays: this.fb.control(source?.pays ?? lecture?.pays ?? 'Canada', [Validators.required, Validators.maxLength(100)]),
      annee: this.fb.control(annee === null ? '' : String(annee), [Validators.pattern(ANNEE)]),
      niveau: this.fb.control<NiveauScolaire>(source?.niveau ?? lecture?.niveau ?? 'Aec'),
      domaine: this.fb.control(source?.domaine ?? lecture?.domaine ?? '', [Validators.maxLength(200)]),
      niveauEquivalence: this.fb.control<NiveauScolaire | ''>(equivalence),
    });
  }
}

/** Fiche actuelle d'un diplôme, pour la renvoyer avec une seule valeur changée. */
export function saisieDepuis(diplome: Diplome): DiplomeSaisie {
  return {
    titre: diplome.titre,
    etablissement: diplome.etablissement,
    pays: diplome.pays,
    anneeObtention: diplome.anneeObtention,
    niveau: diplome.niveau,
    domaine: diplome.domaine,
    niveauEquivalence: diplome.niveauEquivalence,
  };
}
