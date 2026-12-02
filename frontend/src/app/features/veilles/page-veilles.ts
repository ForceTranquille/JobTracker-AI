import { LiveAnnouncer } from '@angular/cdk/a11y';
import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Observable, forkJoin } from 'rxjs';

import { EntrepriseSuivie, PaysRecherche, RegionPays, Veille, VeilleRequete } from '../../core/models/api.models';
import { ServiceNotifications } from '../../core/notifications/service-notifications';
import { ServiceVeilles } from '../../core/services/veilles.service';
import { Badge } from '../../shared/ui/badge';
import { Bouton } from '../../shared/ui/bouton';
import { EntetePage } from '../../shared/ui/entete-page';
import { EtatVide } from '../../shared/ui/etat-vide';
import { Icone } from '../../shared/ui/icone';
import { ServiceConfirmation } from '../../shared/ui/service-confirmation';
import { Squelette } from '../../shared/ui/squelette';
import { LIBELLES_REGION, analyserVilles, libellePays } from './pays';

/** État du chargement initial de la page. */
type Etat = 'chargement' | 'pret' | 'erreur';

/** Modèles proposés quand aucune veille n'existe : back-end, front-end, full stack, Maroc. */
export const MODELES_VEILLE: readonly VeilleRequete[] = [
  { nom: 'C# back-end', motsCles: 'développeur C# .NET back-end', pays: 'ca', lieux: ['Montréal', 'Laval'], active: true },
  { nom: 'Angular front-end', motsCles: 'développeur Angular front-end', pays: 'ca', lieux: ['Montréal'], active: true },
  { nom: 'Full stack .NET', motsCles: 'développeur full stack .NET Angular', pays: 'ca', lieux: [], active: true },
  { nom: 'Maroc .NET', motsCles: 'développeur .NET', pays: 'ma', lieux: ['Casablanca', 'Rabat'], active: true },
];

// Ordre des groupes du sélecteur de pays : Amérique du Nord, Europe, Maghreb, puis Golfe.
const REGIONS: RegionPays[] = ['AmeriqueDuNord', 'Europe', 'Maghreb', 'Golfe'];

/**
 * Veilles personnalisées (mots-clés, pays, villes) exécutées chaque matin par la collecte, et entreprises
 * suivies dont les offres sont recherchées et mises en avant.
 */
@Component({
  selector: 'app-page-veilles',
  imports: [ReactiveFormsModule, RouterLink, Badge, Bouton, EntetePage, EtatVide, Icone, Squelette],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './page-veilles.html',
  styleUrl: './page-veilles.scss',
})
export class PageVeilles {
  private readonly service = inject(ServiceVeilles);
  private readonly notifications = inject(ServiceNotifications);
  private readonly confirmation = inject(ServiceConfirmation);
  private readonly annonceur = inject(LiveAnnouncer);
  private readonly destroyRef = inject(DestroyRef);

  /** État du premier chargement (veilles, pays et entreprises arrivent ensemble). */
  protected readonly etat = signal<Etat>('chargement');
  /** Veilles de l'utilisateur, actives ou en pause. */
  protected readonly veilles = signal<Veille[]>([]);
  /** Pays de recherche connus de l'API, avec leur région et les sources configurées qui les couvrent. */
  protected readonly pays = signal<PaysRecherche[]>([]);
  /** Entreprises suivies, dont les offres sont mises en avant dans les suggestions. */
  protected readonly entreprises = signal<EntrepriseSuivie[]>([]);
  /** Veille en cours de modification ; « nouvelle » pour la création ; null si le formulaire est fermé. */
  protected readonly edition = signal<string | 'nouvelle' | null>(null);
  /** Enregistrement de la veille en cours. */
  protected readonly enregistrement = signal(false);
  /** Nom français d'un pays, exposé au gabarit. */
  protected readonly libellePays = libellePays;
  /** Modèles proposés à l'état vide pour créer une première veille en un clic. */
  protected readonly modeles = MODELES_VEILLE;

