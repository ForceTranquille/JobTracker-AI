import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

/** Initiales d'un nom : « Banque Nationale » → « BN », « Desjardins » → « DE ». */
export function initiales(nom: string): string {
  // Accents retirés, puis découpage sur les séparateurs usuels des raisons sociales (« Bell-Média », « A&W »).
  // Les fragments sans lettre ni chiffre (un « + » isolé, par exemple) sont écartés.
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
  // Hachage de type Java (× 31), gardé en entier non signé 32 bits par >>> 0 pour éviter un modulo négatif.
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
  /** Nom de l'entreprise, source des initiales et de la teinte. */
  readonly nom = input.required<string>();
  /** Côté du carré en pixels ; la police passe de 12 à 10 px à 24 px et moins. */
  readonly taille = input(24);
  /** Initiales affichées. */
  protected readonly lettres = computed(() => initiales(this.nom()));
  /** Numéro de teinte (1 à 8) des jetons --avatar-N-fond / --avatar-N-texte. */
  protected readonly teinte = computed(() => teinteAvatar(this.nom()));
}
