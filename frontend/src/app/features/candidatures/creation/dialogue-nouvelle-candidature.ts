import { LiveAnnouncer } from '@angular/cdk/a11y';
import { DialogRef } from '@angular/cdk/dialog';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  computed,
  inject,
  signal,
  Injector,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  AbstractControl,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { Router } from '@angular/router';

import { focaliserPremiereErreur } from '../../../shared/focus';
import { ServiceNotifications } from '../../../core/notifications/service-notifications';
import { Entreprise } from '../../../core/models/api.models';
import { MODES_TRAVAIL, ModeTravail, TYPES_EMPLOI, TypeEmploi } from '../../../core/models/enums';
import { ServiceEntreprises } from '../../../core/services/entreprises.service';
import { LibellePipe } from '../../../shared/libelle.pipe';
import { MOTIF_URL } from '../../../shared/motifs';
import { idUnique } from '../../../shared/texte';
import { Bouton } from '../../../shared/ui/bouton';
import { Icone } from '../../../shared/ui/icone';
import { ChampEntreprise } from './champ-entreprise';
import {
  ChoixEntreprise,
  ETAPES,
  EchecCreation,
  EtatEtape,
  ExecutionCreation,
  ServiceCreationCandidature,
} from './service-creation-candidature';

/** État de chaque étape en mots, lu par les lecteurs d'écran à côté de l'icône. */
const LIBELLES_ETAT: Record<EtatEtape, string> = {
  attente: 'à venir',
  enCours: 'en cours',
  reussie: 'terminée',
  ignoree: 'entreprise existante',
  avertissement: 'non effectuée',
  echec: 'échec',
};

/**
 * « Nouvelle candidature » en une étape : on colle l'offre, on clique « Créer et analyser ».
 * L'orchestration (entreprise → offre → analyse IA → candidature → score) affiche sa progression
 * (aria-live) ; l'analyse et le score sont facultatifs, les autres étapes peuvent être relancées.
 */
@Component({
  selector: 'app-dialogue-nouvelle-candidature',
  imports: [ReactiveFormsModule, LibellePipe, Bouton, Icone, ChampEntreprise],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './dialogue-nouvelle-candidature.html',
  styleUrl: './dialogue-nouvelle-candidature.scss',
})
export class DialogueNouvelleCandidature {
  private readonly reference = inject(DialogRef);
  private readonly serviceEntreprises = inject(ServiceEntreprises);
  private readonly creation = inject(ServiceCreationCandidature);
  private readonly notifications = inject(ServiceNotifications);
  private readonly annonceur = inject(LiveAnnouncer);
  private readonly router = inject(Router);
  private readonly hote = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injecteur = inject(Injector);
  private readonly destroyRef = inject(DestroyRef);

  /** Identifiants uniques des champs, pour relier libellés, aides et erreurs même si le dialogue est ouvert deux fois. */
  protected readonly ids = {
    entreprise: idUnique('nc-entreprise'),
    titre: idUnique('nc-titre'),
    description: idUnique('nc-description'),
    url: idUnique('nc-url'),
    localisation: idUnique('nc-localisation'),
    typeEmploi: idUnique('nc-type'),
    modeTravail: idUnique('nc-mode'),
    options: idUnique('nc-options'),
  };

  /** Listes de choix et libellés exposés au gabarit. */
  protected readonly typesEmploi = TYPES_EMPLOI;
  protected readonly modesTravail = MODES_TRAVAIL;
  protected readonly etapes = ETAPES;
  protected readonly libellesEtat = LIBELLES_ETAT;

  /** Entreprises existantes, triées par nom, proposées dans le champ Entreprise. */
  protected readonly entreprises = signal<Entreprise[]>([]);
  /** Section « Plus d'options » dépliée ou non. Elle est repliée par défaut : seuls trois champs sont obligatoires. */
  protected readonly optionsVisibles = signal(false);
  /** Vrai après le premier clic sur « Créer et analyser » : à partir de là, toutes les erreurs s'affichent. */
  protected readonly soumis = signal(false);
  /** Création en cours : on bloque la fermeture et le bouton Annuler pour ne pas laisser une création à moitié faite. */
  protected readonly enCours = signal(false);
  /** Message de l'étape bloquante qui a échoué, affiché au-dessus du bouton pour inviter à réessayer. */
  protected readonly echec = signal<string | null>(null);

  /** Exécution réutilisée d'un essai à l'autre, pour que « Réessayer » reprenne là où ça a bloqué. */
  private execution: ExecutionCreation | null = null;
  /** Même exécution, exposée en signal pour que la liste de progression apparaisse au premier essai. */
  protected readonly executionCourante = signal<ExecutionCreation | null>(null);
  /** État des étapes, ou null tant que rien n'a été lancé (la progression reste alors cachée). */
  protected readonly etats = computed(() => this.executionCourante()?.etats() ?? null);
  /** Texte de la région aria-live : on annonce seulement l'étape en cours, pas chaque changement d'état. */
  protected readonly annonceEtape = computed(() => {
    const etats = this.etats();
    if (!etats) return '';
    const courante = ETAPES.find((e) => etats[e.cle] === 'enCours');
    return courante ? `${courante.libelle} : en cours…` : '';
  });

