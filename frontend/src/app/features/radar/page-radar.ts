import { Dialog } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  Injector,
  afterNextRender,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { filter, switchMap } from 'rxjs';

import { messageErreur } from '../../core/http/message-erreur';
import {
  CodeCnp,
  ContactLinkedIn,
  ContratPublic,
  EntrepriseRadar,
  EvenementRadar,
  ImportContacts,
  RechercheRadar,
  ResultatRadar,
  ResumeContacts,
} from '../../core/models/api.models';
import { StatutRadar } from '../../core/models/enums';
import { ServiceNotifications } from '../../core/notifications/service-notifications';
import { ServiceRadar } from '../../core/services/radar.service';
import { ServiceVeilles } from '../../core/services/veilles.service';
import { dateRelative } from '../../shared/dates';
import { LIBELLES_STATUT_RADAR } from '../../shared/libelles';
import { Bouton } from '../../shared/ui/bouton';
import { EntetePage } from '../../shared/ui/entete-page';
import { EtatVide } from '../../shared/ui/etat-vide';
import { Icone } from '../../shared/ui/icone';
import { Onglet, Onglets } from '../../shared/ui/onglets';
import { ServiceConfirmation } from '../../shared/ui/service-confirmation';
import { Squelette } from '../../shared/ui/squelette';
import { LIBELLES_PAYS } from '../veilles/pays';
import { CarteEntrepriseRadar, CarteRadar } from './carte-entreprise-radar';
import { DialogueFicheRadar, ResultatFiche } from './dialogue-fiche-radar';
import { titreEtape } from './etapes-radar';
import { ORDRE_STATUTS } from './liens-radar';

/** Villes proposées dans le champ Région, par pays (saisie libre possible). */
export const VILLES_PAR_PAYS: Readonly<Record<string, readonly string[]>> = {
  ca: [
    'Montréal', 'Laval', 'Longueuil', 'Terrebonne', 'Joliette', 'Repentigny', 'Mascouche', 'Saint-Jérôme',
    'Blainville', 'Boucherville', 'Brossard', 'Québec', 'Lévis', 'Trois-Rivières', 'Sherbrooke', 'Gatineau',
    'Drummondville', 'Saint-Hyacinthe', 'Granby', 'Saguenay', 'Rimouski', 'Ottawa', 'Toronto', 'Vancouver', 'Calgary',
  ],
  us: ['New York', 'Boston', 'San Francisco', 'Seattle', 'Austin', 'Chicago', 'Los Angeles', 'Miami', 'Washington'],
  fr: ['Paris', 'Lyon', 'Marseille', 'Toulouse', 'Bordeaux', 'Lille', 'Nantes', 'Nice', 'Strasbourg', 'Montpellier'],
  be: ['Bruxelles', 'Anvers', 'Gand', 'Liège', 'Namur', 'Charleroi'],
  ch: ['Genève', 'Lausanne', 'Zurich', 'Berne', 'Bâle', 'Neuchâtel'],
  ma: ['Casablanca', 'Rabat', 'Tanger', 'Marrakech', 'Fès', 'Agadir', 'Kénitra', 'Oujda', 'Meknès'],
  ae: ['Dubaï', 'Abou Dabi', 'Charjah'],
  sa: ['Riyad', 'Djeddah', 'Dammam', 'Khobar'],
  qa: ['Doha'],
};

/** Villes du Canada (compatibilité avec les usages existants). */
export const VILLES_RADAR = VILLES_PAR_PAYS['ca'];

/** Pays proposés dans la recherche (les plus utiles en premier). */
const PAYS_RADAR = ['ca', 'us', 'fr', 'be', 'ch', 'ma', 'ae', 'sa', 'qa'];

/** Où en est la recherche : rien de lancé, en cours, terminée ou en échec. */
type Etat = 'attente' | 'recherche' | 'resultats' | 'erreur';

/**
 * Radar d'embauche : trouver les entreprises qui recrutent dans une région, par métier (code CNP) et secteur,
 * les garder sous le radar, puis suivre la démarche dans « Mes entreprises » (statut, contact, notes).
 */
