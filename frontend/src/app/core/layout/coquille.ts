import { A11yModule } from '@angular/cdk/a11y';
import { BreakpointObserver } from '@angular/cdk/layout';
import { DOCUMENT } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  Injector,
  afterNextRender,
  computed,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRouteSnapshot, NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter, map } from 'rxjs';

import { Bouton } from '../../shared/ui/bouton';
import { Icone } from '../../shared/ui/icone';
import { NomIcone } from '../../shared/ui/icones';
import { libelleNavigation } from '../../features/offres-suggerees/offres-suggerees';
import { ServiceNouvelleCandidature } from '../actions/service-nouvelle-candidature';
import { ServiceAuthentification } from '../auth/service-authentification';
import { ServicePalette } from '../palette/service-palette';
import { ServiceOffresSuggerees } from '../services/offres-suggerees.service';
import { PreferenceTheme, ServiceTheme } from '../theme/service-theme';
import { ecrireLocal, lireLocal } from '../theme/stockage-local';
import { ServiceEntete } from './service-entete';

interface LienNavigation {
  chemin: string;
  libelle: string;
  icone: NomIcone;
  /** Pastille de compteur (offres suggérées nouvelles) ; absente si 0 ou inconnue. */
  pastille?: number | null;
  /** Nom accessible complet, s'il diffère du libellé (« Offres suggérées, 12 nouvelles »). */
  nomAccessible?: string;
}

/** Données de route lues par la coquille. */
export interface DonneesRouteCoquille {
  /** Section parente affichée dans le fil d'Ariane (pages de détail). */
  section?: { libelle: string; lien: string };
  /** Contenu sur toute la largeur (Kanban). */
  pleineLargeur?: boolean;
}

interface ElementFil {
  libelle: string;
  lien?: string;
}

const CLE_REPLI = 'jobtracker.navigation-repliee';
const REQUETE_MOBILE = '(max-width: 767.98px)';

/**
 * Coquille de l'application connectée : barre latérale repliable (tiroir sur mobile), barre haute
 * (fil d'Ariane, recherche Ctrl/⌘ + K, « Nouvelle candidature ») et zone principale.
 * Après chaque navigation, le focus passe au titre de la page (ou à <main>) pour les lecteurs d'écran.
 */
@Component({
  selector: 'app-coquille',
  imports: [A11yModule, RouterOutlet, RouterLink, RouterLinkActive, Bouton, Icone],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './coquille.html',
  styleUrl: './coquille.scss',
  host: { '(document:keydown)': 'raccourci($event)' },
})
export class Coquille {
  private readonly auth = inject(ServiceAuthentification);
  private readonly router = inject(Router);
  private readonly injecteur = inject(Injector);
  private readonly document = inject(DOCUMENT);
  private readonly entete = inject(ServiceEntete);
  protected readonly theme = inject(ServiceTheme);
  protected readonly palette = inject(ServicePalette);
  protected readonly nouvelleCandidature = inject(ServiceNouvelleCandidature);
  private readonly offresSuggerees = inject(ServiceOffresSuggerees);

  private readonly barre = viewChild.required<ElementRef<HTMLElement>>('barre');
  private readonly boutonMenu = viewChild('boutonMenu', { read: ElementRef<HTMLElement> });

  protected readonly estMobile = toSignal(
    inject(BreakpointObserver)
      .observe(REQUETE_MOBILE)
      .pipe(map((etat) => etat.matches)),
    { initialValue: false },
  );
  protected readonly replie = signal(lireLocal(CLE_REPLI) === 'oui');
  protected readonly tiroirOuvert = signal(false);

  private readonly route = signal<ActivatedRouteSnapshot | null>(null);
  protected readonly pleineLargeur = computed(() => !!this.donnees()?.pleineLargeur);
  protected readonly fil = computed<ElementFil[]>(() => {
    const route = this.route();
    const titre = route?.title ?? '';
    const section = this.donnees()?.section;
    return section ? [section, { libelle: this.entete.courant() ?? titre }] : [{ libelle: titre }];
  });

