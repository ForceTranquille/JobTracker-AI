import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, of, throwError } from 'rxjs';

import { contexteIgnorer404 } from '../http/contexte-http';
import { CreerOuMettreAJourProfilRequete, IdentifiantRessource, Profil } from '../models/api.models';

/**
 * Profil unique de l'utilisateur (compétences, expérience, CV). Il est la base du score
 * de correspondance et du CV adapté : sans lui, ces appels répondent 400.
 */
@Injectable({ providedIn: 'root' })
export class ServiceProfil {
  private readonly http = inject(HttpClient);
  private readonly url = '/api/profil';

  /** Renvoie null (sans message d'erreur) tant qu'aucun profil n'a été créé (404). */
  obtenir(): Observable<Profil | null> {
    return this.http.get<Profil>(this.url, { context: contexteIgnorer404() }).pipe(
      catchError((erreur: unknown) =>
        erreur instanceof HttpErrorResponse && erreur.status === 404 ? of(null) : throwError(() => erreur),
      ),
    );
  }

  /** 200 + { id } (création ou mise à jour). */
  enregistrer(requete: CreerOuMettreAJourProfilRequete): Observable<IdentifiantRessource> {
    return this.http.put<IdentifiantRessource>(this.url, requete);
  }
}
