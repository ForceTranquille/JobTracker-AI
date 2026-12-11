import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { contexteOptions, OptionsRequete } from '../http/contexte-http';
import { CriteresPostes, RecherchePostes } from '../models/api.models';

/** Recherche de postes dans toutes les provinces du Canada. */
@Injectable({ providedIn: 'root' })
export class ServicePostes {
  private readonly http = inject(HttpClient);

  /** Cherche sans rien enregistrer ; les critères vides ne sont pas envoyés. */
  rechercher(criteres: CriteresPostes, options?: OptionsRequete): Observable<RecherchePostes> {
    const params = Object.fromEntries(Object.entries(criteres).filter(([, v]) => !!v)) as Record<string, string>;
    return this.http.get<RecherchePostes>('/api/postes', { params, context: contexteOptions(options) });
  }
}