@Component({
  selector: 'app-page-radar',
  imports: [Bouton, CarteEntrepriseRadar, EntetePage, EtatVide, Icone, Onglets, ReactiveFormsModule, Squelette],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './page-radar.html',
  styleUrl: './page-radar.scss',
})
export class PageRadar {
  private readonly service = inject(ServiceRadar);
  private readonly veilles = inject(ServiceVeilles);
  private readonly dialogue = inject(Dialog);
  private readonly notifications = inject(ServiceNotifications);
  private readonly confirmation = inject(ServiceConfirmation);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly hote = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injecteur = inject(Injector);
  /** Numéro de la dernière demande de favoris : une réponse plus ancienne est ignorée. */
  private demandeFavoris = 0;

  /** Villes suggérées pour le pays choisi. */
  protected readonly villes = signal<readonly string[]>(VILLES_PAR_PAYS['ca']);
  /** Sources d'offres par pays (null tant qu'elles ne sont pas connues : aucun pays n'est alors signalé). */
  private readonly sourcesParPays = signal<ReadonlyMap<string, readonly string[]> | null>(null);
  /**
   * Pays du sélecteur, avec leur libellé. « sansSource » n'est vrai que si la liste des sources est connue et
   * vide pour ce pays : sans réponse de l'API, mieux vaut ne rien signaler que se tromper.
   */
  protected readonly pays = computed(() =>
    PAYS_RADAR.map((code) => ({
      code,
      libelle: LIBELLES_PAYS[code] ?? code,
      sansSource: this.sourcesParPays()?.get(code)?.length === 0,
    })),
  );
  /** Région de chaque pays (« Maghreb », « Golfe »…), qui dit quelle source d'offres il faut configurer. */
  private readonly regionsParPays = signal<ReadonlyMap<string, string>>(new Map());
  /** Pays choisi dans le formulaire (initialisé avec sa valeur dans le constructeur). */
  protected readonly paysChoisi = signal('');
  /** Pays de la dernière recherche : le message « aucune source » parle de celui-là, pas du pays choisi depuis. */
  private readonly paysCherche = signal('');
  /** Explication quand la dernière recherche n'avait aucune source : la source à configurer dépend de la région. */
  protected readonly messageSansSource = computed(() => {
    const code = this.paysCherche();
    const nom = LIBELLES_PAYS[code] ?? code;
    const region = this.regionsParPays().get(code);
    const source =
      region === 'Maghreb' || region === 'Golfe'
        ? 'Les offres du Maroc et des pays du Golfe viennent de Jooble, qui demande une clé d’API (gratuite) dans la configuration de l’application.'
        : 'Les offres d’Amérique du Nord et d’Europe viennent d’Adzuna, qui demande ses clés d’API (gratuites) dans la configuration de l’application.';
    return `Le radar n’a rien pu interroger pour ce pays (${nom}). ${source}`;
  });
  /** La CNP est canadienne : ailleurs, le métier est cherché avec les intitulés du pays, sans code. */
  protected readonly auCanada = computed(() => this.paysChoisi() === 'ca');
  /** Langue des intitulés de poste utilisés pour la recherche hors Canada, rappelée sous le champ métier. */
  protected readonly langueOffres = computed(() =>
    ['fr', 'be', 'ch', 'lu', 'ma'].includes(this.paysChoisi()) ? 'en français' : 'en anglais',
  );
  /** Le pays choisi n'a aucune source d'offres : la recherche ne trouverait rien. */
  protected readonly paysSansSource = computed(() => this.pays().find((p) => p.code === this.paysChoisi())?.sansSource ?? false);
  /** Libellés des statuts, exposés au gabarit. */
  protected readonly libellesStatut = LIBELLES_STATUT_RADAR;

