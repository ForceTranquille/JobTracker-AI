import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { OptionsRequete, contexteOptions } from '../http/contexte-http';
import {
  AjouterFavoriRadarRequete,
  CodeCnp,
  EntrepriseRadar,
  IdentifiantRessource,
  ModifierFavoriRadarRequete,
  RechercheRadar,
  RechercheRadarRequete,
} from '../models/api.models';

/** Radar d'embauche : recherche des entreprises qui recrutent et entreprises gardées sous le radar. */
@Injectable({ providedIn: 'root' })
export class ServiceRadar {
  private readonly http = inject(HttpClient);
  private readonly url = '/api/radar';

  rechercher(requete: RechercheRadarRequete, options?: OptionsRequete): Observable<RechercheRadar> {
    return this.http.post<RechercheRadar>(`${this.url}/recherche`, requete, { context: contexteOptions(options) });
  }

  codesCnp(): Observable<CodeCnp[]> {
    return this.http.get<CodeCnp[]>(`${this.url}/cnp`);
  }

  favoris(): Observable<EntrepriseRadar[]> {
    return this.http.get<EntrepriseRadar[]>(`${this.url}/favoris`);
  }

  /** Garde une entreprise sous le radar (sans doublon : retourne l'identifiant existant). */
  ajouterFavori(requete: AjouterFavoriRadarRequete): Observable<IdentifiantRessource> {
    return this.http.post<IdentifiantRessource>(`${this.url}/favoris`, requete);
  }

  modifierFavori(id: string, requete: ModifierFavoriRadarRequete, options?: OptionsRequete): Observable<void> {
    return this.http.put<void>(`${this.url}/favoris/${id}`, requete, { context: contexteOptions(options) });
  }

  supprimerFavori(id: string, options?: OptionsRequete): Observable<void> {
    return this.http.delete<void>(`${this.url}/favoris/${id}`, { context: contexteOptions(options) });
  }
}
