import { DOCUMENT } from '@angular/common';
import { Injectable, effect, inject, signal } from '@angular/core';

import { ecrireLocal, lireLocal } from './stockage-local';

/** Choix de l'utilisateur ; « systeme » suit le réglage du système d'exploitation. */
export type PreferenceTheme = 'systeme' | 'clair' | 'sombre';

/** Clé localStorage du thème ; public/theme-initial.js lit la même, ne pas la renommer d'un seul côté. */
export const CLE_THEME = 'jobtracker.theme';

const VALEURS: readonly PreferenceTheme[] = ['systeme', 'clair', 'sombre'];

/**
 * Thème clair / sombre. « systeme » suit prefers-color-scheme (aucun attribut) ; « clair » et « sombre »
 * posent data-theme="light" | "dark" sur <html>. Le choix est mémorisé dans localStorage (try/catch).
 * index.html applique déjà la préférence avant le démarrage d'Angular pour éviter un flash.
 */
@Injectable({ providedIn: 'root' })
export class ServiceTheme {
  private readonly racine = inject(DOCUMENT).documentElement;

  /** Préférence courante ; une valeur stockée inconnue ou illisible retombe sur « systeme ». */
  readonly preference = signal<PreferenceTheme>(lirePreference());

  constructor() {
    // Un seul effet applique et mémorise la préférence : définir() n'a qu'à changer le signal.
    effect(() => {
      const preference = this.preference();
      // Pas d'attribut en mode système : les feuilles de style retombent sur prefers-color-scheme.
      if (preference === 'systeme') {
        this.racine.removeAttribute('data-theme');
      } else {
        this.racine.setAttribute('data-theme', preference === 'sombre' ? 'dark' : 'light');
      }
      ecrireLocal(CLE_THEME, preference);
    });
  }

  /** Change le thème ; appliqué et mémorisé par l'effet du constructeur. */
  definir(preference: PreferenceTheme): void {
    this.preference.set(preference);
  }
}

function lirePreference(): PreferenceTheme {
  const valeur = lireLocal(CLE_THEME);
  return VALEURS.includes(valeur as PreferenceTheme) ? (valeur as PreferenceTheme) : 'systeme';
}
