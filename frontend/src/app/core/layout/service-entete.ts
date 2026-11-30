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

  readonly courant = signal<string | null>(null);

  definirCourant(libelle: string): void {
    this.courant.set(libelle);
    this.titre.setTitle(`${libelle} · ${NOM_PRODUIT}`);
  }

  effacer(): void {
    this.courant.set(null);
  }
}
