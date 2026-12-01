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
import { Competence, CreerOuMettreAJourProfilRequete, Profil } from '../../core/models/api.models';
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

type Etat = 'chargement' | 'pret' | 'erreur';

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

  protected readonly etat = signal<Etat>('chargement');
  protected readonly envoi = signal(false);
  protected readonly existe = signal(false);
  protected readonly soumis = signal(false);
  /** Index de la compétence en cours de modification dans l'éditeur, ou null pour un ajout. */
  protected readonly indexEdition = signal<number | null>(null);
  protected readonly erreurCompetence = signal<string | null>(null);
  private profilCharge: Profil | null = null;

  protected readonly formulaire = this.fb.group({
    nomComplet: ['', [Validators.required, Validators.maxLength(200)]],
    titre: ['', [Validators.required, Validators.maxLength(200)]],
    anneesExperience: [0, [Validators.required, Validators.min(0), Validators.max(60)]],
    resumeCv: ['', Validators.required],
    competences: this.fb.array<FormulaireCompetence>([]),
  });

  /** Éditeur de compétence (hors du formulaire principal). */
  protected readonly editeur = this.fb.group({
    nom: ['', [Validators.maxLength(100)]],
    annees: [1, [Validators.min(0), Validators.max(60)]],
  });

  protected get competences() {
    return this.formulaire.controls.competences;
  }

  constructor() {
    this.charger();
  }

  aDesModificationsNonEnregistrees(): boolean {
    return this.formulaire.dirty && !this.envoi();
  }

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

  protected modifierCompetence(index: number): void {
    const c = this.competences.at(index).getRawValue();
    this.indexEdition.set(index);
    this.editeur.setValue({ nom: c.nom, annees: c.anneesExperience });
    this.erreurCompetence.set(null);
    queueMicrotask(() =>
      this.hote.nativeElement.querySelector<HTMLInputElement>('#competence-nom')?.focus(),
    );
  }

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

  protected reinitialiserEditeur(): void {
    this.indexEdition.set(null);
    this.editeur.reset({ nom: '', annees: 1 });
    this.erreurCompetence.set(null);
  }

  protected annulerModifications(): void {
    this.remplir(this.profilCharge);
    this.reinitialiserEditeur();
    this.soumis.set(false);
  }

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

  private remplir(profil: Profil | null): void {
    this.competences.clear();
    (profil?.competences ?? []).forEach((c) => this.competences.push(this.creerLigne(c)));
    this.formulaire.patchValue({
      nomComplet: profil?.nomComplet ?? '',
      titre: profil?.titre ?? '',
      anneesExperience: profil?.anneesExperience ?? 0,
      resumeCv: profil?.resumeCv ?? '',
    });
    this.formulaire.markAsPristine();
    this.formulaire.markAsUntouched();
  }

  private creerLigne(competence: Competence): FormulaireCompetence {
    return this.fb.group({
      nom: [competence.nom, [Validators.required, Validators.maxLength(100)]],
      anneesExperience: [competence.anneesExperience, [Validators.required, Validators.min(0)]],
    });
  }
}
