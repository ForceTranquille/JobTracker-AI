import { ElementRef, Injector, afterNextRender } from '@angular/core';

/**
 * Après le prochain rendu (les attributs aria-invalid sont alors à jour), place le focus sur le
 * premier champ invalide du composant : l'utilisateur au clavier arrive directement sur l'erreur.
 */
export function focaliserPremiereErreur(hote: ElementRef<HTMLElement>, injecteur: Injector): void {
  afterNextRender(
    () => hote.nativeElement.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus(),
    {
      injector: injecteur,
    },
  );
}
