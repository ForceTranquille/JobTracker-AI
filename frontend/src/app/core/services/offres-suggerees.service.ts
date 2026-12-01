import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { Observable, catchError, of, tap } from 'rxjs';

import { OptionsRequete, contexteOptions } from '../http/contexte-http';
import {
  CollecteResultat,
  OffreSuggeree,
  OffreSuggereeAjoutee,
  ResumeOffresSuggerees,
} from '../models/api.models';
import { StatutSuggestion } from '../models/enums';

/** Source des offres d'exemple (aucune clé Adzuna configurée). */
export const SOURCE_EXEMPLE = 'Exemple';
/** Source Adzuna : l'attribution est obligatoire à l'affichage. */
export const SOURCE_ADZUNA = 'Adzuna';

/**
 * Offres suggérées : appels HTTP et résumé partagé (pastille de la navigation, carte du tableau de bord).
 * Le résumé est rafraîchi après chaque action qui change le nombre de nouvelles offres.
 */
@Injectable({ providedIn: 'root' })
export class ServiceOffresSuggerees {
  private readonly http = inject(HttpClient);
  private readonly url = '/api/offres-suggerees';

  private readonly resumeCourant = signal<ResumeOffresSuggerees | null>(null);
  /** Dernier résumé connu (null tant qu'il n'a pas été chargé, ou si le chargement a échoué). */
  readonly resume = this.resumeCourant.asReadonly();

  /** Offres d'un statut (Nouvelle par défaut côté API), triées par score décroissant. */
  lister(
    statut: StatutSuggestion = 'Nouvelle',
    scoreMin?: number | null,
    options?: OptionsRequete,
  ): Observable<OffreSuggeree[]> {
    let params = new HttpParams().set('statut', statut);
    if (scoreMin != null) {
      params = params.set('scoreMin', scoreMin);
    }
    return this.http.get<OffreSuggeree[]>(this.url, { params, context: contexteOptions(options) });
  }

  /** Recharge le résumé ; une erreur est silencieuse (la pastille disparaît simplement). */
  rafraichirResume(): void {
    this.http
      .get<ResumeOffresSuggerees>(`${this.url}/resume`, { context: contexteOptions({ silencieux: true }) })
      .pipe(catchError(() => of(null)))
      .subscribe((resume) => this.resumeCourant.set(resume));
  }

  /** Collecte immédiate ; le résumé est rafraîchi ensuite. */
  actualiser(options?: OptionsRequete): Observable<CollecteResultat> {
    return this.http
      .post<CollecteResultat>(`${this.url}/actualiser`, null, { context: contexteOptions(options) })
      .pipe(tap(() => this.rafraichirResume()));
  }

  /** 204. */
  ignorer(id: string): Observable<void> {
    return this.http.post<void>(`${this.url}/${id}/ignorer`, null).pipe(tap(() => this.rafraichirResume()));
  }

  /** 204. */
  restaurer(id: string): Observable<void> {
    return this.http.post<void>(`${this.url}/${id}/restaurer`, null).pipe(tap(() => this.rafraichirResume()));
  }

  /** 201 + { candidatureId, offreEmploiId } ; 422 si l'offre a déjà été ajoutée. */
  ajouter(id: string): Observable<OffreSuggereeAjoutee> {
    return this.http
      .post<OffreSuggereeAjoutee>(`${this.url}/${id}/ajouter`, null)
      .pipe(tap(() => this.rafraichirResume()));
  }
}
