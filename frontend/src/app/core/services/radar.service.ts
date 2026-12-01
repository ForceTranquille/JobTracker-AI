import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { OptionsRequete, contexteOptions } from '../http/contexte-http';
import {
  AjouterFavoriRadarRequete,
  CodeCnp,
  CourrielSpontane,
  EntrepriseRadar,
  IdentifiantRessource,
  ModifierFavoriRadarRequete,
  NoterEtapeRadarRequete,
  ProchaineEtapeRadar,
  RechercheRadar,
  RechercheRadarRequete,
  SignalContrats,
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

  /** Note une étape ; retourne le favori à jour (le statut peut avoir suivi). */
  noterEtape(id: string, requete: NoterEtapeRadarRequete, options?: OptionsRequete): Observable<EntrepriseRadar> {
    return this.http.post<EntrepriseRadar>(`${this.url}/favoris/${id}/demarches`, requete, { context: contexteOptions(options) });
  }

  retirerEtape(id: string, evenementId: string, options?: OptionsRequete): Observable<void> {
    return this.http.delete<void>(`${this.url}/favoris/${id}/demarches/${evenementId}`, { context: contexteOptions(options) });
  }

  prevoirProchaineEtape(id: string, prochaine: ProchaineEtapeRadar, options?: OptionsRequete): Observable<void> {
    return this.http.put<void>(`${this.url}/favoris/${id}/prochaine-etape`, prochaine, { context: contexteOptions(options) });
  }

  redigerCourriel(id: string, options?: OptionsRequete): Observable<CourrielSpontane> {
    return this.http.post<CourrielSpontane>(`${this.url}/favoris/${id}/courriel`, null, { context: contexteOptions(options) });
  }

  /** Contrats publics récents par entreprise (SEAO) ; silencieux, pour la même raison. */
  contrats(noms: string[]): Observable<SignalContrats> {
    return this.http.post<SignalContrats>(`${this.url}/contrats`, { noms }, { context: contexteOptions({ silencieux: true }) });
  }
}
