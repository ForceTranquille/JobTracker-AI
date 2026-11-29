import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { CompetenceAApprendre } from '../models/api.models';

@Injectable({ providedIn: 'root' })
export class ServiceCompetences {
  private readonly http = inject(HttpClient);

  /** Compétences manquantes les plus demandées (20 au plus), de la plus à la moins demandée. */
  listerAApprendre(): Observable<CompetenceAApprendre[]> {
    return this.http.get<CompetenceAApprendre[]>('/api/competences-a-apprendre');
  }
}
