import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { OptionsRequete, contexteOptions } from '../http/contexte-http';
import {
  AjouterFavoriRadarRequete,
  CodeCnp,
  ContactsEntreprise,
  CourrielSpontane,
  EntrepriseRadar,
  IdentifiantRessource,
  ImportContacts,
  ModifierFavoriRadarRequete,
  NoterEtapeRadarRequete,
  ProchaineEtapeRadar,
  RechercheRadar,
  RechercheRadarRequete,
  ResumeContacts,
  SignalContrats,
} from '../models/api.models';

/** Radar d'embauche : recherche des entreprises qui recrutent et entreprises gardées sous le radar. */
@Injectable({ providedIn: 'root' })
export class ServiceRadar {
  private readonly http = inject(HttpClient);
  private readonly url = '/api/radar';

  /**
   * Employeurs qui ont publié des offres dans les 30 derniers jours, regroupés et classés par nombre
   * d'offres actives. Tous les critères sont facultatifs ; les sources en échec sont listées dans `erreurs`.
   */
  rechercher(requete: RechercheRadarRequete, options?: OptionsRequete): Observable<RechercheRadar> {
    return this.http.post<RechercheRadar>(`${this.url}/recherche`, requete, { context: contexteOptions(options) });
  }

  /** Codes CNP (métiers des TI) proposés dans le filtre « Métier ». */
  codesCnp(): Observable<CodeCnp[]> {
    return this.http.get<CodeCnp[]>(`${this.url}/cnp`);
  }

  /** Entreprises gardées sous le radar, avec leur parcours de démarches. */
  favoris(): Observable<EntrepriseRadar[]> {
    return this.http.get<EntrepriseRadar[]>(`${this.url}/favoris`);
  }

  /** Garde une entreprise sous le radar (sans doublon : retourne l'identifiant existant). */
  ajouterFavori(requete: AjouterFavoriRadarRequete): Observable<IdentifiantRessource> {
    return this.http.post<IdentifiantRessource>(`${this.url}/favoris`, requete);
  }

  /** Met à jour la fiche : statut, page carrières, contact et notes (204). */
  modifierFavori(id: string, requete: ModifierFavoriRadarRequete, options?: OptionsRequete): Observable<void> {
    return this.http.put<void>(`${this.url}/favoris/${id}`, requete, { context: contexteOptions(options) });
  }

  /** Retire l'entreprise du radar (204). */
  supprimerFavori(id: string, options?: OptionsRequete): Observable<void> {
    return this.http.delete<void>(`${this.url}/favoris/${id}`, { context: contexteOptions(options) });
  }

  /** Note une étape ; retourne le favori à jour (le statut peut avoir suivi). */
  noterEtape(id: string, requete: NoterEtapeRadarRequete, options?: OptionsRequete): Observable<EntrepriseRadar> {
    return this.http.post<EntrepriseRadar>(`${this.url}/favoris/${id}/demarches`, requete, { context: contexteOptions(options) });
  }

  /** Retire une étape notée par erreur. */
  retirerEtape(id: string, evenementId: string, options?: OptionsRequete): Observable<void> {
    return this.http.delete<void>(`${this.url}/favoris/${id}/demarches/${evenementId}`, { context: contexteOptions(options) });
  }

  /** Fixe la prochaine étape prévue ; une action vide l'efface. */
  prevoirProchaineEtape(id: string, prochaine: ProchaineEtapeRadar, options?: OptionsRequete): Observable<void> {
    return this.http.put<void>(`${this.url}/favoris/${id}/prochaine-etape`, prochaine, { context: contexteOptions(options) });
  }

  /** Courriel de candidature spontanée rédigé par l'IA, adressé au contact noté s'il y en a un. */
  redigerCourriel(id: string, options?: OptionsRequete): Observable<CourrielSpontane> {
    return this.http.post<CourrielSpontane>(`${this.url}/favoris/${id}/courriel`, null, { context: contexteOptions(options) });
  }

  /** Résumé des relations LinkedIn importées (nombre, date du dernier import). */
  resumeContacts(): Observable<ResumeContacts> {
    return this.http.get<ResumeContacts>(`${this.url}/contacts`);
  }

  /**
   * Importe le fichier Connections.csv de l'export LinkedIn. Remplace l'import précédent ;
   * un fichier sans aucune relation valide est refusé.
   */
  importerContacts(fichier: File, options?: OptionsRequete): Observable<ImportContacts> {
    const formulaire = new FormData();
    formulaire.append('fichier', fichier, fichier.name);
    return this.http.put<ImportContacts>(`${this.url}/contacts`, formulaire, { context: contexteOptions(options) });
  }

  /** Efface toutes les relations LinkedIn importées. */
  supprimerContacts(): Observable<void> {
    return this.http.delete<void>(`${this.url}/contacts`);
  }

  /** Relations LinkedIn par entreprise ; silencieux : un signal manquant ne doit pas gêner la page. */
  contactsDans(noms: string[]): Observable<ContactsEntreprise[]> {
    return this.http.post<ContactsEntreprise[]>(`${this.url}/contacts/correspondances`, { noms }, { context: contexteOptions({ silencieux: true }) });
  }

  /** Contrats publics récents par entreprise (SEAO) ; silencieux, pour la même raison. */
  contrats(noms: string[]): Observable<SignalContrats> {
    return this.http.post<SignalContrats>(`${this.url}/contrats`, { noms }, { context: contexteOptions({ silencieux: true }) });
  }
}