  /** Onglet affiché : « recherche » ou « favoris ». */
  protected readonly onglet = signal('recherche');
  /** État de la recherche, qui choisit entre squelette, résultats, message d'erreur et écran d'accueil. */
  protected readonly etat = signal<Etat>('attente');
  /** Message de la dernière recherche échouée (texte de l'API quand il y en a un). */
  protected readonly erreur = signal<string | null>(null);
  /** Codes CNP proposés dans le sélecteur de métier, chargés une fois depuis l'API. */
  protected readonly codesCnp = signal<CodeCnp[]>([]);
  /** Dernière recherche reçue ; elle reste affichée pendant qu'on passe d'un onglet à l'autre. */
  protected readonly resultat = signal<RechercheRadar | null>(null);
  /** Entreprises gardées sous le radar ; null tant que la première lecture n'est pas revenue. */
  protected readonly favoris = signal<EntrepriseRadar[] | null>(null);
  /** La lecture des favoris a échoué : l'onglet propose de réessayer. */
  protected readonly erreurFavoris = signal(false);
  /**
   * Noms des entreprises en train d'être ajoutées, pour désactiver leur bouton « Garder » et éviter un doublon.
   */
  protected readonly ajoutsEnCours = signal<ReadonlySet<string>>(new Set());
  /** Statut choisi dans les filtres de « Mes entreprises ». */
  protected readonly filtreStatut = signal<StatutRadar | 'tous'>('tous');

  /** Relations LinkedIn et contrats publics par entreprise (clé : nom en minuscules). */
  protected readonly contactsParNom = signal<ReadonlyMap<string, ContactLinkedIn[]>>(new Map());
  /** Contrat public le plus récent connu par entreprise (clé : nom en minuscules). */
  protected readonly contratsParNom = signal<ReadonlyMap<string, ContratPublic>>(new Map());
  /**
   * Pourquoi la source des contrats publics n'a pas répondu ; null si tout va bien ou si le signal est coupé.
   */
  protected readonly erreurContrats = signal<string | null>(null);
  /** Nombre de relations LinkedIn importées et date de l'import ; null tant qu'il n'est pas connu. */
  protected readonly resumeContacts = signal<ResumeContacts | null>(null);
  /** Import de Connections.csv en cours (bouton occupé). */
  protected readonly importContacts = signal(false);
  /** Erreur d'import affichée sous le bouton, à côté du champ concerné plutôt qu'en notification. */
  protected readonly messageContacts = signal<string | null>(null);
  /** Noms déjà demandés, un ensemble par signal : les relations ne sont demandées qu'une fois le résumé connu. */
  private readonly nomsContacts = new Set<string>();
  /** Noms dont les contrats publics ont déjà été demandés (en minuscules). */
  private readonly nomsContrats = new Set<string>();
  /** Change à chaque import ou suppression : une réponse de relations arrivée après est ignorée. */
  private generationContacts = 0;

  /** Critères de recherche ; par défaut, développeurs de logiciels (CNP 21232) à Montréal. */
  protected readonly formulaire = this.fb.group({
    lieu: ['Montréal'],
    codeCnp: ['21232'],
    secteur: [''],
    pays: ['ca'],
  });

  /** Onglets de la page ; celui des favoris affiche leur nombre une fois la liste chargée. */
  protected readonly onglets = computed<Onglet[]>(() => [
    { id: 'recherche', libelle: 'Rechercher' },
    { id: 'favoris', libelle: 'Mes entreprises', compteur: this.favoris()?.length ?? null },
  ]);

  /** Résultats de la recherche, enrichis des favoris connus (statut à jour après une modification). */
  protected readonly cartesRecherche = computed<{ resultat: ResultatRadar; carte: CarteRadar }[]>(() => {
    const favoris = this.favoris() ?? [];
    return (this.resultat()?.entreprises ?? []).map((r) => {
      const favori = favoris.find((f) => f.id === r.favoriId) ?? null;
      return {
        resultat: r,
        carte: {
          nom: r.nom,
          nombreOffres: r.nombreOffres,
          postes: r.postes,
          lieux: r.lieux,
          statut: favori?.statut ?? r.statut,
          tendance: r.tendance,
          siteCarrieres: favori?.siteCarrieres ?? null,
          urlOffre: r.urlOffre,
          detail: favori?.contactNom ? `Contact : ${favori.contactNom}` : null,
        },
      };
    });
  });

