import { HttpErrorResponse } from '@angular/common/http';

import { ProblemDetails } from '../models/api.models';

/** Construit un message en français à partir d'une erreur HTTP (ProblemDetails si présent). */
export function messageErreur(erreur: HttpErrorResponse): string {
  // Statut 0 : la requête n'a jamais reçu de réponse (API arrêtée, réseau, CORS).
  if (erreur.status === 0) {
    return "Impossible de joindre l'API. Vérifiez qu'elle est démarrée.";
  }

  const probleme = lireProblemDetails(erreur.error);
  const titre = probleme?.title?.trim();
  const detail = probleme?.detail?.trim();

  if (erreur.status === 503) {
    return `Le service d'IA est indisponible : ${detail || titre || 'réessayez plus tard.'}`;
  }

  // Erreurs de validation : une puce par message, sur plusieurs lignes dans la notification.
  if (erreur.status === 400 && probleme?.errors) {
    const messages = Object.values(probleme.errors).flat().filter((m) => !!m);
    if (messages.length > 0) {
      return [titre ?? 'Données invalides.', ...messages.map((m) => `• ${m}`)].join('\n');
    }
  }

  if (titre && detail) {
    return `${titre} ${detail}`;
  }
  if (titre || detail) {
    return (titre || detail) as string;
  }

  // Pas de ProblemDetails exploitable : message générique selon le statut.
  switch (erreur.status) {
    case 401:
      return 'Session expirée ou identifiants invalides.';
    case 403:
      return 'Accès refusé.';
    case 404:
      return 'Ressource introuvable.';
    default:
      return `Une erreur est survenue (code ${erreur.status}).`;
  }
}

function lireProblemDetails(corps: unknown): ProblemDetails | null {
  if (corps && typeof corps === 'object') {
    return corps as ProblemDetails;
  }
  // Avec responseType 'text' ou 'arraybuffer', le corps d'erreur peut arriver en chaîne JSON brute.
  if (typeof corps === 'string' && corps.trim().startsWith('{')) {
    try {
      return JSON.parse(corps) as ProblemDetails;
    } catch {
      return null;
    }
  }
  return null;
}
