import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';

import { ServiceOffresEmploi } from '../../../core/services/offres-emploi.service';
import { ServiceOffresSuggerees } from '../../../core/services/offres-suggerees.service';
import { ServiceProfil } from '../../../core/services/profil.service';
import { DUREE_CACHE_MS, ServiceContexteCandidature } from './service-contexte-candidature';

describe('ServiceContexteCandidature', () => {
  let appels: { profil: number; offres: number; suggerees: string[] };

  function creer(suggereesEnPanne = false): ServiceContexteCandidature {
    appels = { profil: 0, offres: 0, suggerees: [] };
    TestBed.configureTestingModule({
      providers: [
        { provide: ServiceProfil, useValue: { obtenir: () => (appels.profil++, of(null)) } },
        {
          provide: ServiceOffresEmploi,
          useValue: { lister: () => (appels.offres++, of([{ id: 'o1', titre: 'Dév .NET', salaire: null }])) },
        },
        {
          provide: ServiceOffresSuggerees,
          useValue: {
            lister: (statut: string) => {
              appels.suggerees.push(statut);
              return suggereesEnPanne ? throwError(() => new Error('panne')) : of([{ id: 's1', titre: 'Dév Angular', salaire: null }]);
            },
          },
        },
      ],
    });
    return TestBed.inject(ServiceContexteCandidature);
  }

  it('ne charge qu’une fois pour plusieurs candidatures ouvertes', () => {
    const service = creer();
    service.obtenir(0).subscribe();
    service.obtenir(1000).subscribe();
    expect(appels.offres).toBe(1);
    expect(appels.profil).toBe(1);
  });

  it('ne lit que les nouvelles suggestions (une suggestion ajoutée est déjà une offre)', () => {
    const service = creer();
    let ids: string[] = [];
    service.obtenir(0).subscribe((c) => (ids = c.offres.map((o) => o.id)));
    expect(appels.suggerees).toEqual(['Nouvelle']);
    expect(ids).toEqual(['o1', 's1']);
  });

  it('recharge après expiration ou invalidation', () => {
    const service = creer();
    service.obtenir(0).subscribe();
    service.obtenir(DUREE_CACHE_MS + 1).subscribe();
    service.invalider();
    service.obtenir(DUREE_CACHE_MS + 2).subscribe();
    expect(appels.offres).toBe(3);
  });

  it('tolère une panne des suggestions', () => {
    const service = creer(true);
    let ids: string[] = [];
    service.obtenir(0).subscribe((c) => (ids = c.offres.map((o) => o.id)));
    expect(ids).toEqual(['o1']);
  });
});
