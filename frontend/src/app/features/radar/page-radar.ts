import { Dialog } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule } from '@angular/forms';

import { messageErreur } from '../../core/http/message-erreur';
import { CodeCnp, EntrepriseRadar, RechercheRadar, ResultatRadar } from '../../core/models/api.models';
import { StatutRadar } from '../../core/models/enums';
import { ServiceNotifications } from '../../core/notifications/service-notifications';
import { ServiceRadar } from '../../core/services/radar.service';
import { LIBELLES_STATUT_RADAR } from '../../shared/libelles';
import { Bouton } from '../../shared/ui/bouton';
import { EntetePage } from '../../shared/ui/entete-page';
import { EtatVide } from '../../shared/ui/etat-vide';
import { Icone } from '../../shared/ui/icone';
import { Onglet, Onglets } from '../../shared/ui/onglets';
import { Squelette } from '../../shared/ui/squelette';
import { LIBELLES_PAYS } from '../veilles/pays';
import { CarteEntrepriseRadar, CarteRadar } from './carte-entreprise-radar';
import { DialogueFicheRadar, ResultatFiche } from './dialogue-fiche-radar';
import { ORDRE_STATUTS } from './liens-radar';

/** Villes proposées dans le champ Région (saisie libre possible). */
export const VILLES_RADAR = [
  'Montréal', 'Laval', 'Longueuil', 'Terrebonne', 'Joliette', 'Repentigny', 'Mascouche', 'Saint-Jérôme',
  'Blainville', 'Boucherville', 'Brossard', 'Québec', 'Lévis', 'Trois-Rivières', 'Sherbrooke', 'Gatineau',
  'Drummondville', 'Saint-Hyacinthe', 'Granby', 'Saguenay', 'Rimouski',
];

/** Pays proposés dans la recherche (les plus utiles en premier). */
const PAYS_RADAR = ['ca', 'us', 'fr', 'be', 'ch', 'ma', 'ae', 'sa', 'qa'];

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
  private readonly dialogue = inject(Dialog);
  private readonly notifications = inject(ServiceNotifications);
  private readonly destroyRef = inject(DestroyRef);
  private readonly fb = inject(NonNullableFormBuilder);

  protected readonly villes = VILLES_RADAR;
  protected readonly pays = PAYS_RADAR.map((code) => ({ code, libelle: LIBELLES_PAYS[code] ?? code }));
  protected readonly libellesStatut = LIBELLES_STATUT_RADAR;

  /** Onglet affiché : « recherche » ou « favoris ». */
  protected readonly onglet = signal('recherche');
  protected readonly etat = signal<Etat>('attente');
  protected readonly erreur = signal<string | null>(null);
  protected readonly codesCnp = signal<CodeCnp[]>([]);
  protected readonly resultat = signal<RechercheRadar | null>(null);
  protected readonly favoris = signal<EntrepriseRadar[] | null>(null);
  protected readonly erreurFavoris = signal(false);
  protected readonly ajoutsEnCours = signal<ReadonlySet<string>>(new Set());
  protected readonly filtreStatut = signal<StatutRadar | 'tous'>('tous');

  protected readonly formulaire = this.fb.group({
    lieu: ['Montréal'],
    codeCnp: ['21232'],
    secteur: [''],
    pays: ['ca'],
  });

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
        },
      }));
  });

  constructor() {
    this.service.codesCnp().pipe(takeUntilDestroyed(this.destroyRef)).subscribe((codes) => this.codesCnp.set(codes));
    this.chargerFavoris();
  }

  protected chargerFavoris(): void {
    this.erreurFavoris.set(false);
    this.service
      .favoris()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ next: (favoris) => this.favoris.set(favoris), error: () => this.erreurFavoris.set(true) });
  }

  protected rechercher(): void {
    const v = this.formulaire.getRawValue();
    this.etat.set('recherche');
    this.erreur.set(null);
    this.service
      .rechercher(
        { lieu: v.lieu.trim() || null, pays: v.pays, secteur: v.secteur.trim() || null, codeCnp: v.codeCnp || null },
        { silencieux: true },
      )
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (resultat) => {
          this.resultat.set(resultat);
          this.etat.set('resultats');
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

  protected garder(resultat: ResultatRadar): void {
    const v = this.formulaire.getRawValue();
    this.ajoutsEnCours.update((s) => new Set(s).add(resultat.nom));
    this.service
      .ajouterFavori({
        nom: resultat.nom,
        ville: resultat.lieux[0] ?? (v.lieu.trim() || null),
        secteur: v.secteur.trim() || null,
        offresActives: resultat.nombreOffres,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ id }) => {
          this.retirerAjout(resultat.nom);
          this.resultat.update((r) =>
            r && {
              ...r,
              entreprises: r.entreprises.map((e) => (e.nom === resultat.nom ? { ...e, favoriId: id, statut: e.statut ?? 'AContacter' } : e)),
            },
          );
          this.chargerFavoris();
          this.notifications.succes(`${resultat.nom} est sous votre radar.`);
        },
        error: () => this.retirerAjout(resultat.nom),
      });
  }

  /** Ouvre la fiche du favori ; la liste et les résultats suivent ce qui y a été fait. */
  protected ouvrirFiche(id: string | null): void {
    const favori = this.favoris()?.find((f) => f.id === id);
    if (!favori) return;
    this.dialogue
      .open<ResultatFiche, EntrepriseRadar>(DialogueFicheRadar, {
        data: favori,
        ariaLabelledBy: 'titre-fiche-radar',
        panelClass: 'dialogue-panneau',
        backdropClass: 'dialogue-fond',
        width: '640px',
        autoFocus: '#fiche-statut',
        restoreFocus: true,
      })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((resultat) => {
        if (!resultat) return;
        if (resultat.action === 'enregistre') {
          this.favoris.update((liste) => liste?.map((f) => (f.id === resultat.favori.id ? resultat.favori : f)) ?? null);
          this.notifications.succes('Fiche enregistrée.');
        } else {
          this.favoris.update((liste) => liste?.filter((f) => f.id !== resultat.id) ?? null);
          this.resultat.update((r) =>
            r && { ...r, entreprises: r.entreprises.map((e) => (e.favoriId === resultat.id ? { ...e, favoriId: null, statut: null, tendance: null } : e)) },
          );
          this.notifications.succes(`${favori.nom} est retirée du radar.`);
        }
      });
  }

  protected enAjout(nom: string): boolean {
    return this.ajoutsEnCours().has(nom);
  }

  private retirerAjout(nom: string): void {
    this.ajoutsEnCours.update((s) => {
      const copie = new Set(s);
      copie.delete(nom);
      return copie;
    });
  }
}
