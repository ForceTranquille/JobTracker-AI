import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

/** Initiales d'un nom : « Banque Nationale » → « BN », « Desjardins » → « DE ». */
export function initiales(nom: string): string {
  const mots = nom
    .normalize('NFKD')
    .replace(/[̀-ͯ]/g, '')
    .split(/[\s\-_.&/]+/)
    .filter((m) => /[a-z0-9]/i.test(m));
  if (mots.length === 0) {
    return '?';
  }
  if (mots.length === 1) {
    return mots[0].slice(0, 2).toUpperCase();
  }
  return (mots[0][0] + mots[1][0]).toUpperCase();
}

/** Teinte déterministe (1 à 8) : le même nom donne toujours la même couleur. */
export function teinteAvatar(nom: string): number {
  let empreinte = 0;
  for (const caractere of nom.trim().toLowerCase()) {
    empreinte = (empreinte * 31 + caractere.charCodeAt(0)) >>> 0;
  }
  return (empreinte % 8) + 1;
}

/** Avatar d'entreprise : initiales sur une teinte déterministe. Décoratif (le nom est écrit à côté). */
@Component({
  selector: 'app-avatar',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    'aria-hidden': 'true',
    '[style.--avatar-fond]': '"var(--avatar-" + teinte() + "-fond)"',
    '[style.--avatar-texte]': '"var(--avatar-" + teinte() + "-texte)"',
    '[style.width.px]': 'taille()',
    '[style.height.px]': 'taille()',
    '[style.font-size.px]': 'taille() <= 24 ? 10 : 12',
  },
  template: `{{ lettres() }}`,
  styles: `
    :host {
      display: inline-grid; place-items: center; flex: none;
      border-radius: var(--rayon-sm);
      background: var(--avatar-fond); color: var(--avatar-texte);
      font-weight: var(--graisse-demi); letter-spacing: 0.02em; line-height: 1;
      user-select: none;
    }
  `,
})
export class Avatar {
  readonly nom = input.required<string>();
  readonly taille = input(24);
  protected readonly lettres = computed(() => initiales(this.nom()));
  protected readonly teinte = computed(() => teinteAvatar(this.nom()));
}
