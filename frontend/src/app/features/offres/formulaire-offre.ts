import { LiveAnnouncer } from '@angular/cdk/a11y';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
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
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Observable, forkJoin, map, of, switchMap } from 'rxjs';

import { focaliserPremiereErreur } from '../../shared/focus';
import {
  CreerOffreEmploiRequete,
  Entreprise,
  OffreEmploi,
  Salaire,
} from '../../core/models/api.models';
import { MODES_TRAVAIL, ModeTravail, TYPES_EMPLOI, TypeEmploi } from '../../core/models/enums';
import { ServiceNotifications } from '../../core/notifications/service-notifications';
import { ServiceEntreprises } from '../../core/services/entreprises.service';
import { ServiceOffresEmploi } from '../../core/services/offres-emploi.service';
import { LibellePipe } from '../../shared/libelle.pipe';
import { Bouton } from '../../shared/ui/bouton';
import { EntetePage } from '../../shared/ui/entete-page';
import { EtatVide } from '../../shared/ui/etat-vide';
import { Squelette } from '../../shared/ui/squelette';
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

/** Chemin interne de l'application (« /candidatures/… »), ou null pour toute autre valeur (adresse externe). */
function cheminInterne(valeur: string | null): string | null {
  return valeur && /^\/(?![/\\])/.test(valeur) ? valeur : null;
}

/** États de la page : en modification, l'offre est d'abord chargée. */
type Etat = 'chargement' | 'pret' | 'erreur';

/**
 * Ajout d'une offre seule (sans candidature), avec création d'entreprise à la volée, ou modification d'une offre
 * existante (route « offres/:id/modifier »). En modification, les compétences déjà trouvées sont gardées.
 */
@Component({
  selector: 'app-page-formulaire-offre',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    LibellePipe,
    Bouton,
    EntetePage,
    EtatVide,
    Icone,
    ChampEntreprise,
    Squelette,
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
  private readonly route = inject(ActivatedRoute);

  /** Offre modifiée, ou null pour une nouvelle offre. */
  protected readonly idOffre: string | null = this.route.snapshot.paramMap.get('id');
  /** Chargement de l'offre à modifier ; une nouvelle offre est prête tout de suite. */
  protected readonly etat = signal<Etat>(this.idOffre ? 'chargement' : 'pret');
  /** Devise de l'offre chargée : la modification la garde (une nouvelle offre est en dollars canadiens). */
  private readonly devise = signal('CAD');
  /** Libellé de la devise sous « Salaire ». */
  protected readonly libelleDevise = computed(() =>
    this.devise() === 'CAD' ? 'en dollars canadiens' : `en ${this.devise()}`,
  );
  /**
   * Page où revenir après l'enregistrement ou « Annuler » : celle passée dans « ?retour= » (par exemple la
   * candidature d'où l'on vient), sinon l'offre ou la liste. Seul un chemin interne est accepté.
   */
  private readonly retour: string | null = cheminInterne(
    this.route.snapshot.queryParamMap.get('retour'),
  );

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
      datePublication: [''],
      typeEmploi: ['TempsPlein' as TypeEmploi, Validators.required],
      modeTravail: ['Hybride' as ModeTravail, Validators.required],
      salaireMinimum: [null as number | null, Validators.min(0)],
      salaireMaximum: [null as number | null, Validators.min(0)],
    },
    { validators: salaireCoherent },
  );

  constructor() {
    this.charger();
  }

  /** Destination du lien « Annuler ». */
  protected pageRetour(): string {
    return this.retour ?? (this.idOffre ? `/offres/${this.idOffre}` : '/offres');
  }

  /** Charge les entreprises, et l'offre à modifier s'il y en a une, puis remplit le formulaire. */
  protected charger(): void {
    if (this.idOffre) this.etat.set('chargement');
    forkJoin({
      entreprises: this.serviceEntreprises.lister(),
      offre: this.idOffre ? this.serviceOffres.obtenir(this.idOffre) : of(null),
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ entreprises, offre }) => {
          this.entreprises.set(
            [...entreprises].sort((a, b) => a.nom.localeCompare(b.nom, 'fr-CA')),
          );
          if (offre) this.remplir(offre, entreprises);
          this.etat.set('pret');
        },
        error: () => this.etat.set(this.idOffre ? 'erreur' : 'pret'),
      });
  }

  /** Remplit le formulaire avec l'offre à modifier. */
  private remplir(offre: OffreEmploi, entreprises: readonly Entreprise[]): void {
    const entreprise = entreprises.find((e) => e.id === offre.entrepriseId);
    this.devise.set(offre.salaire?.devise ?? 'CAD');
    this.formulaire.reset({
      titre: offre.titre,
      entreprise: entreprise ? { id: entreprise.id, nom: entreprise.nom } : null,
      description: offre.description,
      url: offre.url ?? '',
      localisation: offre.localisation ?? '',
      datePublication: offre.datePublication ?? '',
      typeEmploi: offre.typeEmploi,
      modeTravail: offre.modeTravail,
      salaireMinimum: offre.salaire?.minimum ?? null,
      salaireMaximum: offre.salaire?.maximum ?? null,
    });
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
    // Aucun choix de devise dans le formulaire : dollars canadiens, ou la devise de l'offre modifiée.
    const salaire: Salaire | null =
      v.salaireMinimum !== null || v.salaireMaximum !== null
        ? { minimum: v.salaireMinimum, maximum: v.salaireMaximum, devise: this.devise() }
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
            datePublication: v.datePublication || null,
            typeEmploi: v.typeEmploi,
            modeTravail: v.modeTravail,
            salaire,
          };
          // Sans « competences » dans la requête, la modification garde celles de l'offre.
          return this.idOffre
            ? this.serviceOffres.modifier(this.idOffre, requete).pipe(map(({ id }) => ({ id })))
            : this.serviceOffres.creer(requete);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: ({ id }) => {
          this.notifications.succes(this.idOffre ? 'Offre modifiée.' : 'Offre enregistrée.');
          void this.router.navigateByUrl(this.retour ?? `/offres/${id}`);
        },
        error: () => this.envoi.set(false),
      });
  }
}
