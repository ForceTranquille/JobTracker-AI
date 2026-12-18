import { LiveAnnouncer } from '@angular/cdk/a11y';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  inject,
  signal,
  Injector,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  AbstractControl,
  FormControl,
  FormGroup,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';

import { focaliserPremiereErreur } from '../../shared/focus';
import {
  Competence,
  Coordonnees,
  CreerOuMettreAJourProfilRequete,
  Profil,
} from '../../core/models/api.models';
import { ServiceNotifications } from '../../core/notifications/service-notifications';
import { ServiceProfil } from '../../core/services/profil.service';
import { ServiceContexteCandidature } from '../candidatures/detail/service-contexte-candidature';
import { AvecModificationsNonEnregistrees } from '../../shared/garde-modifications';
import { normaliser } from '../../shared/texte';
import { Bouton } from '../../shared/ui/bouton';
import { EntetePage } from '../../shared/ui/entete-page';
import { EtatVide } from '../../shared/ui/etat-vide';
import { Icone } from '../../shared/ui/icone';
import { Squelette } from '../../shared/ui/squelette';
import { GabaritCvProfil } from './gabarit-cv-profil';

/** État du chargement du profil. */
type Etat = 'chargement' | 'pret' | 'erreur';

/** Champs de la section Coordonnées. */
type ChampCoordonnee = keyof Coordonnees;

/** Adresse web complète, comme l'exige l'API (http ou https, sans espace). */
const MOTIF_ADRESSE_WEB = /^https?:\/\/\S+$/i;

/**
 * Même règle que l'API : une seule « @ », un point dans le domaine, ni espace ni point final. Les espaces
 * autour sont tolérés (retirés à l'envoi).
 */
const MOTIF_COURRIEL = /^\s*[^@\s]+@[^@\s.][^@\s]*\.[^@\s]*[^@\s.]\s*$/;

/** Coordonnées d'un profil qui n'en a pas encore. */
const COORDONNEES_VIDES: Coordonnees = {
  courriel: null,
  telephone: null,
  localite: null,
  linkedIn: null,
  siteWeb: null,
};

/** Valeur nettoyée, ou null si le champ est vide : l'API efface alors la coordonnée. */
function vide(valeur: string): string | null {
  const texte = valeur.trim();
  return texte ? texte : null;
}

/** Ligne de compétence du FormArray : nom et années d'expérience. */
type FormulaireCompetence = FormGroup<{
  nom: FormControl<string>;
  anneesExperience: FormControl<number>;
}>;

/**
 * Profil : formulaire en sections (Identité, Expérience, CV, Gabarit de CV, Compétences). Les compétences sont une liste
 * de puces modifiables (nom + années). Une barre d'enregistrement collante apparaît dès qu'il y a des
 * modifications ; quitter la page sans enregistrer demande confirmation (canDeactivate).
 */
@Component({
  selector: 'app-page-profil',
  imports: [ReactiveFormsModule, Bouton, EntetePage, EtatVide, GabaritCvProfil, Icone, Squelette],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './profil.html',
  styleUrl: './profil.scss',
})
export class PageProfil implements AvecModificationsNonEnregistrees {
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly service = inject(ServiceProfil);
  private readonly contexteCandidature = inject(ServiceContexteCandidature);
  private readonly notifications = inject(ServiceNotifications);
  private readonly annonceur = inject(LiveAnnouncer);
  private readonly hote = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injecteur = inject(Injector);
  private readonly destroyRef = inject(DestroyRef);

  /** État du chargement : squelette, formulaire ou erreur avec « Réessayer ». */
  protected readonly etat = signal<Etat>('chargement');
  /** Enregistrement en cours ; la garde de navigation ne bloque pas pendant ce temps. */
  protected readonly envoi = signal(false);
  /** Un profil existe déjà côté API (sinon la page invite à le créer). */
  protected readonly existe = signal(false);
  /** Le formulaire a été soumis : les erreurs s'affichent même sur les champs pas encore visités. */
  protected readonly soumis = signal(false);
  /** Index de la compétence en cours de modification dans l'éditeur, ou null pour un ajout. */
  protected readonly indexEdition = signal<number | null>(null);
  /** Erreur de l'éditeur de compétence (nom manquant, doublon, années hors limites). */
  protected readonly erreurCompetence = signal<string | null>(null);
  // Dernière version enregistrée, pour que « Annuler les modifications » y revienne sans relire l'API.
  private profilCharge: Profil | null = null;

