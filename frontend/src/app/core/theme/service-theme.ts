import { DOCUMENT } from '@angular/common';
import { Injectable, effect, inject, signal } from '@angular/core';

import { ecrireLocal, lireLocal } from './stockage-local';

export type PreferenceTheme = 'systeme' | 'clair' | 'sombre';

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

  readonly preference = signal<PreferenceTheme>(lirePreference());

  constructor() {
    effect(() => {
      const preference = this.preference();
      if (preference === 'systeme') {
        this.racine.removeAttribute('data-theme');
      } else {
        this.racine.setAttribute('data-theme', preference === 'sombre' ? 'dark' : 'light');
      }
      ecrireLocal(CLE_THEME, preference);
    });
  }

  definir(preference: PreferenceTheme): void {
    this.preference.set(preference);
  }
}

function lirePreference(): PreferenceTheme {
  const valeur = lireLocal(CLE_THEME);
  return VALEURS.includes(valeur as PreferenceTheme) ? (valeur as PreferenceTheme) : 'systeme';
}
