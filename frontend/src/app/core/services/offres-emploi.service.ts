import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { OptionsRequete, contexteOptions } from '../http/contexte-http';
import { CreerOffreEmploiRequete, IdentifiantRessource, OffreEmploi } from '../models/api.models';

@Injectable({ providedIn: 'root' })
export class ServiceOffresEmploi {
  private readonly http = inject(HttpClient);
  private readonly url = '/api/offres-emploi';

  lister(entrepriseId?: string, options?: OptionsRequete): Observable<OffreEmploi[]> {
    const params = entrepriseId ? new HttpParams().set('entrepriseId', entrepriseId) : undefined;
    return this.http.get<OffreEmploi[]>(this.url, { params, context: contexteOptions(options) });
  }

  obtenir(id: string): Observable<OffreEmploi> {
    return this.http.get<OffreEmploi>(`${this.url}/${id}`);
  }

  /** 201 + { id }. */
  creer(requete: CreerOffreEmploiRequete, options?: OptionsRequete): Observable<IdentifiantRessource> {
    return this.http.post<IdentifiantRessource>(this.url, requete, { context: contexteOptions(options) });
  }

  /** Extraction des compétences par IA ; renvoie l'offre à jour (503 si l'IA est indisponible). */
  analyser(id: string, options?: OptionsRequete): Observable<OffreEmploi> {
    return this.http.post<OffreEmploi>(`${this.url}/${id}/analyse`, null, { context: contexteOptions(options) });
  }
}
