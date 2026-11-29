import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

/** Pastille colorée affichant un score de correspondance (0 à 100). */
@Component({
  selector: 'app-badge-score',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<span class="badge" [class]="niveau()" [attr.aria-label]="'Score ' + valeur() + ' sur 100'">{{ valeur() }}</span>`,
  styles: `
    .badge {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      min-width: 2.25rem;
      padding: 0.1rem 0.5rem;
      border-radius: 999px;
      font-weight: 600;
      font-size: 0.8rem;
      color: #fff;
    }
    .eleve { background: #2e7d32; }
    .moyen { background: #ef6c00; }
    .faible { background: #c62828; }
  `,
})
export class BadgeScore {
  readonly valeur = input.required<number>();
  protected readonly niveau = computed(() => {
    const v = this.valeur();
    return v >= 70 ? 'badge eleve' : v >= 40 ? 'badge moyen' : 'badge faible';
  });
}
