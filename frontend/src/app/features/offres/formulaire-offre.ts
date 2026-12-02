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
  NonNullableFormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { Observable, map, of, switchMap } from 'rxjs';

import { focaliserPremiereErreur } from '../../shared/focus';
import { CreerOffreEmploiRequete, Entreprise, Salaire } from '../../core/models/api.models';
import { MODES_TRAVAIL, ModeTravail, TYPES_EMPLOI, TypeEmploi } from '../../core/models/enums';
import { ServiceNotifications } from '../../core/notifications/service-notifications';
import { ServiceEntreprises } from '../../core/services/entreprises.service';
import { ServiceOffresEmploi } from '../../core/services/offres-emploi.service';
import { LibellePipe } from '../../shared/libelle.pipe';
import { Bouton } from '../../shared/ui/bouton';
import { EntetePage } from '../../shared/ui/entete-page';
import { Icone } from '../../shared/ui/icone';
import { ChampEntreprise } from '../candidatures/creation/champ-entreprise';
import { MOTIF_URL } from '../../shared/motifs';
import { ChoixEntreprise } from '../candidatures/creation/service-creation-candidature';

/** Validateur de groupe : le salaire minimum ne peut pas dépasser le maximum (l'un ou l'autre peut manquer). */
function salaireCoherent(groupe: AbstractControl): ValidationErrors | null {
  const min = groupe.get('salaireMinimum')?.value as number | null;
  const max = groupe.get('salaireMaximum')?.value as number | null;
  return min !== null && max !== null && min > max ? { salaireIncoherent: true } : null;
}

/** Ajout d'une offre seule (sans candidature), avec création d'entreprise à la volée. */
@Component({
  selector: 'app-page-formulaire-offre',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    LibellePipe,
    Bouton,
    EntetePage,
    Icone,
    ChampEntreprise,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './formulaire-offre.html',
  styleUrl: './formulaire-offre.scss',
})
export class PageFormulaireOffre {
  private readonly serviceOffres = inject(ServiceOffresEmploi);
  private readonly serviceEntreprises = inject(ServiceEntreprises);
  private readonly notifications = inject(ServiceNotifications);
  private readonly annonceur = inject(LiveAnnouncer);
  private readonly router = inject(Router);
  private readonly hote = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injecteur = inject(Injector);
  private readonly destroyRef = inject(DestroyRef);
  private readonly fb = inject(NonNullableFormBuilder);

  /** Types d'emploi proposés dans le sélecteur. */
  protected readonly typesEmploi = TYPES_EMPLOI;
  /** Modes de travail proposés dans le sélecteur. */
  protected readonly modesTravail = MODES_TRAVAIL;
  /** Entreprises existantes, triées par nom, pour l'autocomplétion du champ entreprise. */
  protected readonly entreprises = signal<Entreprise[]>([]);
  /** Enregistrement en cours ; reste vrai jusqu'à la navigation vers l'offre créée. */
  protected readonly envoi = signal(false);
  /** Le formulaire a été soumis : les erreurs s'affichent même sur les champs pas encore visités. */
  protected readonly soumis = signal(false);

  /** Champs de l'offre ; les longueurs maximales suivent celles de l'API. Par défaut : temps plein, hybride. */
  protected readonly formulaire = this.fb.group(
    {
      titre: ['', [Validators.required, Validators.maxLength(200)]],
      entreprise: this.fb.control<ChoixEntreprise | null>(null, Validators.required),
      description: ['', Validators.required],
      url: ['', [Validators.maxLength(2000), Validators.pattern(MOTIF_URL)]],
      localisation: ['', Validators.maxLength(200)],
      typeEmploi: ['TempsPlein' as TypeEmploi, Validators.required],
      modeTravail: ['Hybride' as ModeTravail, Validators.required],
      salaireMinimum: [null as number | null, Validators.min(0)],
      salaireMaximum: [null as number | null, Validators.min(0)],
    },
    { validators: salaireCoherent },
  );

  constructor() {
    this.serviceEntreprises
      .lister()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((liste) =>
        this.entreprises.set([...liste].sort((a, b) => a.nom.localeCompare(b.nom, 'fr-CA'))),
      );
  }

  /**
   * Message d'erreur à afficher sous le champ, ou null tant qu'il n'a pas été visité et que le formulaire n'a
   * pas été soumis. L'incohérence des salaires est rapportée sous le maximum.
   */
  protected erreur(nom: keyof typeof this.formulaire.controls): string | null {
    const c = this.formulaire.controls[nom] as AbstractControl;
    if (!(c.touched || this.soumis())) return null;
    if (nom === 'salaireMaximum' && this.formulaire.hasError('salaireIncoherent')) {
      return 'Le maximum doit être supérieur ou égal au minimum.';
    }
    if (c.valid) return null;
    if (c.hasError('required')) {
      return (
        (
          {
            titre: 'Indiquez le titre du poste.',
            entreprise: 'Choisissez ou saisissez une entreprise.',
            description: 'Collez le texte de l’offre.',
          } as Record<string, string>
        )[nom] ?? 'Champ obligatoire.'
      );
    }
    if (c.hasError('maxlength'))
      return `${c.getError('maxlength').requiredLength} caractères au maximum.`;
    if (c.hasError('pattern')) return 'Saisissez une adresse complète, commençant par https://.';
    if (c.hasError('min')) return 'Le salaire ne peut pas être négatif.';
    return 'Valeur invalide.';
  }

  /**
   * Enregistre l'offre. Une entreprise saisie qui n'existe pas encore est d'abord créée, puis l'offre l'est
   * avec son identifiant. Si le formulaire est invalide, une annonce et le focus sur le premier champ fautif
   * guident l'utilisateur.
   */
  protected soumettre(): void {
    this.soumis.set(true);
    if (this.formulaire.invalid) {
      this.formulaire.markAllAsTouched();
      void this.annonceur.announce('Certains champs sont à corriger.', 'assertive');
      focaliserPremiereErreur(this.hote, this.injecteur);
      return;
    }
    const v = this.formulaire.getRawValue();
    // Aucun choix de devise dans le formulaire : les offres saisies à la main sont en dollars canadiens.
    const salaire: Salaire | null =
      v.salaireMinimum !== null || v.salaireMaximum !== null
        ? { minimum: v.salaireMinimum, maximum: v.salaireMaximum, devise: 'CAD' }
        : null;
    const entreprise = v.entreprise!;
    const entrepriseId$: Observable<string> = entreprise.id
      ? of(entreprise.id)
      : this.serviceEntreprises.creer({ nom: entreprise.nom.trim() }).pipe(map(({ id }) => id));

    this.envoi.set(true);
    entrepriseId$
      .pipe(
        switchMap((entrepriseId) => {
          const requete: CreerOffreEmploiRequete = {
            titre: v.titre.trim(),
            entrepriseId,
            description: v.description.trim(),
            url: v.url.trim() || null,
            localisation: v.localisation.trim() || null,
            typeEmploi: v.typeEmploi,
            modeTravail: v.modeTravail,
            salaire,
          };
          return this.serviceOffres.creer(requete);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: ({ id }) => {
          this.notifications.succes('Offre enregistrée.');
          void this.router.navigate(['/offres', id]);
        },
        error: () => this.envoi.set(false),
      });
  }
}
