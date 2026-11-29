import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { CLE_SESSION, ServiceAuthentification, URL_CONNEXION } from './service-authentification';

function dansMinutes(minutes: number): string {
  return new Date(Date.now() + minutes * 60_000).toISOString();
}

describe('ServiceAuthentification', () => {
  beforeEach(() => {
    sessionStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([{ path: 'connexion', children: [] }])],
    });
  });

  afterEach(() => sessionStorage.clear());

  it('mémorise le jeton reçu à la connexion et passe à l’état connecté', () => {
    const service = TestBed.inject(ServiceAuthentification);
    const http = TestBed.inject(HttpTestingController);
    expect(service.estConnecte()).toBe(false);

    service.connexion('rabi', 'secret').subscribe();
    const requete = http.expectOne(URL_CONNEXION);
    expect(requete.request.method).toBe('POST');
    expect(requete.request.body).toEqual({ nomUtilisateur: 'rabi', motDePasse: 'secret' });
    const expireLeUtc = dansMinutes(60);
    requete.flush({ jeton: 'abc.def.ghi', expireLeUtc });

    expect(service.estConnecte()).toBe(true);
    expect(service.jeton()).toBe('abc.def.ghi');
    expect(JSON.parse(sessionStorage.getItem(CLE_SESSION)!)).toEqual({ jeton: 'abc.def.ghi', expireLeUtc });
    http.verify();
  });

  it('restaure une session valide depuis sessionStorage', () => {
    sessionStorage.setItem(CLE_SESSION, JSON.stringify({ jeton: 'j', expireLeUtc: dansMinutes(30) }));
    const service = TestBed.inject(ServiceAuthentification);
    expect(service.estConnecte()).toBe(true);
    expect(service.jeton()).toBe('j');
  });

  it('n’est pas connecté si le jeton stocké est expiré, et le supprime', () => {
    sessionStorage.setItem(CLE_SESSION, JSON.stringify({ jeton: 'vieux', expireLeUtc: dansMinutes(-1) }));
    const service = TestBed.inject(ServiceAuthentification);
    expect(service.estConnecte()).toBe(false);
    expect(service.jeton()).toBeNull();
    expect(sessionStorage.getItem(CLE_SESSION)).toBeNull();
  });

  it('ignore un contenu de stockage illisible', () => {
    sessionStorage.setItem(CLE_SESSION, '{pas du json');
    expect(TestBed.inject(ServiceAuthentification).estConnecte()).toBe(false);
  });

  it('se déconnecte automatiquement à l’expiration du jeton', () => {
    vi.useFakeTimers();
    try {
      sessionStorage.setItem(CLE_SESSION, JSON.stringify({ jeton: 'j', expireLeUtc: dansMinutes(1) }));
      const service = TestBed.inject(ServiceAuthentification);
      expect(service.estConnecte()).toBe(true);
      vi.advanceTimersByTime(61_000);
      expect(service.estConnecte()).toBe(false);
    } finally {
      vi.useRealTimers();
    }
  });

  it('efface la session à la déconnexion', () => {
    sessionStorage.setItem(CLE_SESSION, JSON.stringify({ jeton: 'j', expireLeUtc: dansMinutes(30) }));
    const service = TestBed.inject(ServiceAuthentification);
    service.deconnexion();
    expect(service.estConnecte()).toBe(false);
    expect(sessionStorage.getItem(CLE_SESSION)).toBeNull();
  });
});