  /**
   * Formulaire principal. Les longueurs suivent celles de l'API ; le plafond de 60 ans est un garde-fou de
   * saisie propre à l'interface (l'API refuse seulement les valeurs négatives).
   */
  protected readonly formulaire = this.fb.group({
    nomComplet: ['', [Validators.required, Validators.maxLength(200)]],
    titre: ['', [Validators.required, Validators.maxLength(200)]],
    anneesExperience: [0, [Validators.required, Validators.min(0), Validators.max(60)]],
    resumeCv: ['', Validators.required],
    competences: this.fb.array<FormulaireCompetence>([]),
    coordonnees: this.fb.group({
      localite: ['', Validators.maxLength(200)],
      courriel: ['', [Validators.pattern(MOTIF_COURRIEL), Validators.maxLength(200)]],
      telephone: ['', Validators.maxLength(40)],
      linkedIn: ['', [Validators.pattern(MOTIF_ADRESSE_WEB), Validators.maxLength(500)]],
      siteWeb: ['', [Validators.pattern(MOTIF_ADRESSE_WEB), Validators.maxLength(500)]],
    }),
  });

  /** Éditeur de compétence (hors du formulaire principal). */
  protected readonly editeur = this.fb.group({
    nom: ['', [Validators.maxLength(100)]],
    annees: [1, [Validators.min(0), Validators.max(60)]],
  });

  /** Raccourci vers le FormArray des compétences. */
  protected get competences() {
    return this.formulaire.controls.competences;
  }

  constructor() {
    this.charger();
  }

  /** Utilisé par la garde canDeactivate ; pendant l'envoi, on ne retient pas l'utilisateur. */
  aDesModificationsNonEnregistrees(): boolean {
    return this.formulaire.dirty && !this.envoi();
  }

