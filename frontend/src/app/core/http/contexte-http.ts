import { HttpContext, HttpContextToken } from '@angular/common/http';

/**
 * Quand ce jeton vaut true, l'intercepteur d'erreurs laisse passer une réponse 404 sans afficher
 * de message : l'appelant la traite lui-même (ex. GET /api/profil avant la création du profil).
 */
export const IGNORER_ERREUR_404 = new HttpContextToken<boolean>(() => false);

/**
 * Quand ce jeton vaut true, l'intercepteur n'affiche aucune notification d'erreur (hors 401) :
 * l'appelant présente lui-même l'erreur, en ligne ou sous forme d'avertissement non bloquant
 * (ex. création en une étape, déplacement sur le Kanban, connexion).
 */
export const ERREURS_GEREES_PAR_APPELANT = new HttpContextToken<boolean>(() => false);

/** Options communes des services HTTP. */
export interface OptionsRequete {
  /** L'appelant affiche lui-même l'erreur : pas de notification automatique. */
  silencieux?: boolean;
}

/** Contexte prêt à l'emploi pour ignorer les 404. */
export function contexteIgnorer404(): HttpContext {
  return new HttpContext().set(IGNORER_ERREUR_404, true);
}

/** Contexte des requêtes dont l'appelant gère l'erreur (undefined si non silencieux). */
export function contexteOptions(options?: OptionsRequete): HttpContext | undefined {
  return options?.silencieux ? new HttpContext().set(ERREURS_GEREES_PAR_APPELANT, true) : undefined;
}
