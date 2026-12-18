import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { OptionsRequete, contexteOptions } from '../http/contexte-http';
import {
  CreerOffreEmploiRequete,
  IdentifiantRessource,
  ModifierOffreEmploiRequete,
  OffreEmploi,
} from '../models/api.models';

/**
 * Offres d'emploi saisies à la main (ou créées depuis une offre suggérée), avec l'analyse IA
 * qui en extrait les compétences utilisées ensuite par le score de correspondance.
 */
@Injectable({ providedIn: 'root' })
export class ServiceOffresEmploi {
  private readonly http = inject(HttpClient);
  private readonly url = '/api/offres-emploi';

  /** Toutes les offres, ou seulement celles d'une entreprise si `entrepriseId` est fourni. */
  lister(entrepriseId?: string, options?: OptionsRequete): Observable<OffreEmploi[]> {
    const params = entrepriseId ? new HttpParams().set('entrepriseId', entrepriseId) : undefined;
    return this.http.get<OffreEmploi[]>(this.url, { params, context: contexteOptions(options) });
  }

  /** Une offre par son identifiant ; un 404 passe par la notification d'erreur habituelle. */
  obtenir(id: string): Observable<OffreEmploi> {
    return this.http.get<OffreEmploi>(`${this.url}/${id}`);
  }

  /** 201 + { id }. */
  creer(requete: CreerOffreEmploiRequete, options?: OptionsRequete): Observable<IdentifiantRessource> {
    return this.http.post<IdentifiantRessource>(this.url, requete, { context: contexteOptions(options) });
  }

  /** Remplace les informations de l'offre et renvoie l'offre à jour (compétences gardées si absentes). */
  modifier(id: string, requete: ModifierOffreEmploiRequete, options?: OptionsRequete): Observable<OffreEmploi> {
    return this.http.put<OffreEmploi>(`${this.url}/${id}`, requete, { context: contexteOptions(options) });
  }

  /** Extraction des compétences par IA ; renvoie l'offre à jour (503 si l'IA est indisponible). */
  analyser(id: string, options?: OptionsRequete): Observable<OffreEmploi> {
    return this.http.post<OffreEmploi>(`${this.url}/${id}/analyse`, null, { context: contexteOptions(options) });
  }
}
