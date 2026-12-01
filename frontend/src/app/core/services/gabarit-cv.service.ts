import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';

import { OptionsRequete, contexteOptions } from '../http/contexte-http';
import { GabaritCv } from '../models/api.models';

/** Gabarit Word du CV : un seul fichier, rangé avec le profil. */
@Injectable({ providedIn: 'root' })
export class ServiceGabaritCv {
  private readonly http = inject(HttpClient);
  private readonly url = '/api/profil/gabarit-cv';

  /** Informations du gabarit, ou null s'il n'y en a pas (204). */
  obtenir(options?: OptionsRequete): Observable<GabaritCv | null> {
    return this.http
      .get<GabaritCv | null>(this.url, { context: contexteOptions(options) })
      .pipe(map((gabarit) => gabarit ?? null));
  }

  /** Contenu du .docx, pour le remplir dans le navigateur. */
  telecharger(options?: OptionsRequete): Observable<ArrayBuffer> {
    return this.http.get(`${this.url}/fichier`, { responseType: 'arraybuffer', context: contexteOptions(options) });
  }

  /** Envoie le gabarit (remplace l'ancien). */
  televerser(fichier: File, options?: OptionsRequete): Observable<GabaritCv> {
    const formulaire = new FormData();
    formulaire.append('fichier', fichier, fichier.name);
    return this.http.put<GabaritCv>(this.url, formulaire, { context: contexteOptions(options) });
  }

  /** Supprime le gabarit : l'export Word reprend la mise en page par défaut. */
  supprimer(): Observable<void> {
    return this.http.delete<void>(this.url);
  }
}
