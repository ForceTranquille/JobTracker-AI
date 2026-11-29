import { Routes } from '@angular/router';

import { gardeAuthentification } from './core/auth/garde-authentification';

export const routes: Routes = [
  {
    path: 'connexion',
    title: 'Connexion · JobTracker-AI',
    loadComponent: () => import('./features/connexion/connexion').then((m) => m.PageConnexion),
  },
  {
    path: '',
    canActivate: [gardeAuthentification],
    loadComponent: () => import('./core/layout/coquille').then((m) => m.Coquille),
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'tableau' },
      {
        path: 'tableau',
        title: 'Tableau · JobTracker-AI',
        loadComponent: () => import('./features/tableau/tableau').then((m) => m.PageTableau),
      },
      {
        path: 'offres',
        title: 'Offres · JobTracker-AI',
        loadComponent: () => import('./features/offres/liste-offres').then((m) => m.PageListeOffres),
      },
      {
        path: 'offres/nouvelle',
        title: 'Nouvelle offre · JobTracker-AI',
        loadComponent: () =>
          import('./features/offres/formulaire-offre').then((m) => m.PageFormulaireOffre),
      },
      {
        path: 'offres/:id',
        title: "Détail de l'offre · JobTracker-AI",
        loadComponent: () => import('./features/offres/detail-offre').then((m) => m.PageDetailOffre),
      },
      {
        path: 'candidatures/:id',
        title: 'Candidature · JobTracker-AI',
        loadComponent: () =>
          import('./features/candidatures/detail-candidature').then((m) => m.PageDetailCandidature),
      },
      {
        path: 'profil',
        title: 'Profil · JobTracker-AI',
        loadComponent: () => import('./features/profil/profil').then((m) => m.PageProfil),
      },
      {
        path: 'competences',
        title: 'Compétences à apprendre · JobTracker-AI',
        loadComponent: () =>
          import('./features/competences/competences').then((m) => m.PageCompetences),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
