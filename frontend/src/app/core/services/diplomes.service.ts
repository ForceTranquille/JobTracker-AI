import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { OptionsRequete, contexteOptions } from '../http/contexte-http';
import { Diplome, DiplomeSaisie, DossierDiplomes, LectureDiplome, PieceDiplome } from '../models/api.models';
import { TypePieceDiplome } from '../models/enums';

/** Diplômes du profil, leurs pièces jointes et la lecture d'un document par l'IA. */
@Injectable({ providedIn: 'root' })
export class ServiceDiplomes {
  private readonly http = inject(HttpClient);
  private readonly url = '/api/profil/diplomes';

  /** Tous les diplômes, du plus récent au plus ancien. */
  lister(options?: OptionsRequete): Observable<DossierDiplomes> {
    return this.http.get<DossierDiplomes>(this.url, { context: contexteOptions(options) });
  }

  /** Crée un diplôme. */
  creer(saisie: DiplomeSaisie, options?: OptionsRequete): Observable<Diplome> {
    return this.http.post<Diplome>(this.url, saisie, { context: contexteOptions(options) });
  }

  /** Modifie un diplôme. */
  modifier(id: string, saisie: DiplomeSaisie, options?: OptionsRequete): Observable<Diplome> {
    return this.http.put<Diplome>(`${this.url}/${id}`, saisie, { context: contexteOptions(options) });
  }

  /** Supprime un diplôme et toutes ses pièces. */
  supprimer(id: string): Observable<void> {
    return this.http.delete<void>(`${this.url}/${id}`);
  }

  /** Fait lire un document par l'IA, sans rien enregistrer. */
  lire(fichier: File, options?: OptionsRequete): Observable<LectureDiplome> {
    const formulaire = new FormData();
    formulaire.append('fichier', fichier, fichier.name);
    return this.http.post<LectureDiplome>(`${this.url}/lecture`, formulaire, { context: contexteOptions(options) });
  }

  /** Joint un fichier au diplôme. */
  ajouterPiece(id: string, type: TypePieceDiplome, fichier: File, options?: OptionsRequete): Observable<PieceDiplome> {
    const formulaire = new FormData();
    formulaire.append('type', type);
    formulaire.append('fichier', fichier, fichier.name);
    return this.http.post<PieceDiplome>(`${this.url}/${id}/pieces`, formulaire, { context: contexteOptions(options) });
  }

  /** Contenu d'une pièce, pour l'ouvrir ou l'enregistrer. */
  telechargerPiece(id: string, pieceId: string): Observable<Blob> {
    return this.http.get(`${this.url}/${id}/pieces/${pieceId}/fichier`, { responseType: 'blob' });
  }

  /** Retire une pièce du diplôme. */
  supprimerPiece(id: string, pieceId: string): Observable<void> {
    return this.http.delete<void>(`${this.url}/${id}/pieces/${pieceId}`);
  }
}
