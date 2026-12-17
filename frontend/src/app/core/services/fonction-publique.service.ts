import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { OptionsRequete, contexteOptions } from '../http/contexte-http';
import { DateIso, FonctionPublique, OffreFonctionPublique, OffrePubliqueSaisie } from '../models/api.models';
import { StatutOffrePublique } from '../models/enums';

/** Offres de la fonction publique du Québec, évaluées selon les diplômes du profil. */
@Injectable({ providedIn: 'root' })
export class ServiceFonctionPublique {
  private readonly http = inject(HttpClient);
  private readonly url = '/api/fonction-publique/offres';

  lister(options?: OptionsRequete): Observable<FonctionPublique> {
    return this.http.get<FonctionPublique>(this.url, { context: contexteOptions(options) });
  }

  creer(saisie: OffrePubliqueSaisie, options?: OptionsRequete): Observable<OffreFonctionPublique> {
    return this.http.post<OffreFonctionPublique>(this.url, saisie, { context: contexteOptions(options) });
  }

  modifier(id: string, saisie: OffrePubliqueSaisie, options?: OptionsRequete): Observable<OffreFonctionPublique> {
    return this.http.put<OffreFonctionPublique>(`${this.url}/${id}`, saisie, { context: contexteOptions(options) });
  }

  changerStatut(id: string, statut: StatutOffrePublique, dateCandidature?: DateIso): Observable<OffreFonctionPublique> {
    return this.http.put<OffreFonctionPublique>(`${this.url}/${id}/statut`, { statut, dateCandidature: dateCandidature ?? null });
  }

  supprimer(id: string): Observable<void> {
    return this.http.delete<void>(`${this.url}/${id}`);
  }
}
