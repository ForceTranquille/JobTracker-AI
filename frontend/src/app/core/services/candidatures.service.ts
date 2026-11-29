import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';

import {
  Candidature,
  ChangerStatutRequete,
  CreerCandidatureRequete,
  DateIso,
  GenererLettreMotivationRequete,
  IdentifiantRessource,
  LettreMotivationReponse,
  ModifierNotesRequete,
  PlanifierRelanceRequete,
  ScoreCorrespondance,
} from '../models/api.models';
import { StatutCandidature } from '../models/enums';

@Injectable({ providedIn: 'root' })
export class ServiceCandidatures {
  private readonly http = inject(HttpClient);
  private readonly url = '/api/candidatures';

  lister(statut?: StatutCandidature): Observable<Candidature[]> {
    const params = statut ? new HttpParams().set('statut', statut) : undefined;
    return this.http.get<Candidature[]>(this.url, { params });
  }

  listerRelancesDues(): Observable<Candidature[]> {
    return this.http.get<Candidature[]>(`${this.url}/relances-dues`);
  }

  obtenir(id: string): Observable<Candidature> {
    return this.http.get<Candidature>(`${this.url}/${id}`);
  }

  /** 201 + { id } ; la candidature est créée au statut Brouillon. */
  creer(requete: CreerCandidatureRequete): Observable<IdentifiantRessource> {
    return this.http.post<IdentifiantRessource>(this.url, requete);
  }

  /** 204 ; 422 si la transition est interdite. */
  changerStatut(id: string, nouveauStatut: StatutCandidature, commentaire?: string | null): Observable<void> {
    const corps: ChangerStatutRequete = { nouveauStatut, commentaire: commentaire ?? null };
    return this.http.put<void>(`${this.url}/${id}/statut`, corps);
  }

  /** 204. */
  planifierRelance(id: string, date: DateIso): Observable<void> {
    const corps: PlanifierRelanceRequete = { date };
    return this.http.put<void>(`${this.url}/${id}/relance`, corps);
  }

  /** 204. */
  annulerRelance(id: string): Observable<void> {
    return this.http.delete<void>(`${this.url}/${id}/relance`);
  }

  /** 204. */
  modifierNotes(id: string, notes: string | null): Observable<void> {
    const corps: ModifierNotesRequete = { notes };
    return this.http.put<void>(`${this.url}/${id}/notes`, corps);
  }

  calculerScore(id: string): Observable<ScoreCorrespondance> {
    return this.http.post<ScoreCorrespondance>(`${this.url}/${id}/score`, null);
  }

  /** 503 si le service d'IA est indisponible. */
  genererLettre(id: string, ton: string | null): Observable<string> {
    const corps: GenererLettreMotivationRequete = { ton };
    return this.http
      .post<LettreMotivationReponse>(`${this.url}/${id}/lettre-motivation`, corps)
      .pipe(map((reponse) => reponse.lettre));
  }
}
