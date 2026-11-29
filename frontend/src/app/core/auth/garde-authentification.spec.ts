import { provideHttpClient } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, Router, RouterStateSnapshot, UrlTree, provideRouter } from '@angular/router';

import { gardeAuthentification } from './garde-authentification';
import { CLE_SESSION } from './service-authentification';

describe('gardeAuthentification', () => {
  function executer(url: string) {
    return TestBed.runInInjectionContext(() =>
      gardeAuthentification({} as ActivatedRouteSnapshot, { url } as RouterStateSnapshot),
    );
  }

  beforeEach(() => {
    sessionStorage.clear();
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideRouter([])] });
  });

  afterEach(() => sessionStorage.clear());

  it('redirige vers /connexion avec l’URL de retour si personne n’est connecté', () => {
    const resultat = executer('/offres/42');
    expect(resultat).toBeInstanceOf(UrlTree);
    expect(TestBed.inject(Router).serializeUrl(resultat as UrlTree)).toBe('/connexion?retour=%2Foffres%2F42');
  });

  it('laisse passer quand une session valide existe', () => {
    sessionStorage.setItem(
      CLE_SESSION,
      JSON.stringify({ jeton: 'j', expireLeUtc: new Date(Date.now() + 600_000).toISOString() }),
    );
    expect(executer('/tableau')).toBe(true);
  });
});
