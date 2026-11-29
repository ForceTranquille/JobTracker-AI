import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { CreerEntrepriseRequete, Entreprise, IdentifiantRessource } from '../models/api.models';

@Injectable({ providedIn: 'root' })
export class ServiceEntreprises {
  private readonly http = inject(HttpClient);
  private readonly url = '/api/entreprises';

  lister(): Observable<Entreprise[]> {
    return this.http.get<Entreprise[]>(this.url);
  }

  obtenir(id: string): Observable<Entreprise> {
    return this.http.get<Entreprise>(`${this.url}/${id}`);
  }

  /** 201 + { id }. */
  creer(requete: CreerEntrepriseRequete): Observable<IdentifiantRessource> {
    return this.http.post<IdentifiantRessource>(this.url, requete);
  }
}
