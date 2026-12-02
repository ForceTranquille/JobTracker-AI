import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { OptionsRequete, contexteOptions } from '../http/contexte-http';
import { EnvoiRecapitulatif, Recapitulatif } from '../models/api.models';

/** Récapitulatif du jour (aussi envoyé chaque matin après la collecte, par courriel ou ntfy). */
@Injectable({ providedIn: 'root' })
export class ServiceRecapitulatif {
  private readonly http = inject(HttpClient);
  private readonly url = '/api/recapitulatif';

  /** Récapitulatif calculé à la demande, tel qu'il serait envoyé maintenant. */
  obtenir(options?: OptionsRequete): Observable<Recapitulatif> {
    return this.http.get<Recapitulatif>(this.url, { context: contexteOptions(options) });
  }

  /** Envoie le récapitulatif maintenant sur les canaux configurés. */
  envoyer(options?: OptionsRequete): Observable<EnvoiRecapitulatif> {
    return this.http.post<EnvoiRecapitulatif>(`${this.url}/envoyer`, null, { context: contexteOptions(options) });
  }
}
