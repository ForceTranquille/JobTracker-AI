import { BreakpointObserver, Breakpoints } from '@angular/cdk/layout';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatListModule } from '@angular/material/list';
import { MatSidenavModule } from '@angular/material/sidenav';
import { MatToolbarModule } from '@angular/material/toolbar';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { map } from 'rxjs';

import { ServiceAuthentification } from '../auth/service-authentification';

interface LienNavigation {
  chemin: string;
  libelle: string;
  icone: string;
}

/** Mise en page de l'application connectée : barre d'outils + navigation latérale adaptative. */
@Component({
  selector: 'app-coquille',
  imports: [
    MatToolbarModule,
    MatSidenavModule,
    MatListModule,
    MatIconModule,
    MatButtonModule,
    RouterOutlet,
    RouterLink,
    RouterLinkActive,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './coquille.html',
  styleUrl: './coquille.scss',
})
export class Coquille {
  private readonly auth = inject(ServiceAuthentification);

  protected readonly estMobile = toSignal(
    inject(BreakpointObserver)
      .observe([Breakpoints.XSmall, Breakpoints.Small])
      .pipe(map((etat) => etat.matches)),
    { initialValue: false },
  );

  protected readonly liens: LienNavigation[] = [
    { chemin: '/tableau', libelle: 'Tableau', icone: 'view_kanban' },
    { chemin: '/offres', libelle: 'Offres', icone: 'work' },
    { chemin: '/profil', libelle: 'Profil', icone: 'person' },
    { chemin: '/competences', libelle: 'Compétences à apprendre', icone: 'school' },
  ];

  protected deconnexion(): void {
    this.auth.deconnexion();
  }
}
