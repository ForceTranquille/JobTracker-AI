import { Dialog } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { catchError, of } from 'rxjs';

import { Diplome, FonctionPublique, OffreFonctionPublique, PieceDiplome } from '../../core/models/api.models';
import { StatutOffrePublique } from '../../core/models/enums';
import { ServiceNotifications } from '../../core/notifications/service-notifications';
import { ServiceDiplomes } from '../../core/services/diplomes.service';
import { ServiceFonctionPublique } from '../../core/services/fonction-publique.service';
import { LIBELLES_NIVEAU_SCOLAIRE, LIBELLES_TYPE_PIECE, LIBELLES_VERDICT } from '../../shared/libelles';
import { correspond, pluriel } from '../../shared/texte';
import { Badge } from '../../shared/ui/badge';
import { Bouton } from '../../shared/ui/bouton';
import { EntetePage } from '../../shared/ui/entete-page';
import { EtatVide } from '../../shared/ui/etat-vide';
import { Icone } from '../../shared/ui/icone';
import { Onglet as OngletUi, Onglets } from '../../shared/ui/onglets';
import { ServiceConfirmation } from '../../shared/ui/service-confirmation';
import { Squelette } from '../../shared/ui/squelette';
import { telecharger } from '../candidatures/detail/export-cv';
import { DialogueOffrePublique, DonneesDialogueOffrePublique } from './dialogue-offre-publique';
import { ImportAlerte } from './import-alerte';
import { Onglet, dateCourte, echeance, ongletDe, tonVerdict } from './fonction-publique';

type Etat = 'chargement' | 'pret' | 'erreur';

/**
 * Plateforme officielle des offres de la fonction publique du Québec (le même domaine que les liens des alertes).
 * Ouverte dans un nouvel onglet : JobTracker ne lit pas ce site, il s'y rend avec l'utilisateur.
 */
export const ADRESSE_EMPLOIS_EN_LIGNE = 'https://emplois.carrieres.gouv.qc.ca/';

/**
 * Offres de la fonction publique du Québec : chacune porte un badge d'admissibilité calculé d'après les diplômes,
 * la raison en une ligne et un compte à rebours. Les offres à faire sont classées par priorité ; celles dont
 * l'inscription est terminée passent seules dans l'archive.
 */
@Component({
  selector: 'app-page-fonction-publique',
  imports: [Badge, Bouton, EntetePage, EtatVide, Icone, ImportAlerte, Onglets, RouterLink, Squelette],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './page-fonction-publique.html',
  styleUrl: './page-fonction-publique.scss',
})
export class PageFonctionPublique {
  private readonly service = inject(ServiceFonctionPublique);
  private readonly serviceDiplomes = inject(ServiceDiplomes);
  private readonly dialogue = inject(Dialog);
  private readonly notifications = inject(ServiceNotifications);
  private readonly confirmation = inject(ServiceConfirmation);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly libellesVerdict = LIBELLES_VERDICT;
  protected readonly libellesNiveau = LIBELLES_NIVEAU_SCOLAIRE;
  protected readonly libellesPiece = LIBELLES_TYPE_PIECE;
  protected readonly tonVerdict = tonVerdict;
  protected readonly echeance = echeance;
  protected readonly dateCourte = dateCourte;

  protected readonly etat = signal<Etat>('chargement');
  protected readonly donnees = signal<FonctionPublique | null>(null);
  /** Diplômes et leurs pièces, proposés dans « Pièces à joindre ». */
  protected readonly diplomes = signal<Diplome[]>([]);
  protected readonly ongletActif = signal<Onglet>('aFaire');
  /** Offre dont une action est en cours. */
  protected readonly occupe = signal<string | null>(null);
  /** Texte de la recherche : titre, organisme, corps d'emploi, lieu ou numéro d'offre. */
  protected readonly recherche = signal('');
  /** N'afficher que les offres où l'utilisateur est admissible. */
  protected readonly admissiblesSeulement = signal(false);
  protected readonly adresseEmploisEnLigne = ADRESSE_EMPLOIS_EN_LIGNE;

