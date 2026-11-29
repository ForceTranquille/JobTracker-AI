import { HttpContext, HttpContextToken } from '@angular/common/http';

/**
 * Quand ce jeton vaut true, l'intercepteur d'erreurs laisse passer une réponse 404 sans afficher
 * de message : l'appelant la traite lui-même (ex. GET /api/profil avant la création du profil).
 */
export const IGNORER_ERREUR_404 = new HttpContextToken<boolean>(() => false);

/** Contexte prêt à l'emploi pour ignorer les 404. */
export function contexteIgnorer404(): HttpContext {
  return new HttpContext().set(IGNORER_ERREUR_404, true);
}
