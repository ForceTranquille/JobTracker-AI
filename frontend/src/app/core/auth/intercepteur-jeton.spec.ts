import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { intercepteurJeton } from './intercepteur-jeton';
import { CLE_SESSION, URL_CONNEXION } from './service-authentification';

describe('intercepteurJeton', () => {
  function configurer(session: { jeton: string; expireLeUtc: string } | null) {
    sessionStorage.clear();
    if (session) {
      sessionStorage.setItem(CLE_SESSION, JSON.stringify(session));
    }
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([intercepteurJeton])),
        provideHttpClientTesting(),
        provideRouter([]),
      ],
    });
    return { http: TestBed.inject(HttpClient), controleur: TestBed.inject(HttpTestingController) };
  }

  afterEach(() => sessionStorage.clear());

  it('ajoute l’en-tête Authorization: Bearer aux appels de l’API', () => {
    const { http, controleur } = configurer({
      jeton: 'mon-jeton',
      expireLeUtc: new Date(Date.now() + 3_600_000).toISOString(),
    });
    http.get('/api/candidatures').subscribe();
    const requete = controleur.expectOne('/api/candidatures');
    expect(requete.request.headers.get('Authorization')).toBe('Bearer mon-jeton');
    requete.flush([]);
    controleur.verify();
  });

  it('n’ajoute rien à la requête de connexion', () => {
    const { http, controleur } = configurer({
      jeton: 'mon-jeton',
      expireLeUtc: new Date(Date.now() + 3_600_000).toISOString(),
    });
    http.post(URL_CONNEXION, {}).subscribe();
    expect(controleur.expectOne(URL_CONNEXION).request.headers.has('Authorization')).toBe(false);
  });

  it('n’ajoute rien sans session', () => {
    const { http, controleur } = configurer(null);
    http.get('/api/offres-emploi').subscribe();
    expect(controleur.expectOne('/api/offres-emploi').request.headers.has('Authorization')).toBe(false);
  });
});
