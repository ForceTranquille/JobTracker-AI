import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { ServiceOffresSuggerees } from './offres-suggerees.service';

describe('ServiceOffresSuggerees', () => {
  let service: ServiceOffresSuggerees;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(ServiceOffresSuggerees);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('liste les offres d’un statut, avec le score minimal facultatif', () => {
    service.lister('Ignoree', 70).subscribe();
    const requete = http.expectOne((r) => r.url === '/api/offres-suggerees');
    expect(requete.request.method).toBe('GET');
    expect(requete.request.params.get('statut')).toBe('Ignoree');
    expect(requete.request.params.get('scoreMin')).toBe('70');
    requete.flush([]);

    service.lister().subscribe();
    const parDefaut = http.expectOne((r) => r.url === '/api/offres-suggerees');
    expect(parDefaut.request.params.get('statut')).toBe('Nouvelle');
    expect(parDefaut.request.params.has('scoreMin')).toBe(false);
    parDefaut.flush([]);
  });

  it('actualise puis rafraîchit le résumé partagé', () => {
    let resultat: unknown;
    service.actualiser().subscribe((r) => (resultat = r));
    const collecte = http.expectOne('/api/offres-suggerees/actualiser');
    expect(collecte.request.method).toBe('POST');
    collecte.flush({ fournisseur: 'Exemple', recherches: 36, trouvees: 12, nouvelles: 5, analysees: 5, erreurs: [] });
    expect(resultat).toMatchObject({ nouvelles: 5 });

    http
      .expectOne('/api/offres-suggerees/resume')
      .flush({ fournisseur: 'Exemple', nombreNouvelles: 5, meilleurScore: 88, derniereCollecteUtc: '2026-11-29T12:30:00Z' });
    expect(service.resume()?.nombreNouvelles).toBe(5);
  });

  it('ignore, restaure et ajoute par POST, puis rafraîchit le résumé', () => {
    service.ignorer('o1').subscribe();
    http.expectOne('/api/offres-suggerees/o1/ignorer').flush(null, { status: 204, statusText: 'No Content' });
    http.expectOne('/api/offres-suggerees/resume').flush({ fournisseur: 'Adzuna', nombreNouvelles: 2, meilleurScore: null, derniereCollecteUtc: null });

    service.restaurer('o1').subscribe();
    http.expectOne('/api/offres-suggerees/o1/restaurer').flush(null, { status: 204, statusText: 'No Content' });
    http.expectOne('/api/offres-suggerees/resume').flush({ fournisseur: 'Adzuna', nombreNouvelles: 3, meilleurScore: null, derniereCollecteUtc: null });

    let ajout: unknown;
    service.ajouter('o1').subscribe((r) => (ajout = r));
    const requete = http.expectOne('/api/offres-suggerees/o1/ajouter');
    expect(requete.request.method).toBe('POST');
    requete.flush({ candidatureId: 'c1', offreEmploiId: 'e1' }, { status: 201, statusText: 'Created' });
    http.expectOne('/api/offres-suggerees/resume').flush({ fournisseur: 'Adzuna', nombreNouvelles: 2, meilleurScore: null, derniereCollecteUtc: null });

    expect(ajout).toEqual({ candidatureId: 'c1', offreEmploiId: 'e1' });
    expect(service.resume()?.nombreNouvelles).toBe(2);
  });

  it('un échec du résumé est silencieux et vide la pastille', () => {
    service.rafraichirResume();
    http.expectOne('/api/offres-suggerees/resume').flush({ title: 'Erreur' }, { status: 500, statusText: 'Erreur' });
    expect(service.resume()).toBeNull();
  });
});