  protected readonly liens = computed<LienNavigation[]>(() => {
    const nouvelles = this.offresSuggerees.resume()?.nombreNouvelles ?? null;
    return [
      { chemin: '/tableau-de-bord', libelle: 'Tableau de bord', icone: 'tableauDeBord' },
      { chemin: '/candidatures', libelle: 'Candidatures', icone: 'candidatures' },
      { chemin: '/offres', libelle: 'Offres', icone: 'offres' },
      {
        chemin: '/offres-suggerees',
        libelle: 'Offres suggérées',
        icone: 'suggestions',
        pastille: nouvelles,
        nomAccessible: libelleNavigation(nouvelles),
      },
      { chemin: '/veilles', libelle: 'Veilles', icone: 'veilles' },
      { chemin: '/radar', libelle: 'Radar d’embauche', icone: 'cible' },
      { chemin: '/competences', libelle: 'Compétences à apprendre', icone: 'apprendre' },
      { chemin: '/profil', libelle: 'Profil', icone: 'profil' },
    ];
  });

  protected readonly optionsTheme: { valeur: PreferenceTheme; libelle: string; icone: NomIcone }[] = [
    { valeur: 'systeme', libelle: 'Thème du système', icone: 'systeme' },
    { valeur: 'clair', libelle: 'Thème clair', icone: 'clair' },
    { valeur: 'sombre', libelle: 'Thème sombre', icone: 'sombre' },
  ];

  private readonly estMac = /Mac|iPhone|iPad/i.test(globalThis.navigator?.platform ?? '');
  protected readonly toucheModif = this.estMac ? '⌘' : 'Ctrl';
  protected readonly toucheModifLongue = this.estMac ? 'Commande' : 'Contrôle';

  constructor() {
    // Pastille « Offres suggérées » : chargée une fois ; la page et les actions la tiennent à jour.
    this.offresSuggerees.rafraichirResume();
    this.route.set(this.routeProfonde());
    let cheminPrecedent: string | null = null;
    this.router.events
      .pipe(
        filter((e): e is NavigationEnd => e instanceof NavigationEnd),
        takeUntilDestroyed(),
      )
      .subscribe((e) => {
        // Seuls les changements de page comptent : une navigation qui ne change que les paramètres
        // (?q=…, ?vue=liste, ?detail=…) garde le focus là où il est (champ de filtre, panneau latéral).
        const chemin = e.urlAfterRedirects.split(/[?#]/)[0];
        if (chemin === cheminPrecedent) {
          return;
        }
        this.entete.effacer();
        this.route.set(this.routeProfonde());
        this.tiroirOuvert.set(false);
        if (cheminPrecedent !== null) {
          this.focaliserTitre();
        }
        cheminPrecedent = chemin;
      });
  }

  private donnees(): DonneesRouteCoquille | undefined {
    return this.route()?.data as DonneesRouteCoquille | undefined;
  }

  protected raccourci(evenement: KeyboardEvent): void {
    if ((evenement.ctrlKey || evenement.metaKey) && !evenement.altKey && evenement.key.toLowerCase() === 'k') {
      evenement.preventDefault();
      this.palette.basculer();
    }
  }

  protected allerAuContenu(evenement: Event): void {
    evenement.preventDefault();
    this.document.getElementById('contenu')?.focus();
  }

  protected basculerRepli(): void {
    this.replie.update((v) => !v);
    ecrireLocal(CLE_REPLI, this.replie() ? 'oui' : 'non');
  }

  protected ouvrirTiroir(): void {
    this.tiroirOuvert.set(true);
    afterNextRender(() => this.barre().nativeElement.querySelector<HTMLElement>('a.lien')?.focus(), {
      injector: this.injecteur,
    });
  }

  protected fermerTiroir(): void {
    if (!this.tiroirOuvert()) {
      return;
    }
    this.tiroirOuvert.set(false);
    this.boutonMenu()?.nativeElement.focus();
  }

  protected fermerTiroirSiMobile(): void {
    if (this.estMobile()) {
      this.tiroirOuvert.set(false);
    }
  }

  protected deconnexion(): void {
    this.auth.deconnexion();
  }

  private routeProfonde(): ActivatedRouteSnapshot | null {
    let route: ActivatedRouteSnapshot | null = this.router.routerState.snapshot.root;
    while (route?.firstChild) {
      route = route.firstChild;
    }
    return route;
  }

  private focaliserTitre(): void {
    afterNextRender(
      () => {
        const main = this.document.getElementById('contenu');
        const titre = main?.querySelector<HTMLElement>('[data-titre-page]');
        (titre ?? main)?.focus({ preventScroll: true });
      },
      { injector: this.injecteur },
    );
  }
}