  /** Compteurs par statut pour les filtres de « Mes entreprises ». */
  protected readonly filtres = computed(() => {
    const favoris = this.favoris() ?? [];
    return [
      { valeur: 'tous' as const, libelle: 'Toutes', nombre: favoris.length },
      ...ORDRE_STATUTS.map((s) => ({ valeur: s, libelle: LIBELLES_STATUT_RADAR[s], nombre: favoris.filter((f) => f.statut === s).length })),
    ];
  });

  /**
   * Favoris filtrés par statut, triés par avancement de la démarche (ORDRE_STATUTS) puis par nom, et mis en
   * forme pour la carte avec la prochaine et la dernière étape.
   */
  protected readonly favorisAffiches = computed<{ favori: EntrepriseRadar; carte: CarteRadar }[]>(() => {
    const filtre = this.filtreStatut();
    return (this.favoris() ?? [])
      .filter((f) => filtre === 'tous' || f.statut === filtre)
      .sort((a, b) => ORDRE_STATUTS.indexOf(a.statut) - ORDRE_STATUTS.indexOf(b.statut) || a.nom.localeCompare(b.nom, 'fr-CA'))
      .map((f) => ({
        favori: f,
        carte: {
          nom: f.nom,
          nombreOffres: f.offresActives,
          postes: [],
          lieux: f.ville ? [f.ville] : [],
          statut: f.statut,
          tendance: f.tendance,
          siteCarrieres: f.siteCarrieres,
          urlOffre: null,
          detail: f.contactNom ? `Contact : ${f.contactNom}` : f.secteur,
          prochaineEtape: f.prochaineAction ? { action: f.prochaineAction, le: f.prochaineActionLe ?? null } : null,
          derniereEtape: derniereEtape(f),
        },
      }));
  });

  /** Phrase annoncée aux lecteurs d'écran à la fin d'une recherche (seule région vivante de la page). */
  protected readonly annonce = computed(() => {
    const r = this.resultat();
    if (this.etat() === 'recherche') return 'Recherche en cours…';
    if (this.etat() === 'erreur') return 'La recherche a échoué.';
    if (this.etat() !== 'resultats' || !r) return '';
    if (r.aucuneSource) return 'Aucune source d’offres pour ce pays.';
    const n = r.entreprises.length;
    return n === 0 ? 'Aucune entreprise trouvée.' : `${n} ${n > 1 ? 'entreprises trouvées' : 'entreprise trouvée'}.`;
  });