  /** Un filtre est actif : les compteurs des onglets et les états vides en tiennent compte. */
  protected readonly filtreActif = computed(() => this.recherche().trim() !== '' || this.admissiblesSeulement());

  /** Offres qui passent la recherche et le filtre d'admissibilité, dans l'ordre de priorité de l'API. */
  private readonly filtrees = computed(() => (this.donnees()?.offres ?? []).filter((o) => this.passeLesFiltres(o)));

  private readonly parOnglet = computed(() => {
    const groupes: Record<Onglet, OffreFonctionPublique[]> = { aFaire: [], envoyees: [], archives: [] };
    for (const o of this.filtrees()) groupes[ongletDe(o)].push(o);
    return groupes;
  });

  /**
   * Rang de priorité de chaque offre à faire, calculé sur la liste complète : une recherche ne renumérote pas
   * (la 2e priorité reste « 2 » même si elle est la seule affichée).
   */
  protected readonly rangs = computed(() => {
    const rangs = new Map<string, number>();
    (this.donnees()?.offres ?? []).filter((o) => ongletDe(o) === 'aFaire').forEach((o, i) => rangs.set(o.id, i + 1));
    return rangs;
  });

  /** Nombre d'offres qui correspondent, tous onglets confondus (pour l'état vide d'un onglet filtré). */
  protected readonly nombreFiltrees = computed(() => this.filtrees().length);

  /** « 2 offres sur 9 » pendant une recherche ; vide sinon. */
  protected readonly resumeFiltre = computed(() => {
    if (!this.filtreActif()) return '';
    const total = this.donnees()?.offres.length ?? 0;
    return `${pluriel(this.filtrees().length, 'offre')} sur ${total}`;
  });

  protected readonly offres = computed(() => this.parOnglet()[this.ongletActif()]);

  protected readonly onglets = computed<OngletUi[]>(() => [
    { id: 'aFaire', libelle: 'À faire', compteur: this.parOnglet().aFaire.length },
    { id: 'envoyees', libelle: 'Envoyées', compteur: this.parOnglet().envoyees.length },
    { id: 'archives', libelle: 'Archives', compteur: this.parOnglet().archives.length },
  ]);

  /** Pièces jointes de tous les diplômes, pour les joindre à une candidature. */
  protected readonly pieces = computed(() =>
    this.diplomes().flatMap((d) => d.pieces.map((p) => ({ diplome: d, piece: p }))),
  );

  /** Résumé du profil sous le titre : niveau reconnu et expérience. */
  protected readonly profil = computed(() => {
    const d = this.donnees();
    if (!d) return '';
    const niveau = d.niveauReconnu ? this.libellesNiveau[d.niveauReconnu] : 'aucun diplôme reconnu';
    return `Niveau reconnu : ${niveau} · ${pluriel(d.anneesExperience, 'an')} d’expérience`;
  });

  constructor() {
    this.charger();
  }

