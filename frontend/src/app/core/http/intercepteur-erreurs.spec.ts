import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { provideRouter } from '@angular/router';

import { ServiceAuthentification } from '../auth/service-authentification';
import { contexteIgnorer404 } from './contexte-http';
import { intercepteurErreurs } from './intercepteur-erreurs';

describe('intercepteurErreurs', () => {
  const snackBar = { open: vi.fn() };
  const auth = { deconnexion: vi.fn() };
  let http: HttpClient;
  let controleur: HttpTestingController;

  beforeEach(() => {
    snackBar.open.mockReset();
    auth.deconnexion.mockReset();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([intercepteurErreurs])),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: MatSnackBar, useValue: snackBar },
        { provide: ServiceAuthentification, useValue: auth },
      ],
    });
    http = TestBed.inject(HttpClient);
    controleur = TestBed.inject(HttpTestingController);
  });

  it('affiche le message d’un ProblemDetails et relance l’erreur', () => {
    const echec = vi.fn();
    http.put('/api/candidatures/1/statut', {}).subscribe({ error: echec });
    controleur
      .expectOne('/api/candidatures/1/statut')
      .flush({ title: 'Règle métier non respectée.', detail: 'Transition interdite.' }, { status: 422, statusText: 'KO' });
    expect(snackBar.open).toHaveBeenCalledWith(
      'Règle métier non respectée. Transition interdite.',
      'Fermer',
      expect.anything(),
    );
    expect(echec).toHaveBeenCalled();
  });

  it('déconnecte sur 401', () => {
    http.get('/api/offres-emploi').subscribe({ error: () => undefined });
    controleur.expectOne('/api/offres-emploi').flush(null, { status: 401, statusText: 'Unauthorized' });
    expect(auth.deconnexion).toHaveBeenCalled();
  });

  it('reste silencieux sur un 404 marqué IGNORER_ERREUR_404', () => {
    http.get('/api/profil', { context: contexteIgnorer404() }).subscribe({ error: () => undefined });
    controleur.expectOne('/api/profil').flush(null, { status: 404, statusText: 'Not Found' });
    expect(snackBar.open).not.toHaveBeenCalled();
  });
});
