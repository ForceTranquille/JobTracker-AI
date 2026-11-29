import { ChangeDetectionStrategy, Component, input } from '@angular/core';

import { DetailCandidature } from './detail-candidature';

/** Page pleine d'une candidature (/candidatures/:id) : le détail en mode « page ». */
@Component({
  selector: 'app-page-detail-candidature',
  imports: [DetailCandidature],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<app-detail-candidature [id]="id()" mode="page" />`,
})
export class PageDetailCandidature {
  /** Paramètre de route :id. */
  readonly id = input.required<string>();
}
