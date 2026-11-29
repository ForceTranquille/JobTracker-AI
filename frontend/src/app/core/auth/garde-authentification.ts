import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';

import { ServiceAuthentification } from './service-authentification';

/** Laisse passer si une session valide existe ; sinon redirige vers /connexion?retour=<url>. */
export const gardeAuthentification: CanActivateFn = (_route, etat) => {
  const auth = inject(ServiceAuthentification);
  if (auth.estConnecte()) {
    return true;
  }
  return inject(Router).createUrlTree(['/connexion'], { queryParams: { retour: etat.url } });
};
