import { Injectable, inject } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { RouterStateSnapshot, TitleStrategy } from '@angular/router';

export const NOM_PRODUIT = 'JobTracker';

/** Titre du document par route : « Tableau de bord · JobTracker ». */
@Injectable()
export class StrategieTitre extends TitleStrategy {
  private readonly titre = inject(Title);

  override updateTitle(etat: RouterStateSnapshot): void {
    const titre = this.buildTitle(etat);
    this.titre.setTitle(titre ? `${titre} · ${NOM_PRODUIT}` : NOM_PRODUIT);
  }
}
