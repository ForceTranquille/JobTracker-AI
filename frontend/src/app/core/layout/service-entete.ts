import { Injectable, inject, signal } from '@angular/core';
import { Title } from '@angular/platform-browser';

import { NOM_PRODUIT } from './strategie-titre';

/**
 * Libellé de la page de détail affichée (dernier élément du fil d'Ariane de la barre haute).
 * Les pages de détail le définissent une fois la ressource chargée ; il est effacé à chaque navigation.
 */
@Injectable({ providedIn: 'root' })
export class ServiceEntete {
  private readonly titre = inject(Title);

  /** Libellé affiché en fin de fil d'Ariane ; null sur les pages de liste. */
  readonly courant = signal<string | null>(null);

  /**
   * Met aussi à jour le titre de l'onglet : le titre de route statique (« Candidature ») ne dit pas
   * quelle candidature est ouverte, ce qui compte pour l'historique et les lecteurs d'écran.
   */
  definirCourant(libelle: string): void {
    this.courant.set(libelle);
    this.titre.setTitle(`${libelle} · ${NOM_PRODUIT}`);
  }

  /** Appelé par la coquille à chaque changement de page ; le titre de l'onglet, lui, est remis par StrategieTitre. */
  effacer(): void {
    this.courant.set(null);
  }
}
