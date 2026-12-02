import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';

import { ServiceAuthentification, URL_CONNEXION } from './service-authentification';

/** Ajoute « Authorization: Bearer <jeton> » aux appels de l'API (sauf la connexion). */
export const intercepteurJeton: HttpInterceptorFn = (requete, suivant) => {
  const auth = inject(ServiceAuthentification);
  const jeton = auth.jeton();
  const estApi = requete.url.startsWith('/api/');

  // estConnecte() écarte un jeton déjà expiré mais pas encore effacé : l'API répondrait 401 de toute façon.
  // Les URL hors /api/ (ressources statiques, sites tiers) ne doivent jamais recevoir le jeton.
  if (!jeton || !estApi || requete.url === URL_CONNEXION || !auth.estConnecte()) {
    return suivant(requete);
  }
  return suivant(requete.clone({ setHeaders: { Authorization: `Bearer ${jeton}` } }));
};
