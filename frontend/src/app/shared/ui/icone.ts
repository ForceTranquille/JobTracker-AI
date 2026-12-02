import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

import { ICONES, NomIcone } from './icones';

/**
 * Icône SVG en ligne (Lucide). Décorative par défaut (aria-hidden) ; si « libelle » est fourni,
 * elle devient une image nommée (role="img"). Elle hérite de la couleur du texte (currentColor).
 */
@Component({
  selector: 'app-icone',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'icone' },
  template: `
    <svg
      xmlns="http://www.w3.org/2000/svg"
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      stroke-linecap="round"
      stroke-linejoin="round"
      focusable="false"
      [attr.width]="taille()"
      [attr.height]="taille()"
      [attr.stroke-width]="epaisseur()"
      [attr.aria-hidden]="libelle() ? null : 'true'"
      [attr.role]="libelle() ? 'img' : null"
      [attr.aria-label]="libelle() || null"
    >
      @for (noeud of noeuds(); track $index) {
        @let a = noeud[1];
        @switch (noeud[0]) {
          @case ('path') {
            <svg:path [attr.d]="a['d']" />
          }
          @case ('circle') {
            <svg:circle [attr.cx]="a['cx']" [attr.cy]="a['cy']" [attr.r]="a['r']" />
          }
          @case ('rect') {
            <svg:rect
              [attr.x]="a['x']"
              [attr.y]="a['y']"
              [attr.width]="a['width']"
              [attr.height]="a['height']"
              [attr.rx]="a['rx']"
              [attr.ry]="a['ry']"
            />
          }
          @case ('line') {
            <svg:line [attr.x1]="a['x1']" [attr.y1]="a['y1']" [attr.x2]="a['x2']" [attr.y2]="a['y2']" />
          }
          @case ('polyline') {
            <svg:polyline [attr.points]="a['points']" />
          }
          @case ('polygon') {
            <svg:polygon [attr.points]="a['points']" />
          }
          @case ('ellipse') {
            <svg:ellipse [attr.cx]="a['cx']" [attr.cy]="a['cy']" [attr.rx]="a['rx']" [attr.ry]="a['ry']" />
          }
        }
      }
    </svg>
  `,
  styles: `
    :host { display: inline-flex; flex: none; line-height: 0; }
    :host(.tourne) svg { animation: rotation 0.9s linear infinite; }
    @keyframes rotation { to { transform: rotate(360deg); } }
  `,
})
export class Icone {
  /** Clé du catalogue ICONES. */
  readonly nom = input.required<NomIcone>();
  /** Côté en pixels ; limité aux tailles de la grille de conception. */
  readonly taille = input<16 | 20 | 14 | 24>(16);
  /** Nom accessible ; laisser vide pour une icône décorative. */
  readonly libelle = input<string>('');

  /** Formes SVG de l'icône, rendues une à une par le gabarit (pas d'innerHTML, donc rien à assainir). */
  protected readonly noeuds = computed(() => ICONES[this.nom()]);
  /** Trait légèrement affiné en 20 px pour garder la même épaisseur perçue qu'en 16 px. */
  protected readonly epaisseur = computed(() => (this.taille() >= 20 ? 1.75 : 2));
}
