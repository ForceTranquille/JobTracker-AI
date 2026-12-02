import { Injectable, inject } from '@angular/core';
import { Observable, catchError, defer, forkJoin, map, of, shareReplay } from 'rxjs';

import { Profil } from '../../../core/models/api.models';
import { ServiceOffresEmploi } from '../../../core/services/offres-emploi.service';
import { ServiceOffresSuggerees } from '../../../core/services/offres-suggerees.service';
import { ServiceProfil } from '../../../core/services/profil.service';
import { OffreComparable } from './salaires';

/** Données communes à toutes les candidatures. profil vaut null si l'utilisateur n'en a pas encore créé ou si l'appel a échoué. */
export interface ContexteCandidature {
  profil: Profil | null;
  /** Offres enregistrées et nouvelles offres suggérées, chacune une seule fois. */
  offres: (OffreComparable & { id: string })[];
}

/** Durée pendant laquelle le contexte est réutilisé d'une candidature à l'autre. */
export const DUREE_CACHE_MS = 5 * 60 * 1000;

/**
 * Profil et offres connues, pour la préparation d'entrevue et le salaire du marché.
 * Chargés une fois puis gardés 5 minutes : ouvrir plusieurs cartes du tableau ne relance pas les requêtes.
 * Données facultatives : en cas d'échec, pas de message d'erreur, les sections sont simplement plus pauvres.
 */
@Injectable({ providedIn: 'root' })
export class ServiceContexteCandidature {
  private readonly serviceProfil = inject(ServiceProfil);
  private readonly serviceOffres = inject(ServiceOffresEmploi);
  private readonly serviceSuggerees = inject(ServiceOffresSuggerees);

  /**
   * Flux partagé et son échéance. On garde le flux, pas la valeur : deux sections qui le demandent en même temps
   * ne déclenchent qu'un seul chargement.
   */
  private cache: { flux: Observable<ContexteCandidature>; expireLe: number } | null = null;

  /**
   * Rend le contexte en cache, ou en lance un nouveau chargement s'il est absent ou périmé.
   * @param maintenant Horodatage courant, injectable pour tester l'expiration sans attendre.
   */
  obtenir(maintenant = Date.now()): Observable<ContexteCandidature> {
    if (!this.cache || this.cache.expireLe <= maintenant) {
      this.cache = { flux: this.charger().pipe(shareReplay(1)), expireLe: maintenant + DUREE_CACHE_MS };
    }
    return this.cache.flux;
  }

  /** À appeler après une modification du profil ou des offres. */
  invalider(): void {
    this.cache = null;
  }

  /**
   * Charge les trois sources en parallèle. Chacune se rabat sur une valeur vide en cas d'échec,
   * pour qu'une seule panne ne prive pas les autres sections de leurs données.
   */
  private charger(): Observable<ContexteCandidature> {
    const silencieux = { silencieux: true };
    return defer(() =>
      forkJoin({
        profil: this.serviceProfil.obtenir().pipe(catchError(() => of(null))),
        offres: this.serviceOffres.lister(undefined, silencieux).pipe(catchError(() => of([]))),
        // Seulement les nouvelles : une suggestion ajoutée est déjà une offre enregistrée (pas de doublon).
        nouvelles: this.serviceSuggerees.lister('Nouvelle', null, silencieux).pipe(catchError(() => of([]))),
      }),
    ).pipe(
      map(({ profil, offres, nouvelles }) => ({
        profil,
        offres: [...offres, ...nouvelles].map(({ id, titre, salaire }) => ({ id, titre, salaire })),
      })),
    );
  }
}
