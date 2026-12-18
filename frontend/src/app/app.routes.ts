import { Routes } from '@angular/router';

import { gardeAuthentification } from './core/auth/garde-authentification';
import type { DonneesRouteCoquille } from './core/layout/coquille';
import { gardeModificationsNonEnregistrees } from './shared/garde-modifications';

// Section parente affichée dans le fil d'Ariane des pages de détail.
const sectionCandidatures: DonneesRouteCoquille = { section: { libelle: 'Candidatures', lien: '/candidatures' } };
const sectionOffres: DonneesRouteCoquille = { section: { libelle: 'Offres', lien: '/offres' } };

/** Les titres sont complétés par StrategieTitre : « Tableau de bord · JobTracker ». */
export const routes: Routes = [
  {
    path: 'connexion',
    title: 'Connexion',
    loadComponent: () => import('./features/connexion/connexion').then((m) => m.PageConnexion),
  },
  {
    path: '',
    canActivate: [gardeAuthentification],
    loadComponent: () => import('./core/layout/coquille').then((m) => m.Coquille),
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'tableau-de-bord' },
      {
        path: 'tableau-de-bord',
        title: 'Tableau de bord',
        loadComponent: () =>
          import('./features/tableau-de-bord/tableau-de-bord').then((m) => m.PageTableauDeBord),
      },
      {
        path: 'candidatures',
        title: 'Candidatures',
        data: { pleineLargeur: true } satisfies DonneesRouteCoquille,
        loadComponent: () => import('./features/candidatures/kanban/kanban').then((m) => m.PageKanban),
      },
      {
        path: 'candidatures/:id',
        title: 'Candidature',
        data: sectionCandidatures,
        loadComponent: () =>
          import('./features/candidatures/detail/page-detail-candidature').then((m) => m.PageDetailCandidature),
      },
      // Ancienne adresse du Kanban.
      { path: 'tableau', pathMatch: 'full', redirectTo: 'candidatures' },
      {
        path: 'offres',
        title: 'Offres',
        loadComponent: () => import('./features/offres/liste-offres').then((m) => m.PageListeOffres),
      },
      {
        path: 'offres/nouvelle',
        title: 'Nouvelle offre',
        data: sectionOffres,
        loadComponent: () => import('./features/offres/formulaire-offre').then((m) => m.PageFormulaireOffre),
      },
      {
        path: 'offres/:id/modifier',
        title: 'Modifier l’offre',
        data: sectionOffres,
        loadComponent: () => import('./features/offres/formulaire-offre').then((m) => m.PageFormulaireOffre),
      },
      {
        path: 'offres/:id',
        title: 'Offre',
        data: sectionOffres,
        loadComponent: () => import('./features/offres/detail-offre').then((m) => m.PageDetailOffre),
      },
      {
        path: 'offres-suggerees',
        title: 'Offres suggérées',
        loadComponent: () =>
          import('./features/offres-suggerees/page-offres-suggerees').then((m) => m.PageOffresSuggerees),
      },
      {
        path: 'veilles',
        title: 'Veilles',
        loadComponent: () => import('./features/veilles/page-veilles').then((m) => m.PageVeilles),
      },
      {
        path: 'postes',
        title: 'Recherche de postes',
        loadComponent: () => import('./features/postes/page-postes').then((m) => m.PagePostes),
      },
      {
        path: 'radar',
        title: 'Radar d’embauche',
        loadComponent: () => import('./features/radar/page-radar').then((m) => m.PageRadar),
      },
      {
        path: 'competences',
        title: 'Compétences à apprendre',
        loadComponent: () => import('./features/competences/competences').then((m) => m.PageCompetences),
      },
      {
        path: 'rapports',
        title: 'Rapports',
        loadComponent: () => import('./features/rapports/page-rapports').then((m) => m.PageRapports),
      },
      {
        path: 'fonction-publique',
        title: 'Fonction publique',
        loadComponent: () =>
          import('./features/fonction-publique/page-fonction-publique').then((m) => m.PageFonctionPublique),
      },
      {
        path: 'diplomes',
        title: 'Diplômes',
        loadComponent: () => import('./features/diplomes/page-diplomes').then((m) => m.PageDiplomes),
      },
      {
        path: 'profil',
        title: 'Profil',
        canDeactivate: [gardeModificationsNonEnregistrees],
        loadComponent: () => import('./features/profil/profil').then((m) => m.PageProfil),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