  /** Charge le profil ; un profil absent (null) donne un formulaire vide, pas une erreur. */
  protected charger(): void {
    this.etat.set('chargement');
    this.service
      .obtenir()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (profil) => {
          this.profilCharge = profil;
          this.remplir(profil);
          this.existe.set(profil !== null);
          this.etat.set('pret');
        },
        error: () => this.etat.set('erreur'),
      });
  }

  /** Message d'erreur du champ, une fois visité ou le formulaire soumis ; null sinon. */
  protected erreur(nom: 'nomComplet' | 'titre' | 'anneesExperience' | 'resumeCv'): string | null {
    const c: AbstractControl = this.formulaire.controls[nom];
    if (c.valid || !(c.touched || this.soumis())) return null;
    if (c.hasError('required')) {
      return {
        nomComplet: 'Indiquez votre nom complet.',
        titre: 'Indiquez votre titre professionnel.',
        anneesExperience: 'Indiquez un nombre d’années.',
        resumeCv: 'Collez le texte de votre CV : il sert à rédiger les lettres.',
      }[nom];
    }
    if (c.hasError('maxlength'))
      return `${c.getError('maxlength').requiredLength} caractères au maximum.`;
    if (c.hasError('min') || c.hasError('max')) return 'Entrez un nombre entre 0 et 60.';
    return 'Valeur invalide.';
  }

  /** Champs de la section Coordonnées, dans l'ordre où ils apparaissent sur le CV. */
  protected readonly champsCoordonnees: readonly {
    nom: ChampCoordonnee;
    libelle: string;
    type: 'text' | 'email' | 'tel' | 'url';
    autocomplete: string;
    exemple: string;
  }[] = [
    {
      nom: 'localite',
      libelle: 'Ville',
      type: 'text',
      autocomplete: 'address-level2',
      exemple: 'Sainte-Julienne, QC',
    },
    {
      nom: 'courriel',
      libelle: 'Courriel',
      type: 'email',
      autocomplete: 'email',
      exemple: 'prenom.nom@outlook.com',
    },
    {
      nom: 'telephone',
      libelle: 'Téléphone',
      type: 'tel',
      autocomplete: 'tel',
      exemple: '514 555-0123',
    },
    {
      nom: 'linkedIn',
      libelle: 'LinkedIn',
      type: 'url',
      autocomplete: 'url',
      exemple: 'https://www.linkedin.com/in/…',
    },
    {
      nom: 'siteWeb',
      libelle: 'Portfolio ou GitHub',
      type: 'url',
      autocomplete: 'url',
      exemple: 'https://github.com/…',
    },
  ];

  /** Message d'erreur d'une coordonnée, une fois visitée ou le formulaire soumis ; null sinon. */
  protected erreurCoordonnee(nom: ChampCoordonnee): string | null {
    const c: AbstractControl = this.formulaire.controls.coordonnees.controls[nom];
    if (c.valid || !(c.touched || this.soumis())) return null;
    if (c.hasError('pattern')) {
      return nom === 'courriel'
        ? 'Entrez un courriel de la forme nom@domaine.ca.'
        : 'Collez l’adresse complète, qui commence par https://.';
    }
    if (c.hasError('maxlength'))
      return `${c.getError('maxlength').requiredLength} caractères au maximum.`;
    return 'Valeur invalide.';
  }

  /**
   * Ajoute la compétence de l'éditeur, ou remplace celle en cours de modification. Les doublons sont refusés
   * sans tenir compte de la casse ni des accents (« C# » et « c# » sont la même compétence).
   */
  protected validerCompetence(): void {
    const nom = this.editeur.controls.nom.value.trim();
    const annees = Number(this.editeur.controls.annees.value);
    if (!nom) {
      this.erreurCompetence.set('Saisissez le nom de la compétence.');
      return;
    }
    if (nom.length > 100) {
      this.erreurCompetence.set('100 caractères au maximum.');
      return;
    }
    if (!Number.isFinite(annees) || annees < 0 || annees > 60) {
      this.erreurCompetence.set('Entrez un nombre d’années entre 0 et 60.');
      return;
    }
    const edition = this.indexEdition();
    const doublon = this.competences.controls.findIndex(
      (c) => normaliser(c.controls.nom.value) === normaliser(nom),
    );
    if (doublon >= 0 && doublon !== edition) {
      this.erreurCompetence.set(`« ${nom} » est déjà dans la liste.`);
      return;
    }
    if (edition !== null) {
      this.competences.at(edition).setValue({ nom, anneesExperience: annees });
      void this.annonceur.announce(`${nom} mise à jour.`, 'polite');
    } else {
      this.competences.push(this.creerLigne({ nom, anneesExperience: annees }));
      void this.annonceur.announce(`${nom} ajoutée.`, 'polite');
    }
    this.formulaire.markAsDirty();
    this.reinitialiserEditeur();
  }

  /** Charge une compétence dans l'éditeur et y place le focus. */
  protected modifierCompetence(index: number): void {
    const c = this.competences.at(index).getRawValue();
    this.indexEdition.set(index);
    this.editeur.setValue({ nom: c.nom, annees: c.anneesExperience });
    this.erreurCompetence.set(null);
    queueMicrotask(() =>
      this.hote.nativeElement.querySelector<HTMLInputElement>('#competence-nom')?.focus(),
    );
  }

  /**
   * Retire une compétence et annonce le retrait ; si elle était en cours de modification, l'éditeur est vidé.
   */
  protected retirerCompetence(index: number): void {
    const nom = this.competences.at(index).controls.nom.value;
    this.competences.removeAt(index);
    this.formulaire.markAsDirty();
    if (this.indexEdition() === index) {
      this.reinitialiserEditeur();
    }
    void this.annonceur.announce(`${nom} retirée.`, 'polite');
    // Le focus revient au champ d'ajout plutôt que de se perdre sur un élément supprimé.
    queueMicrotask(() =>
      this.hote.nativeElement.querySelector<HTMLInputElement>('#competence-nom')?.focus(),
    );
  }

  /** Vide l'éditeur et repasse en mode ajout (1 an par défaut). */
  protected reinitialiserEditeur(): void {
    this.indexEdition.set(null);
    this.editeur.reset({ nom: '', annees: 1 });
    this.erreurCompetence.set(null);
  }

  /** Revient au profil tel qu'il a été chargé ou enregistré la dernière fois. */
  protected annulerModifications(): void {
    this.remplir(this.profilCharge);
    this.reinitialiserEditeur();
    this.soumis.set(false);
  }

  /** Enregistre le profil (création ou mise à jour). Le texte du CV part sans trim pour garder sa forme. */
  protected enregistrer(): void {
    this.soumis.set(true);
    if (this.formulaire.invalid) {
      this.formulaire.markAllAsTouched();
      void this.annonceur.announce('Certains champs sont à corriger.', 'assertive');
      focaliserPremiereErreur(this.hote, this.injecteur);
      return;
    }
    const v = this.formulaire.getRawValue();
    const requete: CreerOuMettreAJourProfilRequete = {
      nomComplet: v.nomComplet.trim(),
      titre: v.titre.trim(),
      anneesExperience: v.anneesExperience,
      resumeCv: v.resumeCv,
      competences: v.competences.map((c) => ({
        nom: c.nom.trim(),
        anneesExperience: c.anneesExperience,
      })),
      coordonnees: {
        localite: vide(v.coordonnees.localite),
        courriel: vide(v.coordonnees.courriel),
        telephone: vide(v.coordonnees.telephone),
        linkedIn: vide(v.coordonnees.linkedIn),
        siteWeb: vide(v.coordonnees.siteWeb),
      },
    };
    this.envoi.set(true);
    this.service
      .enregistrer(requete)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ id }) => {
          this.envoi.set(false);
          // La préparation d'entrevue relira le profil à jour.
          this.contexteCandidature.invalider();
          this.existe.set(true);
          this.profilCharge = {
            id,
            ...requete,
            competences: requete.competences ?? [],
            coordonnees: requete.coordonnees ?? COORDONNEES_VIDES,
            createdAtUtc: this.profilCharge?.createdAtUtc ?? new Date().toISOString(),
            updatedAtUtc: new Date().toISOString(),
          };
          this.formulaire.markAsPristine();
          this.soumis.set(false);
          this.notifications.succes('Profil enregistré.');
        },
        error: () => this.envoi.set(false),
      });
  }

  /**
   * Remplit le formulaire avec le profil (ou le vide) et le remet à l'état intact, pour la garde de navigation.
   */
  private remplir(profil: Profil | null): void {
    this.competences.clear();
    (profil?.competences ?? []).forEach((c) => this.competences.push(this.creerLigne(c)));
    this.formulaire.patchValue({
      nomComplet: profil?.nomComplet ?? '',
      titre: profil?.titre ?? '',
      anneesExperience: profil?.anneesExperience ?? 0,
      resumeCv: profil?.resumeCv ?? '',
      coordonnees: {
        localite: profil?.coordonnees?.localite ?? '',
        courriel: profil?.coordonnees?.courriel ?? '',
        telephone: profil?.coordonnees?.telephone ?? '',
        linkedIn: profil?.coordonnees?.linkedIn ?? '',
        siteWeb: profil?.coordonnees?.siteWeb ?? '',
      },
    });
    this.formulaire.markAsPristine();
    this.formulaire.markAsUntouched();
  }

  /** Crée la ligne de formulaire d'une compétence. */
  private creerLigne(competence: Competence): FormulaireCompetence {
    return this.fb.group({
      nom: [competence.nom, [Validators.required, Validators.maxLength(100)]],
      anneesExperience: [competence.anneesExperience, [Validators.required, Validators.min(0)]],
    });
  }
}
