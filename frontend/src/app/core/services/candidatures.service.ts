import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';

import { OptionsRequete, contexteOptions } from '../http/contexte-http';
import {
  Candidature,
  ChangerStatutRequete,
  CreerCandidatureRequete,
  DateIso,
  GenererLettreMotivationRequete,
  IdentifiantRessource,
  CvAdapteReponse,
  LettreMotivationReponse,
  ModifierNotesRequete,
  PlanifierRelanceRequete,
  ScoreCorrespondance,
} from '../models/api.models';
import { StatutCandidature } from '../models/enums';

/**
 * Candidatures : cycle de vie (statuts, relances, notes) et fonctions IA (score, lettre, CV adapté).
 * Les transitions de statut sont validées par le domaine côté API, pas ici.
 */
@Injectable({ providedIn: 'root' })
export class ServiceCandidatures {
  private readonly http = inject(HttpClient);
  private readonly url = '/api/candidatures';

  /** Toutes les candidatures, ou seulement celles d'un statut. */
  lister(statut?: StatutCandidature): Observable<Candidature[]> {
    const params = statut ? new HttpParams().set('statut', statut) : undefined;
    return this.http.get<Candidature[]>(this.url, { params });
  }

  /** Candidatures dont la date de relance planifiée est arrivée (date du serveur). */
  listerRelancesDues(): Observable<Candidature[]> {
    return this.http.get<Candidature[]>(`${this.url}/relances-dues`);
  }

  /** Détail complet d'une candidature, historique des statuts compris. */
  obtenir(id: string): Observable<Candidature> {
    return this.http.get<Candidature>(`${this.url}/${id}`);
  }

  /** 201 + { id } ; la candidature est créée au statut Brouillon. */
  creer(requete: CreerCandidatureRequete, options?: OptionsRequete): Observable<IdentifiantRessource> {
    return this.http.post<IdentifiantRessource>(this.url, requete, { context: contexteOptions(options) });
  }

  /** 204 ; 422 si la transition est interdite. */
  changerStatut(
    id: string,
    nouveauStatut: StatutCandidature,
    commentaire?: string | null,
    options?: OptionsRequete,
  ): Observable<void> {
    const corps: ChangerStatutRequete = { nouveauStatut, commentaire: commentaire ?? null };
    return this.http.put<void>(`${this.url}/${id}/statut`, corps, { context: contexteOptions(options) });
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

  /** 400 si le profil n'existe pas encore. */
  calculerScore(id: string, options?: OptionsRequete): Observable<ScoreCorrespondance> {
    return this.http.post<ScoreCorrespondance>(`${this.url}/${id}/score`, null, { context: contexteOptions(options) });
  }

  /** 503 si le service d'IA est indisponible. */
  genererLettre(id: string, ton: string | null): Observable<string> {
    const corps: GenererLettreMotivationRequete = { ton };
    return this.http
      .post<LettreMotivationReponse>(`${this.url}/${id}/lettre-motivation`, corps)
      .pipe(map((reponse) => reponse.lettre));
  }

  /** CV adapté à l'offre ; 400 sans profil, 503 si le service d'IA est indisponible. */
  genererCv(id: string): Observable<string> {
    return this.http
      .post<CvAdapteReponse>(`${this.url}/${id}/cv-adapte`, null)
      .pipe(map((reponse) => reponse.cv));
  }
}
