import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { EntrepriseSuivie, IdentifiantRessource, PaysRecherche, Veille, VeilleRequete } from '../models/api.models';

/** Veilles personnalisées, pays proposés et entreprises suivies. */
@Injectable({ providedIn: 'root' })
export class ServiceVeilles {
  private readonly http = inject(HttpClient);

  /** Veilles personnalisées, actives ou non ; la collecte du matin n'exécute que les actives. */
  lister(): Observable<Veille[]> {
    return this.http.get<Veille[]>('/api/veilles');
  }

  /** Pays proposés dans le formulaire, avec les sources configurées qui les couvrent. */
  listerPays(): Observable<PaysRecherche[]> {
    return this.http.get<PaysRecherche[]>('/api/veilles/pays');
  }

  /** 201 + { id }. */
  creer(veille: VeilleRequete): Observable<IdentifiantRessource> {
    return this.http.post<IdentifiantRessource>('/api/veilles', veille);
  }

  /** 204. */
  modifier(id: string, veille: VeilleRequete): Observable<void> {
    return this.http.put<void>(`/api/veilles/${id}`, veille);
  }

  /** 204. */
  supprimer(id: string): Observable<void> {
    return this.http.delete<void>(`/api/veilles/${id}`);
  }

  /** Entreprises dont les offres sont cherchées à chaque collecte, dans les pays des veilles actives. */
  listerEntreprisesSuivies(): Observable<EntrepriseSuivie[]> {
    return this.http.get<EntrepriseSuivie[]>('/api/entreprises-suivies');
  }

  /** 200 + { id } (l'entreprise existante si elle est déjà suivie). */
  suivreEntreprise(nom: string): Observable<IdentifiantRessource> {
    return this.http.post<IdentifiantRessource>('/api/entreprises-suivies', { nom });
  }

  /** 204. */
  nePlusSuivre(id: string): Observable<void> {
    return this.http.delete<void>(`/api/entreprises-suivies/${id}`);
  }
}