  constructor() {
    this.service.codesCnp().pipe(takeUntilDestroyed(this.destroyRef)).subscribe((codes) => this.codesCnp.set(codes));
    // Pays sans source (Maroc et Golfe sans clé Jooble…) : signalés dans la liste plutôt qu'après une recherche vide.
    this.veilles
      .listerPays()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (liste) => {
          this.sourcesParPays.set(new Map(liste.map((p) => [p.code, p.sources])));
          this.regionsParPays.set(new Map(liste.map((p) => [p.code, p.region])));
        },
        // Une erreur laisse les sources à null : aucun pays n'est marqué « sans source » sur une simple panne.
        error: () => undefined,
      });
    // Lien direct vers une fiche (« ?fiche=… », depuis le récapitulatif du tableau de bord).
    const fiche = this.route.snapshot.queryParamMap.get('fiche');
    this.chargerFavoris(
      fiche
        ? () => {
            this.onglet.set('favoris');
            // Le lien a servi : il est retiré de l'adresse, pour qu'un rechargement ne rouvre pas la fiche.
            void this.router.navigate([], { relativeTo: this.route, queryParams: { fiche: null }, queryParamsHandling: 'merge', replaceUrl: true });
            this.ouvrirFiche(fiche);
          }
        : undefined,
    );
    this.chargerResumeContacts();
    // Une ville du Québec n'a pas de sens hors du Canada : elle est retirée quand le pays change.
    // Les villes suggérées suivent le pays ; une ville d'un autre pays est retirée du champ.
    this.paysChoisi.set(this.formulaire.controls.pays.value);
    this.formulaire.controls.pays.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((pays) => {
      this.paysChoisi.set(pays);
      const villes = VILLES_PAR_PAYS[pays] ?? [];
      this.villes.set(villes);
      const lieu = this.formulaire.controls.lieu.value.trim();
      // Une ville inconnue de toutes les listes est gardée : on ne retire que celle d'un autre pays.
      const ailleurs = Object.entries(VILLES_PAR_PAYS).some(([code, liste]) => code !== pays && liste.includes(lieu));
      if (lieu && ailleurs && !villes.includes(lieu)) {
        this.formulaire.controls.lieu.setValue('');
      }
    });
  }

  /**
   * Relit les favoris. Seule la réponse à la demande la plus récente est retenue : un rechargement lancé après
   * un ajout ne doit pas être écrasé par une réponse plus lente partie avant.
   * @param apres exécuté une fois la liste à jour (ouvrir une fiche, par exemple), jamais en cas d'erreur.
   */
  protected chargerFavoris(apres?: () => void): void {
    // Chaque appel prend un numéro ; une réponse qui n'a pas le dernier numéro est périmée.
    const demande = ++this.demandeFavoris;
    this.erreurFavoris.set(false);
    this.service
      .favoris()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (favoris) => {
          if (demande !== this.demandeFavoris) return;
          this.favoris.set(favoris);
          this.chargerSignaux(favoris.map((f) => f.nom));
          apres?.();
        },
        error: () => {
          if (demande === this.demandeFavoris) this.erreurFavoris.set(true);
        },
      });
  }

  /**
   * Lance la recherche avec les critères du formulaire. Requête silencieuse : l'erreur est affichée dans la
   * page plutôt qu'en notification, puisque c'est elle qu'on attend.
   */
  protected rechercher(): void {
    const v = this.formulaire.getRawValue();
    this.paysCherche.set(v.pays);
    this.etat.set('recherche');
    this.erreur.set(null);
    this.service
      .rechercher(
        // Un champ vide part à null : sans métier ni secteur, l'API cherche des intitulés généraux.
        { lieu: v.lieu.trim() || null, pays: v.pays, secteur: v.secteur.trim() || null, codeCnp: v.codeCnp || null },
        { silencieux: true },
      )
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (resultat) => {
          this.resultat.set(resultat);
          this.etat.set('resultats');
          this.chargerSignaux(resultat.entreprises.map((e) => e.nom));
          // Les favoris retrouvés ont un nouveau nombre d'offres (tendance) : la liste est rechargée.
          if (resultat.entreprises.some((e) => e.favoriId)) {
            this.chargerFavoris();
          }
        },
        error: (e: unknown) => {
          this.erreur.set(e instanceof HttpErrorResponse ? messageErreur(e) : 'La recherche a échoué.');
          this.etat.set('erreur');
        },
      });
  }

  /**
   * Garde une entreprise des résultats sous le radar. La ville et le secteur sont tronqués à 100 caractères, la
   * longueur maximale d'EntrepriseRadar côté API ; à défaut de lieu saisi, on prend le premier lieu des offres.
   */
  protected garder(resultat: ResultatRadar): void {
    const v = this.formulaire.getRawValue();
    const ville = (v.lieu.trim() || resultat.lieux[0] || '').slice(0, 100) || null;
    const secteur = v.secteur.trim().slice(0, 100) || null;
    this.ajoutsEnCours.update((s) => new Set(s).add(resultat.nom));
    this.service
      .ajouterFavori({
        nom: resultat.nom,
        ville,
        secteur,
        offresActives: resultat.nombreOffres,
        criteres: this.resultat()?.criteres ?? null,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ id }) => {
          this.retirerAjout(resultat.nom);
          // Le favori est ajouté tout de suite à la liste : « Ouvrir la fiche » marche sans attendre le rechargement.
          if (!this.favoris()?.some((f) => f.id === id)) {
            this.favoris.update((liste) => [...(liste ?? []), favoriMinimal(id, resultat, ville, secteur)]);
          }
          this.resultat.update((r) =>
            r && {
              ...r,
              entreprises: r.entreprises.map((e) => (e.nom === resultat.nom ? { ...e, favoriId: id, statut: e.statut ?? 'AContacter' } : e)),
            },
          );
          this.chargerFavoris();
          this.notifications.succes(`${resultat.nom} est maintenant sous votre radar.`);
        },
        error: () => this.retirerAjout(resultat.nom),
      });
  }

  /** Ouvre la fiche du favori ; s'il manque à la liste (supprimé ailleurs, liste pas chargée), la liste est relue. */
  protected ouvrirFiche(id: string | null): void {
    if (!id) return;
    const favori = this.favoris()?.find((f) => f.id === id);
    if (favori) {
      this.afficherFiche(favori);
      return;
    }
    this.chargerFavoris(() => {
      const retrouve = this.favoris()?.find((f) => f.id === id);
      if (retrouve) {
        this.afficherFiche(retrouve);
      } else {
        this.notifications.erreur('Cette entreprise n’est plus sous votre radar.');
      }
    });
  }

  /**
   * Ouvre la fiche d'un favori et répercute ce qu'elle renvoie (enregistrement, actualisation ou suppression) à
   * la fois dans la liste des favoris et dans les résultats de recherche.
   */
  private afficherFiche(favori: EntrepriseRadar): void {
    this.dialogue
      .open<ResultatFiche, EntrepriseRadar>(DialogueFicheRadar, {
        data: favori,
        ariaLabelledBy: 'titre-fiche-radar',
        panelClass: 'dialogue-panneau',
        backdropClass: 'dialogue-fond',
        width: '640px',
        autoFocus: 'input[formcontrolname="statut"]:checked',
        restoreFocus: true,
        // Échap et le clic à côté passent par la fiche : les démarches déjà notées remontent à la page.
        disableClose: true,
      })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((resultat) => {
        if (!resultat) return;
        if (resultat.action === 'enregistre' || resultat.action === 'actualise') {
          this.favoris.update((liste) => liste?.map((f) => (f.id === resultat.favori.id ? resultat.favori : f)) ?? null);
          const { id, statut } = resultat.favori;
          this.resultat.update((r) => r && { ...r, entreprises: r.entreprises.map((e) => (e.favoriId === id ? { ...e, statut } : e)) });
          if (resultat.action === 'enregistre') this.notifications.succes('Fiche enregistrée.');
          return;
        }
        this.favoris.update((liste) => liste?.filter((f) => f.id !== resultat.id) ?? null);
        this.resultat.update((r) =>
          r && { ...r, entreprises: r.entreprises.map((e) => (e.favoriId === resultat.id ? { ...e, favoriId: null, statut: null, tendance: null } : e)) },
        );
        this.notifications.succes(`${favori.nom} n’est plus sous votre radar.`);
        // La carte de l'onglet « Mes entreprises » a disparu : le focus va au panneau plutôt que de se perdre.
        if (this.onglet() === 'favoris') {
          afterNextRender(() => this.hote.nativeElement.querySelector<HTMLElement>('#panneau-favoris')?.focus(), {
            injector: this.injecteur,
          });
        }
      });
  }

  /** Relations LinkedIn connues dans l'entreprise (clé en minuscules, pour ignorer la casse). */
  protected contactsDe(nom: string): ContactLinkedIn[] {
    return this.contactsParNom().get(nom.toLowerCase()) ?? [];
  }

  /** Contrat public récent de l'entreprise, s'il y en a un. */
  protected contratDe(nom: string): ContratPublic | null {
    return this.contratsParNom().get(nom.toLowerCase()) ?? null;
  }

  /** Date relative (« il y a 3 j ») de l'import des relations. */
  protected quand(date: string): string {
    return dateRelative(date);
  }

  /** Noms nouveaux pour un signal (dédoublonnés, au plus 200), aussitôt marqués comme demandés. */
  private nouveauxNoms(noms: readonly string[], dejaDemandes: Set<string>): string[] {
    const nouveaux = [...new Set(noms.map((n) => n.trim()).filter((n) => n && !dejaDemandes.has(n.toLowerCase())))].slice(0, 200);
    nouveaux.forEach((n) => dejaDemandes.add(n.toLowerCase()));
    return nouveaux;
  }

  /** Entreprises affichées dans les deux onglets. */
  private nomsAffiches(): string[] {
    return [...(this.resultat()?.entreprises.map((e) => e.nom) ?? []), ...(this.favoris()?.map((f) => f.nom) ?? [])];
  }

  /**
   * Signaux des entreprises affichées : relations LinkedIn et contrats publics récents. Chaque nom n'est demandé
   * qu'une fois par signal ; un signal indisponible n'empêche rien (requêtes silencieuses).
   */
  private chargerSignaux(noms: string[]): void {
    this.chargerContacts(noms);
    this.chargerContrats(noms);
  }

  /**
   * Relations LinkedIn des entreprises : seulement si des relations ont été importées. Tant que le résumé n'est pas
   * arrivé, rien n'est marqué comme demandé ; il redemande lui-même les entreprises affichées à son arrivée.
   */
  private chargerContacts(noms: readonly string[]): void {
    if (!this.resumeContacts()?.nombre) return;
    const nouveaux = this.nouveauxNoms(noms, this.nomsContacts);
    if (nouveaux.length === 0) return;
    const generation = this.generationContacts;
    this.service
      .contactsDans(nouveaux)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (liste) =>
          // Un import ou une suppression survenu pendant la requête rend la réponse périmée : on l'ignore.
          generation === this.generationContacts &&
          this.contactsParNom.update((carte) => {
            const copie = new Map(carte);
            liste.forEach((e) => copie.set(e.nom.toLowerCase(), e.contacts));
            return copie;
          }),
        // En cas d'échec, les noms redeviennent « à demander » pour un prochain essai.
        error: () => generation === this.generationContacts && nouveaux.forEach((n) => this.nomsContacts.delete(n.toLowerCase())),
      });
  }

  /** Oublie les relations affichées (après un import ou une suppression). */
  private oublierContacts(): void {
    this.generationContacts++;
    this.nomsContacts.clear();
    this.contactsParNom.set(new Map());
  }

  /**
   * Contrats publics récents des entreprises (une seule demande par nom). En cas d'échec, les noms sont oubliés
   * pour être redemandés au prochain affichage.
   */
  private chargerContrats(noms: readonly string[]): void {
    const nouveaux = this.nouveauxNoms(noms, this.nomsContrats);
    if (nouveaux.length === 0) return;
    this.service
      .contrats(nouveaux)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (signal) => {
          this.erreurContrats.set(signal.desactive ? null : signal.erreur);
          this.contratsParNom.update((carte) => {
            const copie = new Map(carte);
            // Seul le premier contrat de chaque entreprise est gardé, c'est lui que la carte affiche.
            signal.entreprises.forEach((e) => e.contrats[0] && copie.set(e.nom.toLowerCase(), e.contrats[0]));
            return copie;
          });
        },
        error: () => nouveaux.forEach((n) => this.nomsContrats.delete(n.toLowerCase())),
      });
  }

  /** Résumé des relations importées ; s'il y en a, les relations des entreprises déjà affichées sont demandées. */
  private chargerResumeContacts(): void {
    this.service
      .resumeContacts()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (resume) => {
          this.resumeContacts.set(resume);
          this.chargerContacts(this.nomsAffiches());
        },
        error: () => undefined,
      });
  }

  /** Ouvre le sélecteur de fichier caché après avoir effacé l'ancien message d'erreur. */
  protected choisirContacts(selecteur: HTMLInputElement): void {
    this.messageContacts.set(null);
    selecteur.click();
  }

  /** Importe Connections.csv puis redemande les relations des entreprises affichées. */
  protected fichierContacts(evenement: Event): void {
    const champ = evenement.target as HTMLInputElement;
    const fichier = champ.files?.[0];
    // Vider le champ permet de réimporter le même fichier ensuite (sinon « change » ne se déclenche pas).
    champ.value = '';
    if (!fichier) return;
    if (!fichier.name.toLowerCase().endsWith('.csv')) {
      this.messageContacts.set('Choisissez le fichier Connections.csv de votre export LinkedIn.');
      return;
    }
    this.importContacts.set(true);
    this.service
      .importerContacts(fichier, { silencieux: true })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (bilan) => {
          this.importContacts.set(false);
          this.notifications.succes(messageImport(bilan));
          // Le nombre est connu tout de suite : les relations sont redemandées sans attendre le résumé.
          this.resumeContacts.set({ nombre: bilan.nombreImportes, importeLeUtc: new Date().toISOString() });
          this.oublierContacts();
          this.chargerContacts(this.nomsAffiches());
        },
        error: (e: unknown) => {
          this.importContacts.set(false);
          this.messageContacts.set(e instanceof HttpErrorResponse ? messageErreur(e) : 'Le fichier n’a pas pu être importé.');
        },
      });
  }

  /**
   * Supprime toutes les relations importées, après confirmation ; Connections.csv peut être réimporté ensuite.
   */
  protected supprimerContacts(): void {
    const n = this.resumeContacts()?.nombre ?? 0;
    this.confirmation
      .confirmer({
        titre: 'Supprimer vos relations LinkedIn ?',
        message: `Les ${n} ${n > 1 ? 'relations importées seront supprimées' : 'relation importée sera supprimée'} de JobTracker. Vous pourrez réimporter Connections.csv à tout moment.`,
        libelleConfirmer: 'Supprimer',
        danger: true,
      })
      .pipe(
        filter(Boolean),
        switchMap(() => this.service.supprimerContacts()),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(() => {
        this.resumeContacts.set({ nombre: 0, importeLeUtc: null });
        this.oublierContacts();
        this.notifications.succes('Relations LinkedIn supprimées.');
      });
  }

  /** Vrai pendant l'ajout de cette entreprise aux favoris. */
  protected enAjout(nom: string): boolean {
    return this.ajoutsEnCours().has(nom);
  }

  /** Retire l'entreprise des ajouts en cours, que l'ajout ait réussi ou non. */
  private retirerAjout(nom: string): void {
    this.ajoutsEnCours.update((s) => {
      const copie = new Set(s);
      copie.delete(nom);
      return copie;
    });
  }
}

