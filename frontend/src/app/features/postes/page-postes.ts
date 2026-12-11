import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { switchMap } from 'rxjs';

import { messageErreur } from '../../core/http/message-erreur';
import { CodeCnp, PosteTrouve, RecherchePostes } from '../../core/models/api.models';
import { ServiceNotifications } from '../../core/notifications/service-notifications';
import { ServiceEntreprises } from '../../core/services/entreprises.service';
import { SOURCE_EXEMPLE } from '../../core/services/offres-suggerees.service';
import { ServicePostes } from '../../core/services/postes.service';
import { ServiceRadar } from '../../core/services/radar.service';
import { dateRelative, depuisDateIso } from '../../shared/dates';
import { LIBELLES_MODE_TRAVAIL } from '../../shared/libelles';
import { correspond, normaliser, pluriel } from '../../shared/texte';
import { Badge } from '../../shared/ui/badge';
import { Bouton } from '../../shared/ui/bouton';
import { EntetePage } from '../../shared/ui/entete-page';
import { EtatVide } from '../../shared/ui/etat-vide';
import { Icone } from '../../shared/ui/icone';
import { Squelette } from '../../shared/ui/squelette';
import { ExecutionCreation, ServiceCreationCandidature } from '../candidatures/creation/service-creation-candidature';
import { libelleSalaire } from '../offres-suggerees/offres-suggerees';
import { PROVINCES, nomProvince } from './provinces';

type Etat = 'attente' | 'recherche' | 'resultats' | 'erreur';

/** Postes affichés d'abord, puis à chaque « Afficher plus ». */
const TRANCHE = 30;

/** Site de chaque source, dont les conditions d'utilisation demandent la mention. */
const SITES_SOURCES: Readonly<Record<string, string>> = { Adzuna: 'https://www.adzuna.ca', Jooble: 'https://ca.jooble.org' };

/**
 * Recherche de postes au Canada, par métier (code CNP) et mots-clés, dans une province ou dans toutes.
 * Les résultats ne sont pas enregistrés : on ajoute à ses candidatures ceux qui valent la peine.
 */
@Component({
  selector: 'app-page-postes',
  imports: [Badge, Bouton, EntetePage, EtatVide, Icone, ReactiveFormsModule, RouterLink, Squelette],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './page-postes.html',
  styleUrl: './page-postes.scss',
})
export class PagePostes {
  private readonly service = inject(ServicePostes);
  private readonly entreprises = inject(ServiceEntreprises);
  private readonly creation = inject(ServiceCreationCandidature);
  private readonly notifications = inject(ServiceNotifications);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly provinces = PROVINCES;
  protected readonly nomProvince = nomProvince;
  protected readonly sites = SITES_SOURCES;
  protected readonly sourceExemple = SOURCE_EXEMPLE;
  protected readonly libellesMode = LIBELLES_MODE_TRAVAIL;

  protected readonly codesCnp = signal<CodeCnp[]>([]);
  protected readonly etat = signal<Etat>('attente');
  protected readonly erreur = signal('');
  /** Recherche lancée sans métier ni mots-clés. */
  protected readonly critereManquant = signal(false);
  protected readonly resultat = signal<RecherchePostes | null>(null);
  /** La recherche affichée couvrait tout le pays (le sélecteur a pu changer depuis). */
  protected readonly toutLePays = signal(true);
  /** Filtres appliqués aux résultats, sans nouvelle recherche. */
  protected readonly filtreProvince = signal<string | null>(null);
  protected readonly filtreTexte = signal('');
  private readonly limite = signal(TRANCHE);
  /** Ajout en cours (clés des postes) et candidatures créées (clé → identifiant). */
  protected readonly enAjout = signal<ReadonlySet<string>>(new Set());
  protected readonly ajoutes = signal<ReadonlyMap<string, string>>(new Map());
  /** Ajouts interrompus : réessayer reprend là où ça a bloqué, sans créer l'offre en double. */
  private readonly executions = new Map<string, ExecutionCreation>();

  protected readonly formulaire = inject(NonNullableFormBuilder).group({
    motsCles: [''],
    codeCnp: [''],
    province: [''],
  });

  /** Provinces présentes dans les résultats, avec leur nombre de postes. */
  protected readonly decompte = computed(() => {
    const postes = this.resultat()?.postes ?? [];
    return PROVINCES.map((p) => ({ ...p, nombre: postes.filter((o) => o.province === p.code).length })).filter((p) => p.nombre > 0);
  });

  protected readonly filtres = computed(() => {
    const province = this.filtreProvince();
    const texte = this.filtreTexte();
    return (this.resultat()?.postes ?? []).filter(
      (p) => (!province || p.province === province) && correspond(texte, p.titre, p.entreprise, p.lieu, p.extrait),
    );
  });

