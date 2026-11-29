import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';
import { catchError, throwError } from 'rxjs';

import { ServiceAuthentification, URL_CONNEXION } from '../auth/service-authentification';
import { ERREURS_GEREES_PAR_APPELANT, IGNORER_ERREUR_404 } from './contexte-http';
import { messageErreur } from './message-erreur';

/**
 * Traduit les erreurs HTTP en messages pour l'utilisateur (MatSnackBar) :
 * - 401 (hors connexion) : déconnexion et retour à /connexion ;
 * - ProblemDetails : titre / détail, et pour 400 la liste des erreurs de validation ;
 * - 503 : « Le service d'IA est indisponible : … ».
 * Une requête marquée ERREURS_GEREES_PAR_APPELANT n'affiche rien (sauf 401) : l'appelant présente l'erreur.
 * L'erreur est toujours relancée pour que l'appelant puisse réagir (ex. annuler un déplacement).
 */
export const intercepteurErreurs: HttpInterceptorFn = (requete, suivant) => {
  const auth = inject(ServiceAuthentification);
  const snackBar = inject(MatSnackBar);

  return suivant(requete).pipe(
    catchError((erreur: unknown) => {
      if (!(erreur instanceof HttpErrorResponse)) {
        return throwError(() => erreur);
      }
      if (erreur.status === 404 && requete.context.get(IGNORER_ERREUR_404)) {
        return throwError(() => erreur);
      }
      if (erreur.status === 401 && requete.url !== URL_CONNEXION) {
        auth.deconnexion();
        snackBar.open('Votre session a expiré. Veuillez vous reconnecter.', 'Fermer', {
          duration: 6000,
        });
        return throwError(() => erreur);
      }
      if (requete.context.get(ERREURS_GEREES_PAR_APPELANT)) {
        return throwError(() => erreur);
      }
      snackBar.open(messageErreur(erreur), 'Fermer', {
        duration: 10000,
        panelClass: 'snack-erreur',
      });
      return throwError(() => erreur);
    }),
  );
};
