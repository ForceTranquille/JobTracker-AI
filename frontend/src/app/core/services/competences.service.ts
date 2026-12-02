import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { CompetenceAApprendre } from '../models/api.models';

/**
 * Compétences à travailler : celles qui manquent au profil dans les offres visées par
 * des candidatures encore en cours (l'API recalcule l'écart, même sans score enregistré).
 */
@Injectable({ providedIn: 'root' })
export class ServiceCompetences {
  private readonly http = inject(HttpClient);

  /** Compétences manquantes les plus demandées (20 au plus), de la plus à la moins demandée. */
  listerAApprendre(): Observable<CompetenceAApprendre[]> {
    return this.http.get<CompetenceAApprendre[]>('/api/competences-a-apprendre');
  }
}