  protected charger(): void {
    this.service
      .lister({ silencieux: true })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (d) => {
          this.donnees.set(d);
          this.etat.set('pret');
        },
        error: () => this.etat.set('erreur'),
      });
    // Les pièces sont un plus : leur échec ne bloque pas la page.
    this.serviceDiplomes
      .lister({ silencieux: true })
      .pipe(
        catchError(() => of(null)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((dossier) => this.diplomes.set(dossier?.diplomes ?? []));
  }

  protected saisirRecherche(evenement: Event): void {
    this.recherche.set((evenement.target as HTMLInputElement).value);
  }

  protected definirAdmissibles(evenement: Event): void {
    this.admissiblesSeulement.set((evenement.target as HTMLInputElement).checked);
  }

  /** Vrai si l'offre répond à la recherche et au filtre d'admissibilité en cours. */
  private passeLesFiltres(o: OffreFonctionPublique): boolean {
    return (
      (!this.admissiblesSeulement() || o.verdict === 'Admissible') &&
      correspond(this.recherche(), o.titre, o.organisme, o.corps.libelle, o.lieu, o.numeroOffre)
    );
  }

  /** Retire la recherche et le filtre d'admissibilité. */
  protected effacerFiltres(): void {
    this.recherche.set('');
    this.admissiblesSeulement.set(false);
  }

  protected changerOnglet(id: string): void {
    this.ongletActif.set(id as Onglet);
  }

  protected ajouter(): void {
    this.ouvrirFiche({ corps: this.donnees()?.corps ?? [] });
  }

  protected modifier(offre: OffreFonctionPublique): void {
    this.ouvrirFiche({ corps: this.donnees()?.corps ?? [], offre });
  }

  private ouvrirFiche(donnees: DonneesDialogueOffrePublique): void {
    this.dialogue
      .open<OffreFonctionPublique, DonneesDialogueOffrePublique>(DialogueOffrePublique, {
        data: donnees,
        ariaLabelledBy: 'titre-dialogue-offre-publique',
        panelClass: 'dialogue-panneau',
        backdropClass: 'dialogue-fond',
        width: '640px',
        autoFocus: '#offre-titre',
        restoreFocus: true,
      })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((offre) => {
        if (!offre) return;
        // Une offre ajoutée ou modifiée ne doit pas disparaître derrière une recherche en cours.
        if (!this.passeLesFiltres(offre)) this.effacerFiltres();
        this.remplacer(offre);
        this.notifications.succes(donnees.offre ? 'Offre enregistrée.' : `Offre ajoutée : ${this.libellesVerdict[offre.verdict].toLowerCase()}.`);
      });
  }

  protected changerStatut(offre: OffreFonctionPublique, statut: StatutOffrePublique): void {
    if (this.occupe()) return;
    this.occupe.set(offre.id);
    this.service
      .changerStatut(offre.id, statut)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (maj) => {
          this.occupe.set(null);
          this.remplacer(maj);
          const message =
            statut === 'CandidatureEnvoyee'
              ? 'Candidature notée : l’offre passe dans « Envoyées ».'
              : statut === 'Ecartee'
                ? 'Offre écartée : elle passe dans les archives.'
                : 'Offre remise à faire.';
          this.notifications.succes(message);
        },
        error: () => this.occupe.set(null),
      });
  }

  protected supprimer(offre: OffreFonctionPublique): void {
    this.confirmation
      .confirmer({
        titre: 'Supprimer cette offre ?',
        message: `« ${offre.titre} » (${offre.organisme}) sera retirée de JobTracker.`,
        libelleConfirmer: 'Supprimer',
        danger: true,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((ok) => {
        if (!ok) return;
        this.service
          .supprimer(offre.id)
          .pipe(takeUntilDestroyed(this.destroyRef))
          .subscribe(() => {
            this.donnees.update((d) => d && { ...d, offres: d.offres.filter((o) => o.id !== offre.id) });
            this.notifications.succes('Offre supprimée.');
          });
      });
  }

  /** Offres arrivées par une alerte : elles rejoignent la liste, triées par priorité. */
  protected alerteImportee(offres: OffreFonctionPublique[]): void {
    for (const offre of offres) this.remplacer(offre);
    this.effacerFiltres();
    this.ongletActif.set('aFaire');
  }

  protected ouvrirPiece(diplome: Diplome, piece: PieceDiplome): void {
    this.serviceDiplomes
      .telechargerPiece(diplome.id, piece.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((blob) => telecharger(blob, piece.nomFichier));
  }

  /** Remplace (ou ajoute) l'offre, puis retrie les offres à faire par priorité. */
  private remplacer(offre: OffreFonctionPublique): void {
    this.donnees.update((d) => {
      if (!d) return d;
      const autres = d.offres.filter((o) => o.id !== offre.id);
      const offres = [...autres, offre].sort(
        (a, b) => b.priorite - a.priorite || (a.joursRestants ?? 9999) - (b.joursRestants ?? 9999),
      );
      return { ...d, offres };
    });
  }
}
