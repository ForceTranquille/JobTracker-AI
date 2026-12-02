import { HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { Observable, catchError, concatMap, defer, map, of, tap, throwError } from 'rxjs';

import { messageErreur } from '../../../core/http/message-erreur';
import { CreerOffreEmploiRequete } from '../../../core/models/api.models';
import { ModeTravail, TypeEmploi } from '../../../core/models/enums';
import { ServiceCandidatures } from '../../../core/services/candidatures.service';
import { ServiceEntreprises } from '../../../core/services/entreprises.service';
import { ServiceOffresEmploi } from '../../../core/services/offres-emploi.service';

/** Étapes de « Créer et analyser », dans l'ordre où elles s'exécutent. */
export type CleEtape = 'entreprise' | 'offre' | 'analyse' | 'candidature' | 'score';
/**
 * État d'une étape tel qu'affiché dans la liste de progression.
 * « ignoree » : entreprise déjà existante, rien à créer. « avertissement » : étape facultative ratée sans bloquer la suite.
 */
export type EtatEtape = 'attente' | 'enCours' | 'reussie' | 'ignoree' | 'avertissement' | 'echec';

/** Libellés des étapes, dans l'ordre d'affichage de la progression. */
export const ETAPES: readonly { cle: CleEtape; libelle: string }[] = [
  { cle: 'entreprise', libelle: 'Entreprise' },
  { cle: 'offre', libelle: 'Offre d’emploi' },
  { cle: 'analyse', libelle: 'Analyse IA des compétences' },
  { cle: 'candidature', libelle: 'Candidature' },
  { cle: 'score', libelle: 'Score de correspondance' },
];

/** Entreprise choisie dans la liste (id) ou saisie (nom, créée au besoin). */
export type ChoixEntreprise = { id: string; nom: string } | { id: null; nom: string };

/** Ce que l'utilisateur a saisi dans le dialogue. Les textes sont nettoyés (trim) au moment de l'envoi. */
export interface EntreeCreation {
  entreprise: ChoixEntreprise;
  titre: string;
  description: string;
  url: string | null;
  localisation: string | null;
  typeEmploi: TypeEmploi;
  modeTravail: ModeTravail;
}

/** Identifiants obtenus à la fin, pour ouvrir la candidature, et avertissements à montrer à l'utilisateur. */
export interface ResultatCreation {
  candidatureId: string;
  offreId: string;
  /** Étapes facultatives échouées (analyse, score) : la candidature existe quand même. */
  avertissements: string[];
}

/** Échec d'une étape bloquante (entreprise, offre, candidature). */
export class EchecCreation extends Error {
  constructor(
    readonly etape: CleEtape,
    message: string,
  ) {
    super(message);
  }
}

/** Messages d'avertissement des étapes facultatives. Ils disent quoi faire ensuite, pas seulement ce qui a raté. */
export const AVERTISSEMENT_ANALYSE = 'Analyse IA indisponible, vous pourrez la relancer depuis l’offre.';
export const AVERTISSEMENT_SCORE = 'Score non calculé, vous pourrez le recalculer depuis la candidature.';

/** Toutes les étapes en attente au départ. */
const ETATS_INITIAUX: Record<CleEtape, EtatEtape> = {
  entreprise: 'attente',
  offre: 'attente',
  analyse: 'attente',
  candidature: 'attente',
  score: 'attente',
};

/**
 * Une exécution de « Créer et analyser » :
 *   POST /api/entreprises (si nouvelle) → POST /api/offres-emploi → POST …/analyse
 *   → POST /api/candidatures → POST …/score
 * L'analyse et le score sont facultatifs : leur échec (503 de l'IA, profil absent…) devient un
 * avertissement et la création continue. Un échec bloquant s'arrête là ; relancer « executer »
 * reprend à l'étape échouée sans recréer ce qui existe déjà (pas de doublon d'entreprise ni d'offre).
 */
export class ExecutionCreation {
  /** État de chaque étape, lu directement par le gabarit pour la liste de progression. */
  readonly etats = signal<Record<CleEtape, EtatEtape>>({ ...ETATS_INITIAUX });

  /** Identifiants obtenus en cours de route. Ils survivent à un échec pour que la reprise réutilise ce qui existe. */
  private entrepriseId: string | null = null;
  private offreId: string | null = null;
  private candidatureId: string | null = null;
  /** Étapes terminées (réussies, ignorées ou en avertissement) : on ne les rejoue jamais à la reprise. */
  private readonly faites = new Set<CleEtape>();
  private readonly avertissements: string[] = [];

  constructor(
    private readonly entreprises: ServiceEntreprises,
    private readonly offres: ServiceOffresEmploi,
    private readonly candidatures: ServiceCandidatures,
  ) {}

  /**
   * Lance (ou reprend) la création, étape par étape. defer retarde le travail à l'abonnement,
   * ce qui permet d'appeler executer de nouveau sur la même instance après un échec.
   * Échoue avec EchecCreation si une étape bloquante rate.
   */
  executer(entree: EntreeCreation): Observable<ResultatCreation> {
    return defer(() => this.etapeEntreprise(entree)).pipe(
      concatMap(() => this.etapeOffre(entree)),
      concatMap(() => this.etapeFacultative('analyse', AVERTISSEMENT_ANALYSE, () => this.offres.analyser(this.offreId!, { silencieux: true }))),
      concatMap(() => this.etapeCandidature()),
      concatMap(() => this.etapeFacultative('score', AVERTISSEMENT_SCORE, () => this.candidatures.calculerScore(this.candidatureId!, { silencieux: true }))),
      map(() => ({
        candidatureId: this.candidatureId!,
        offreId: this.offreId!,
        avertissements: [...this.avertissements],
      })),
    );
  }

  /** Entreprise choisie dans la liste : rien à créer, l'étape est marquée ignorée. Sinon on la crée. */
  private etapeEntreprise(entree: EntreeCreation): Observable<unknown> {
    if (this.faites.has('entreprise')) {
      return of(null);
    }
    if (entree.entreprise.id) {
      this.entrepriseId = entree.entreprise.id;
      this.terminer('entreprise', 'ignoree');
      return of(null);
    }
    return this.etapeBloquante('entreprise', () =>
      this.entreprises.creer({ nom: entree.entreprise.nom.trim() }, { silencieux: true }).pipe(tap(({ id }) => (this.entrepriseId = id))),
    );
  }

  /** Crée l'offre rattachée à l'entreprise. Les champs facultatifs vides partent à null plutôt qu'en chaîne vide. */
  private etapeOffre(entree: EntreeCreation): Observable<unknown> {
    const requete: CreerOffreEmploiRequete = {
      titre: entree.titre.trim(),
      description: entree.description.trim(),
      entrepriseId: this.entrepriseId!,
      typeEmploi: entree.typeEmploi,
      modeTravail: entree.modeTravail,
      url: entree.url?.trim() || null,
      localisation: entree.localisation?.trim() || null,
    };
    return this.etapeBloquante('offre', () => this.offres.creer(requete, { silencieux: true }).pipe(tap(({ id }) => (this.offreId = id))));
  }

  /** Crée la candidature (statut Brouillon côté serveur) pour l'offre qui vient d'être créée. */
  private etapeCandidature(): Observable<unknown> {
    return this.etapeBloquante('candidature', () =>
      this.candidatures
        .creer({ offreEmploiId: this.offreId! }, { silencieux: true })
        .pipe(tap(({ id }) => (this.candidatureId = id))),
    );
  }

  /**
   * Enveloppe une étape dont l'échec arrête tout. L'erreur HTTP est convertie en EchecCreation
   * avec un message lisible, pour que le dialogue sache quelle étape montrer en échec.
   */
  private etapeBloquante(cle: CleEtape, appel: () => Observable<unknown>): Observable<unknown> {
    if (this.faites.has(cle)) {
      return of(null);
    }
    this.definir(cle, 'enCours');
    return appel().pipe(
      tap(() => this.terminer(cle, 'reussie')),
      catchError((erreur: unknown) => {
        this.definir(cle, 'echec');
        const message = erreur instanceof HttpErrorResponse ? messageErreur(erreur) : 'Une erreur inattendue est survenue.';
        return throwError(() => new EchecCreation(cle, message));
      }),
    );
  }

  /** Enveloppe une étape dont l'échec n'empêche pas la candidature d'exister : on note l'avertissement et on continue. */
  private etapeFacultative(cle: CleEtape, avertissement: string, appel: () => Observable<unknown>): Observable<unknown> {
    if (this.faites.has(cle)) {
      return of(null);
    }
    this.definir(cle, 'enCours');
    return appel().pipe(
      tap(() => this.terminer(cle, 'reussie')),
      catchError(() => {
        this.terminer(cle, 'avertissement');
        this.avertissements.push(avertissement);
        return of(null);
      }),
    );
  }

  /** Marque une étape comme définitivement faite. */
  private terminer(cle: CleEtape, etat: EtatEtape): void {
    this.faites.add(cle);
    this.definir(cle, etat);
  }

  /** Met à jour l'état d'une étape en remplaçant l'objet, pour que le signal notifie le gabarit. */
  private definir(cle: CleEtape, etat: EtatEtape): void {
    this.etats.update((etats) => ({ ...etats, [cle]: etat }));
  }
}

/** Fabrique des exécutions et création d'une candidature pour une offre existante. */
@Injectable({ providedIn: 'root' })
export class ServiceCreationCandidature {
  /** Services transmis à chaque exécution. */
  private readonly entreprises = inject(ServiceEntreprises);
  private readonly offres = inject(ServiceOffresEmploi);
  private readonly candidatures = inject(ServiceCandidatures);

  /** Une exécution par ouverture du dialogue : son état (identifiants, étapes faites) ne doit pas fuir d'une création à l'autre. */
  nouvelleExecution(): ExecutionCreation {
    return new ExecutionCreation(this.entreprises, this.offres, this.candidatures);
  }

  /** POST /api/candidatures puis POST …/score (facultatif, devient un avertissement en cas d'échec). */
  creerPourOffre(offreId: string): Observable<ResultatCreation> {
    return this.candidatures.creer({ offreEmploiId: offreId }).pipe(
      concatMap(({ id }) =>
        this.candidatures.calculerScore(id, { silencieux: true }).pipe(
          map(() => ({ candidatureId: id, offreId, avertissements: [] as string[] })),
          catchError(() => of({ candidatureId: id, offreId, avertissements: [AVERTISSEMENT_SCORE] })),
        ),
      ),
    );
  }
}
