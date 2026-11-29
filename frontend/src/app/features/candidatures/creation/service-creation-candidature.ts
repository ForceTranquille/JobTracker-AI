import { HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { Observable, catchError, concatMap, defer, map, of, tap, throwError } from 'rxjs';

import { messageErreur } from '../../../core/http/message-erreur';
import { CreerOffreEmploiRequete } from '../../../core/models/api.models';
import { ModeTravail, TypeEmploi } from '../../../core/models/enums';
import { ServiceCandidatures } from '../../../core/services/candidatures.service';
import { ServiceEntreprises } from '../../../core/services/entreprises.service';
import { ServiceOffresEmploi } from '../../../core/services/offres-emploi.service';

export type CleEtape = 'entreprise' | 'offre' | 'analyse' | 'candidature' | 'score';
export type EtatEtape = 'attente' | 'enCours' | 'reussie' | 'ignoree' | 'avertissement' | 'echec';

export const ETAPES: readonly { cle: CleEtape; libelle: string }[] = [
  { cle: 'entreprise', libelle: 'Entreprise' },
  { cle: 'offre', libelle: 'Offre d’emploi' },
  { cle: 'analyse', libelle: 'Analyse IA des compétences' },
  { cle: 'candidature', libelle: 'Candidature' },
  { cle: 'score', libelle: 'Score de correspondance' },
];

/** Entreprise choisie dans la liste (id) ou saisie (nom, créée au besoin). */
export type ChoixEntreprise = { id: string; nom: string } | { id: null; nom: string };

export interface EntreeCreation {
  entreprise: ChoixEntreprise;
  titre: string;
  description: string;
  url: string | null;
  localisation: string | null;
  typeEmploi: TypeEmploi;
  modeTravail: ModeTravail;
}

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

export const AVERTISSEMENT_ANALYSE = 'Analyse IA indisponible, vous pourrez la relancer depuis l’offre.';
export const AVERTISSEMENT_SCORE = 'Score non calculé, vous pourrez le recalculer depuis la candidature.';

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
  readonly etats = signal<Record<CleEtape, EtatEtape>>({ ...ETATS_INITIAUX });

  private entrepriseId: string | null = null;
  private offreId: string | null = null;
  private candidatureId: string | null = null;
  private readonly faites = new Set<CleEtape>();
  private readonly avertissements: string[] = [];

  constructor(
    private readonly entreprises: ServiceEntreprises,
    private readonly offres: ServiceOffresEmploi,
    private readonly candidatures: ServiceCandidatures,
  ) {}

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

  private etapeCandidature(): Observable<unknown> {
    return this.etapeBloquante('candidature', () =>
      this.candidatures
        .creer({ offreEmploiId: this.offreId! }, { silencieux: true })
        .pipe(tap(({ id }) => (this.candidatureId = id))),
    );
  }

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

  private terminer(cle: CleEtape, etat: EtatEtape): void {
    this.faites.add(cle);
    this.definir(cle, etat);
  }

  private definir(cle: CleEtape, etat: EtatEtape): void {
    this.etats.update((etats) => ({ ...etats, [cle]: etat }));
  }
}

/** Fabrique des exécutions et création d'une candidature pour une offre existante. */
@Injectable({ providedIn: 'root' })
export class ServiceCreationCandidature {
  private readonly entreprises = inject(ServiceEntreprises);
  private readonly offres = inject(ServiceOffresEmploi);
  private readonly candidatures = inject(ServiceCandidatures);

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
