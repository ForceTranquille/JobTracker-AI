import { registerLocaleData } from '@angular/common';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import localeFrCa from '@angular/common/locales/fr-CA';
import { ApplicationConfig, LOCALE_ID, provideBrowserGlobalErrorListeners } from '@angular/core';
import { MAT_DATE_LOCALE, provideNativeDateAdapter } from '@angular/material/core';
import { MAT_FORM_FIELD_DEFAULT_OPTIONS } from '@angular/material/form-field';
import { provideRouter, withComponentInputBinding } from '@angular/router';

import { routes } from './app.routes';
import { intercepteurJeton } from './core/auth/intercepteur-jeton';
import { intercepteurErreurs } from './core/http/intercepteur-erreurs';

registerLocaleData(localeFrCa);

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes, withComponentInputBinding()),
    // Ordre : le jeton est ajouté avant que la réponse ne soit traitée par l'intercepteur d'erreurs.
    provideHttpClient(withInterceptors([intercepteurJeton, intercepteurErreurs])),
    { provide: LOCALE_ID, useValue: 'fr-CA' },
    { provide: MAT_DATE_LOCALE, useValue: 'fr-CA' },
    provideNativeDateAdapter(),
    { provide: MAT_FORM_FIELD_DEFAULT_OPTIONS, useValue: { appearance: 'outline' } },
  ],
};