/** Dernière étape notée à la main (« CV envoyé, il y a 3 j »), pour la carte du favori. */
function derniereEtape(favori: EntrepriseRadar): string | null {
  const derniere = (favori.evenements ?? [])
    // Les changements de statut automatiques ne comptent pas : seules les étapes notées à la main.
    .filter((e) => !e.automatique)
    .reduce<EvenementRadar | null>((max, e) => (!max || e.survenuLeUtc > max.survenuLeUtc ? e : max), null);
  return derniere ? `${titreEtape(derniere)}, ${dateRelative(derniere.survenuLeUtc)}` : null;
}

/** « 312 relations LinkedIn importées (4 lignes ignorées). » */
export function messageImport(bilan: ImportContacts): string {
  const importees = `${bilan.nombreImportes} ${bilan.nombreImportes > 1 ? 'relations LinkedIn importées' : 'relation LinkedIn importée'}`;
  if (bilan.nombreIgnores === 0) return `${importees}.`;
  const ignorees = `${bilan.nombreIgnores} ${bilan.nombreIgnores > 1 ? 'lignes ignorées' : 'ligne ignorée'}, sans nom`;
  return `${importees} (${ignorees}).`;
}

/** Favori tel qu'il vient d'être créé, en attendant la liste relue depuis l'API. */
function favoriMinimal(id: string, resultat: ResultatRadar, ville: string | null, secteur: string | null): EntrepriseRadar {
  return {
    id,
    nom: resultat.nom,
    ville,
    secteur,
    siteCarrieres: null,
    statut: 'AContacter',
    contactNom: null,
    contactPoste: null,
    contactCourriel: null,
    contactLinkedIn: null,
    notes: null,
    offresActives: resultat.nombreOffres,
    tendance: null,
    offresVuesLeUtc: null,
    createdAtUtc: new Date().toISOString(),
    updatedAtUtc: null,
  };
}