  /** Pays regroupés par région pour les optgroup du sélecteur ; les régions vides sont omises. */
  protected readonly groupesPays = computed(() =>
    REGIONS.map((region) => ({
      libelle: LIBELLES_REGION[region],
      pays: this.pays().filter((p) => p.region === region),
    })).filter((g) => g.pays.length > 0),
  );

  /** Formulaire de création ou de modification ; villes en texte libre, séparées par des virgules. */
  protected readonly formulaire = new FormGroup({
    nom: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(100)] }),
    motsCles: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(200)] }),
    pays: new FormControl('ca', { nonNullable: true }),
    villes: new FormControl('', { nonNullable: true }),
    active: new FormControl(true, { nonNullable: true }),
  });

  /** Nom de l'entreprise à ajouter aux entreprises suivies. */
  protected readonly nouvelleEntreprise = new FormControl('', {
    nonNullable: true,
    validators: [Validators.required, Validators.maxLength(200)],
  });

  /** Pays choisi dans le formulaire, pour afficher les sources qui le couvrent. */
  private readonly paysChoisi = signal('ca');
  /** Sources qui couvrent le pays choisi, annoncées sous le champ (« Cherché sur Adzuna »). */
  protected readonly sourcesDuPays = computed(
    () => this.pays().find((p) => p.code === this.paysChoisi())?.sources ?? [],
  );

  constructor() {
    this.formulaire.controls.pays.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((code) => this.paysChoisi.set(code));
    this.charger();
  }

  /** Charge veilles, pays et entreprises suivies en parallèle ; un seul échec affiche l'erreur de la page. */
  protected charger(): void {
    this.etat.set('chargement');
    forkJoin({
      veilles: this.service.lister(),
      pays: this.service.listerPays(),
      entreprises: this.service.listerEntreprisesSuivies(),
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ veilles, pays, entreprises }) => {
          this.veilles.set(veilles);
          this.pays.set(pays);
          this.entreprises.set(entreprises);
          this.etat.set('pret');
        },
        error: () => this.etat.set('erreur'),
      });
  }

  /** Sources qui couvrent le pays d'une veille ; vide si aucune n'est configurée. */
  protected sources(code: string): string[] {
    return this.pays().find((p) => p.code === code)?.sources ?? [];
  }

  /**
   * Ouvre le formulaire de création, vide ou prérempli à partir d'un modèle.
   * @param modele modèle choisi à l'état vide, le cas échéant.
   */
  protected ouvrirCreation(modele?: VeilleRequete): void {
    this.formulaire.reset({
      nom: modele?.nom ?? '',
      motsCles: modele?.motsCles ?? '',
      pays: modele?.pays ?? 'ca',
      villes: modele?.lieux.join(', ') ?? '',
      active: true,
    });
    this.paysChoisi.set(modele?.pays ?? 'ca');
    this.edition.set('nouvelle');
  }

  /** Ouvre le formulaire prérempli avec la veille à modifier. */
  protected ouvrirModification(veille: Veille): void {
    this.formulaire.reset({
      nom: veille.nom,
      motsCles: veille.motsCles,
      pays: veille.pays,
      villes: veille.lieux.join(', '),
      active: veille.active,
    });
    this.paysChoisi.set(veille.pays);
    this.edition.set(veille.id);
  }

  /** Ferme le formulaire sans enregistrer. */
  protected fermer(): void {
    this.edition.set(null);
  }

  /** Message d'erreur du champ, seulement une fois qu'il a été touché ou modifié ; null sinon. */
  protected erreur(champ: 'nom' | 'motsCles'): string | null {
    const controle = this.formulaire.controls[champ];
    if (!controle.invalid || !(controle.dirty || controle.touched)) {
      return null;
    }
    if (controle.hasError('required')) {
      return champ === 'nom' ? 'Donnez un nom à la veille.' : 'Indiquez les mots-clés à chercher.';
    }
    return 'Texte trop long.';
  }

  /**
   * Crée ou modifie la veille selon le formulaire ouvert, puis relit la liste telle que l'API l'a enregistrée.
   */
  protected enregistrer(): void {
    if (this.formulaire.invalid) {
      this.formulaire.markAllAsTouched();
      return;
    }
    const valeur = this.formulaire.getRawValue();
    const requete: VeilleRequete = {
      nom: valeur.nom.trim(),
      motsCles: valeur.motsCles.trim(),
      pays: valeur.pays,
      lieux: analyserVilles(valeur.villes),
      active: valeur.active,
    };
    const id = this.edition();
    const action: Observable<unknown> =
      id && id !== 'nouvelle' ? this.service.modifier(id, requete) : this.service.creer(requete);
    this.enregistrement.set(true);
    action.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.enregistrement.set(false);
        this.edition.set(null);
        this.notifications.succes(`Veille « ${requete.nom} » enregistrée. Elle sera exécutée à la prochaine collecte.`);
        this.rechargerVeilles();
      },
      error: () => this.enregistrement.set(false),
    });
  }

  /**
   * Active ou met en pause une veille. Le nouvel état est annoncé aux lecteurs d'écran une fois confirmé par
   * l'API, en plus d'aria-pressed.
   */
  protected basculer(veille: Veille): void {
    const requete: VeilleRequete = { ...veille, active: !veille.active };
    this.service
      .modifier(veille.id, requete)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.veilles.update((liste) => liste.map((v) => (v.id === veille.id ? { ...v, active: !v.active } : v)));
        void this.annonceur.announce(`Veille « ${veille.nom} » ${requete.active ? 'activée' : 'mise en pause'}`, 'polite');
      });
  }

  /** Supprime une veille après confirmation ; les offres qu'elle a déjà trouvées sont conservées. */
  protected supprimer(veille: Veille): void {
    this.confirmation
      .confirmer({
        titre: 'Supprimer cette veille ?',
        message: `« ${veille.nom} » ne sera plus exécutée. Les offres déjà trouvées restent dans Offres suggérées.`,
        libelleConfirmer: 'Supprimer',
        danger: true,
      })
      .subscribe((oui) => {
        if (!oui) {
          return;
        }
        this.service
          .supprimer(veille.id)
          .pipe(takeUntilDestroyed(this.destroyRef))
          .subscribe(() => {
            this.veilles.update((liste) => liste.filter((v) => v.id !== veille.id));
            this.notifications.info(`Veille « ${veille.nom} » supprimée.`);
          });
      });
  }

  /** Ajoute une entreprise suivie, puis relit la liste : l'API ne renvoie que l'identifiant. */
  protected suivre(): void {
    const nom = this.nouvelleEntreprise.value.trim();
    if (!nom) {
      this.nouvelleEntreprise.markAsTouched();
      return;
    }
    this.service
      .suivreEntreprise(nom)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.nouvelleEntreprise.reset('');
        this.notifications.succes(`Vous suivez maintenant « ${nom} ».`);
        this.service
          .listerEntreprisesSuivies()
          .pipe(takeUntilDestroyed(this.destroyRef))
          .subscribe((liste) => this.entreprises.set(liste));
      });
  }

  /** Retire une entreprise suivie. */
  protected nePlusSuivre(entreprise: EntrepriseSuivie): void {
    this.service
      .nePlusSuivre(entreprise.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.entreprises.update((liste) => liste.filter((e) => e.id !== entreprise.id));
        this.notifications.info(`« ${entreprise.nom} » n’est plus suivie.`);
      });
  }

  /** Relit les veilles après un enregistrement. */
  private rechargerVeilles(): void {
    this.service
      .lister()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((veilles) => this.veilles.set(veilles));
  }
}
