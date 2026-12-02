/** Accès protégé à localStorage (navigation privée, stockage bloqué, aperçus) : jamais d'exception. */
export function lireLocal(cle: string): string | null {
  try {
    return localStorage.getItem(cle);
  } catch {
    return null;
  }
}

/** Écrit sans jamais lever : en cas d'échec, la valeur vit seulement en mémoire jusqu'au rechargement. */
export function ecrireLocal(cle: string, valeur: string): void {
  try {
    localStorage.setItem(cle, valeur);
  } catch {
    // Préférence conservée en mémoire seulement.
  }
}