  /**
   * Formulaire du dialogue. Les longueurs maximales reprennent celles de l'API (OffreEmploi côté domaine).
   * Temps plein et Hybride sont les valeurs par défaut les plus courantes pour les offres visées.
   */
  protected readonly formulaire = inject(NonNullableFormBuilder).group({
    entreprise: inject(NonNullableFormBuilder).control<ChoixEntreprise | null>(
      null,
      Validators.required,
    ),
    titre: ['', [Validators.required, Validators.maxLength(200)]],
    description: ['', Validators.required],
    url: ['', [Validators.maxLength(2000), Validators.pattern(MOTIF_URL)]],
    localisation: ['', Validators.maxLength(200)],
    typeEmploi: ['TempsPlein' as TypeEmploi],
    modeTravail: ['Hybride' as ModeTravail],
  });

  /**
   * Charge la liste des entreprises. Si l'appel échoue, la liste reste vide :
   * on peut toujours saisir un nom d'entreprise, qui sera créée.
   */
  constructor() {
    this.serviceEntreprises
      .lister()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((liste) =>
        this.entreprises.set([...liste].sort((a, b) => a.nom.localeCompare(b.nom, 'fr-CA'))),
      );
  }

  /** Message d'erreur d'un champ, affiché après une tentative d'envoi ou une fois le champ quitté. */
  protected erreur(nom: keyof typeof this.formulaire.controls): string | null {
    const controle: AbstractControl = this.formulaire.controls[nom];
    if (controle.valid || !(controle.touched || this.soumis())) {
      return null;
    }
    if (controle.hasError('required')) {
      return {
        entreprise: 'Choisissez une entreprise ou saisissez son nom.',
        titre: 'Indiquez le titre du poste.',
        description: 'Collez le texte de l’offre : il sert à l’analyse IA.',
      }[nom as 'entreprise' | 'titre' | 'description'];
    }
    if (controle.hasError('maxlength')) {
      return `${controle.getError('maxlength').requiredLength} caractères au maximum.`;
    }
    if (controle.hasError('pattern')) {
      return 'Saisissez une adresse complète, commençant par https://.';
    }
    return 'Valeur invalide.';
  }

  /** Vrai si le nom saisi ne correspond à aucune entreprise existante : elle sera créée, et une aide le dit. */
  protected entrepriseNouvelle(): boolean {
    const valeur = this.formulaire.controls.entreprise.value;
    return !!valeur && valeur.id === null;
  }

  /**
   * Valide le formulaire puis lance ou reprend la création. Au succès, le dialogue se ferme et on ouvre
   * la nouvelle candidature ; les étapes facultatives ratées donnent un avertissement plutôt qu'un succès.
   */
  protected creer(): void {
    this.soumis.set(true);
    if (this.formulaire.invalid) {
      this.formulaire.markAllAsTouched();
      const nombre = Object.values(this.formulaire.controls).filter((c) => c.invalid).length;
      void this.annonceur.announce(
        `${nombre} champ${nombre > 1 ? 's' : ''} à corriger.`,
        'assertive',
      );
      // Le focus va au premier champ en erreur, que l'annonce vient de signaler.
      focaliserPremiereErreur(this.hote, this.injecteur);
      return;
    }

    const v = this.formulaire.getRawValue();
    // Au premier essai seulement : une reprise doit garder les identifiants déjà obtenus.
    this.execution ??= this.creation.nouvelleExecution();
    this.executionCourante.set(this.execution);
    this.echec.set(null);
    this.enCours.set(true);
    // Échap et le clic sur le fond ne doivent pas interrompre la création en plein milieu.
    this.reference.disableClose = true;
    this.formulaire.disable({ emitEvent: false });

    this.execution
      .executer({
        entreprise: v.entreprise!,
        titre: v.titre,
        description: v.description,
        url: v.url || null,
        localisation: v.localisation || null,
        typeEmploi: v.typeEmploi,
        modeTravail: v.modeTravail,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (resultat) => {
          this.reference.disableClose = false;
          this.reference.close(resultat.candidatureId);
          void this.router.navigate(['/candidatures', resultat.candidatureId]);
          if (resultat.avertissements.length > 0) {
            this.notifications.avertissement(
              `Candidature créée. ${resultat.avertissements.join(' ')}`,
            );
          } else {
            this.notifications.succes('Candidature créée et analysée.');
          }
        },
        error: (erreur: unknown) => {
          this.enCours.set(false);
          this.reference.disableClose = false;
          // Les étapes déjà faites restent faites : seuls les champs encore utiles sont réactivés.
          const etats = this.etats();
          if (etats?.offre !== 'reussie') {
            this.formulaire.enable({ emitEvent: false });
            if (etats?.entreprise === 'reussie') {
              this.formulaire.controls.entreprise.disable({ emitEvent: false });
            }
          }
          const message =
            erreur instanceof EchecCreation
              ? erreur.message
              : 'Une erreur inattendue est survenue.';
          this.echec.set(message);
          void this.annonceur.announce(`Création interrompue. ${message}`, 'assertive');
        },
      });
  }

  /** Ferme le dialogue, sauf pendant une création. */
  protected annuler(): void {
    if (!this.enCours()) {
      this.reference.close();
    }
  }
}