  protected readonly affiches = computed(() =>
    this.filtres()
      .slice(0, this.limite())
      .map((poste) => ({ poste, quand: quand(poste), salaire: salaire(poste) })),
  );
  protected readonly restants = computed(() => Math.max(0, this.filtres().length - this.limite()));
  protected readonly bilan = computed(() => pluriel(this.filtres().length, 'poste'));

  /** Annonce aux lecteurs d'écran. */
  protected readonly annonce = computed(() => {
    switch (this.etat()) {
      case 'recherche':
        return 'Recherche en cours…';
      case 'resultats':
        return this.filtres().length === 0 ? 'Aucun poste trouvé.' : `${this.bilan()}.`;
      default:
        return '';
    }
  });

  constructor() {
    inject(ServiceRadar)
      .codesCnp()
      .pipe(takeUntilDestroyed())
      .subscribe((codes) => this.codesCnp.set(codes));
  }

  protected rechercher(): void {
    if (this.etat() === 'recherche') return;
    const v = this.formulaire.getRawValue();
    const criteres = { province: v.province || null, codeCnp: v.codeCnp || null, motsCles: v.motsCles.trim() || null };
    this.critereManquant.set(!criteres.codeCnp && !criteres.motsCles);
    if (this.critereManquant()) return;

    this.etat.set('recherche');
    this.filtrerProvince(null);
    this.filtreTexte.set('');
    this.service
      .rechercher(criteres, { silencieux: true })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (resultat) => {
          this.resultat.set(resultat);
          this.toutLePays.set(!criteres.province);
          this.etat.set('resultats');
        },
        error: (e: unknown) => {
          this.erreur.set(e instanceof HttpErrorResponse ? messageErreur(e) : 'Une erreur inattendue est survenue.');
          this.etat.set('erreur');
        },
      });
  }

  protected filtrerProvince(code: string | null): void {
    this.filtreProvince.set(code);
    this.limite.set(TRANCHE);
  }

  protected filtrerTexte(evenement: Event): void {
    this.filtreTexte.set((evenement.target as HTMLInputElement).value);
    this.limite.set(TRANCHE);
  }

  protected afficherPlus(): void {
    this.limite.update((n) => n + TRANCHE);
  }

  /** Crée la candidature (entreprise, offre, analyse, score) sans quitter les résultats. */
  protected ajouter(poste: PosteTrouve): void {
    if (this.enAjout().has(poste.cle)) return;
    this.enAjout.update((s) => new Set(s).add(poste.cle));
    const execution = this.executions.get(poste.cle) ?? this.creation.nouvelleExecution();
    this.executions.set(poste.cle, execution);
    const nom = poste.entreprise ?? 'Entreprise non précisée';

    this.entreprises
      .lister()
      .pipe(
        switchMap((liste) => {
          const connue = liste.find((e) => normaliser(e.nom) === normaliser(nom));
          return execution.executer({
            entreprise: connue ? { id: connue.id, nom: connue.nom } : { id: null, nom },
            titre: poste.titre.slice(0, 200),
            description: poste.extrait.trim() || poste.titre,
            url: poste.url,
            localisation: poste.lieu?.slice(0, 200) ?? nomProvince(poste.province),
            typeEmploi: 'TempsPlein',
            modeTravail: poste.modeTravail ?? 'Presentiel',
          });
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: ({ candidatureId, avertissements }) => {
          this.finAjout(poste.cle);
          this.executions.delete(poste.cle);
          this.ajoutes.update((m) => new Map(m).set(poste.cle, candidatureId));
          if (avertissements.length > 0) {
            this.notifications.avertissement(`Candidature créée. ${avertissements.join(' ')}`);
          } else {
            this.notifications.succes('Poste ajouté à vos candidatures.');
          }
        },
        error: (e: unknown) => {
          this.finAjout(poste.cle);
          // Une erreur HTTP (liste des entreprises) est déjà signalée par l'intercepteur.
          if (!(e instanceof HttpErrorResponse)) {
            this.notifications.erreur(e instanceof Error ? e.message : 'L’ajout a échoué.');
          }
        },
      });
  }

  private finAjout(cle: string): void {
    this.enAjout.update((s) => new Set([...s].filter((c) => c !== cle)));
  }
}

function quand(poste: PosteTrouve): string | null {
  const date = depuisDateIso(poste.datePublication);
  if (!date) return null;
  // Une date sans heure : « il y a 3 h » devient « aujourd'hui ».
  const texte = dateRelative(date);
  return /\b(min|h)$|instant/.test(texte) ? 'aujourd’hui' : texte;
}

function salaire(poste: PosteTrouve): string | null {
  return libelleSalaire({ minimum: poste.salaireMin, maximum: poste.salaireMax, devise: 'CAD' });
}
