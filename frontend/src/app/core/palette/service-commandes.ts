import { Injectable, inject } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, catchError, forkJoin, map, of } from 'rxjs';

import { ServiceNouvelleCandidature } from '../actions/service-nouvelle-candidature';
import { ServiceCandidatures } from '../services/candidatures.service';
import { ServiceEntreprises } from '../services/entreprises.service';
import { ServiceOffresEmploi } from '../services/offres-emploi.service';
import { ServiceTheme } from '../theme/service-theme';
import { Commande } from './commandes';
import { LIBELLES_STATUT } from '../../shared/libelles';

/** Source des commandes de la palette : actions, navigation et recherche dans les données. */
@Injectable({ providedIn: 'root' })
export class ServiceCommandes {
  private readonly router = inject(Router);
  private readonly theme = inject(ServiceTheme);
  private readonly nouvelleCandidature = inject(ServiceNouvelleCandidature);
  private readonly candidatures = inject(ServiceCandidatures);
  private readonly offres = inject(ServiceOffresEmploi);
  private readonly entreprises = inject(ServiceEntreprises);

  /** Actions et destinations toujours disponibles, sans appel réseau : la palette les montre tout de suite. */
  commandesFixes(): Commande[] {
    // Fabrique des entrées « Aller à » : l'id est préfixé pour ne pas entrer en collision avec les actions.
    const aller = (id: string, libelle: string, lien: string, icone: Commande['icone'], motsCles = ''): Commande => ({
      id: `aller-${id}`,
      libelle,
      groupe: 'Aller à',
      icone,
      motsCles,
      executer: () => void this.router.navigateByUrl(lien),
    });
    return [
      {
        id: 'nouvelle-candidature',
        libelle: 'Nouvelle candidature',
        groupe: 'Actions',
        icone: 'ajouter',
        motsCles: 'créer ajouter offre postuler',
        executer: () => void this.nouvelleCandidature.ouvrir(),
      },
      {
        id: 'nouvelle-offre',
        libelle: 'Nouvelle offre seule',
        groupe: 'Actions',
        icone: 'offres',
        motsCles: 'créer ajouter',
        executer: () => void this.router.navigateByUrl('/offres/nouvelle'),
      },
      {
        id: 'theme-clair',
        libelle: 'Thème clair',
        groupe: 'Actions',
        icone: 'clair',
        motsCles: 'apparence couleur',
        executer: () => this.theme.definir('clair'),
      },
      {
        id: 'theme-sombre',
        libelle: 'Thème sombre',
        groupe: 'Actions',
        icone: 'sombre',
        motsCles: 'apparence couleur nuit',
        executer: () => this.theme.definir('sombre'),
      },
      {
        id: 'theme-systeme',
        libelle: 'Thème du système',
        groupe: 'Actions',
        icone: 'systeme',
        motsCles: 'apparence automatique',
        executer: () => this.theme.definir('systeme'),
      },
      aller('tableau-de-bord', 'Tableau de bord', '/tableau-de-bord', 'tableauDeBord', 'accueil'),
      aller('candidatures', 'Candidatures', '/candidatures', 'candidatures', 'kanban tableau'),
      aller('offres', 'Offres', '/offres', 'offres', 'emplois postes'),
      aller('offres-suggerees', 'Offres suggérées', '/offres-suggerees', 'suggestions', 'adzuna collecte nouvelles'),
      aller('postes', 'Recherche de postes', '/postes', 'recherche', 'emplois canada province cnp métier'),
      aller('competences', 'Compétences à apprendre', '/competences', 'apprendre', 'manques formation'),
      aller('profil', 'Profil', '/profil', 'profil', 'cv compétences'),
    ];
  }

  /** Candidatures et offres, pour la recherche par titre ou entreprise. Liste vide en cas d'erreur. */
  chargerRecherche(): Observable<Commande[]> {
    return forkJoin({
      candidatures: this.candidatures.lister(),
      offres: this.offres.lister(),
      entreprises: this.entreprises.lister(),
    }).pipe(
      map(({ candidatures, offres, entreprises }) => {
        // Les candidatures ne portent que l'id de l'offre : on joint en mémoire pour afficher titre et entreprise.
        const nomEntreprise = new Map(entreprises.map((e) => [e.id, e.nom]));
        const offreParId = new Map(offres.map((o) => [o.id, o]));
        const resultats: Commande[] = candidatures.map((c) => {
          const offre = offreParId.get(c.offreEmploiId);
          const entreprise = offre ? (nomEntreprise.get(offre.entrepriseId) ?? '') : '';
          return {
            id: `candidature-${c.id}`,
            libelle: offre?.titre ?? 'Candidature',
            detail: [entreprise, LIBELLES_STATUT[c.statut]].filter(Boolean).join(' – '),
            groupe: 'Candidatures',
            icone: 'candidatures',
            executer: () => void this.router.navigate(['/candidatures', c.id]),
          };
        });
        for (const o of offres) {
          resultats.push({
            id: `offre-${o.id}`,
            libelle: o.titre,
            detail: nomEntreprise.get(o.entrepriseId) ?? '',
            motsCles: o.localisation ?? '',
            groupe: 'Offres',
            icone: 'offres',
            executer: () => void this.router.navigate(['/offres', o.id]),
          });
        }
        return resultats;
      }),
      // Un échec ne doit pas bloquer la palette : les commandes fixes restent utilisables.
      catchError(() => of([] as Commande[])),
    );
  }
}
