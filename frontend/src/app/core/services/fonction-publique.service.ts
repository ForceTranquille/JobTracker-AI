import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { OptionsRequete, contexteOptions } from '../http/contexte-http';
import {
  DateIso,
  FonctionPublique,
  OffreFonctionPublique,
  OffrePubliqueSaisie,
  ResultatImportAlerte,
} from '../models/api.models';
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

  /** Importe une alerte courriel d'Emplois en ligne : fichier enregistré depuis Outlook, ou texte collé. */
  importerAlerte(source: File | string, options?: OptionsRequete): Observable<ResultatImportAlerte> {
    const formulaire = new FormData();
    if (typeof source === 'string') formulaire.append('texte', source);
    else formulaire.append('fichier', source, source.name);
    return this.http.post<ResultatImportAlerte>('/api/fonction-publique/alertes', formulaire, {
      context: contexteOptions(options),
    });
  }

  supprimer(id: string): Observable<void> {
    return this.http.delete<void>(`${this.url}/${id}`);
  }
}
