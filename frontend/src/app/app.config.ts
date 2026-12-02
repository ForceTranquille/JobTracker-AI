import { registerLocaleData } from '@angular/common';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import localeFrCa from '@angular/common/locales/fr-CA';
import { ApplicationConfig, LOCALE_ID, provideBrowserGlobalErrorListeners } from '@angular/core';
import { MAT_SNACK_BAR_DEFAULT_OPTIONS, MatSnackBarConfig } from '@angular/material/snack-bar';
import { TitleStrategy, provideRouter, withComponentInputBinding, withInMemoryScrolling } from '@angular/router';

import { routes } from './app.routes';
import { intercepteurJeton } from './core/auth/intercepteur-jeton';
import { intercepteurErreurs } from './core/http/intercepteur-erreurs';
import { StrategieTitre } from './core/layout/strategie-titre';

// Données de locale fr-CA pour les pipes date, nombre et devise (LOCALE_ID ci-dessous).
registerLocaleData(localeFrCa);

/** Notifications : en bas à droite, annoncées poliment (n'interrompent pas le lecteur d'écran). */
const OPTIONS_NOTIFICATIONS: MatSnackBarConfig = {
  politeness: 'polite',
  horizontalPosition: 'end',
  verticalPosition: 'bottom',
  duration: 5000,
};

/** Configuration de démarrage de l'application (main.ts). */
export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    // withComponentInputBinding : les paramètres de route (:id) et de requête arrivent en input() des pages.
    // scrollPositionRestoration 'top' : chaque nouvelle page s'ouvre en haut, pas à la position de la précédente.
    provideRouter(routes, withComponentInputBinding(), withInMemoryScrolling({ scrollPositionRestoration: 'top' })),
    { provide: TitleStrategy, useClass: StrategieTitre },
    // Ordre : le jeton est ajouté avant que la réponse ne soit traitée par l'intercepteur d'erreurs.
    provideHttpClient(withInterceptors([intercepteurJeton, intercepteurErreurs])),
    { provide: LOCALE_ID, useValue: 'fr-CA' },
    { provide: MAT_SNACK_BAR_DEFAULT_OPTIONS, useValue: OPTIONS_NOTIFICATIONS },
  ],
};
