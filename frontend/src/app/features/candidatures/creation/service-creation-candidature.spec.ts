import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { provideRouter } from '@angular/router';

import { intercepteurErreurs } from '../../../core/http/intercepteur-erreurs';
import {
  AVERTISSEMENT_ANALYSE,
  AVERTISSEMENT_SCORE,
  EchecCreation,
  EntreeCreation,
  ResultatCreation,
  ServiceCreationCandidature,
} from './service-creation-candidature';

const ENTREE: EntreeCreation = {
  entreprise: { id: null, nom: 'Ubisoft' },
  titre: 'Développeur outils',
  description: 'Texte de l’offre',
  url: null,
  localisation: null,
  typeEmploi: 'TempsPlein',
  modeTravail: 'Hybride',
};

describe('ServiceCreationCandidature (création en une étape)', () => {
  let http: HttpTestingController;
  let service: ServiceCreationCandidature;
  const snackBar = { open: vi.fn() };

  beforeEach(() => {
    snackBar.open.mockReset();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([intercepteurErreurs])),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: MatSnackBar, useValue: snackBar },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    service = TestBed.inject(ServiceCreationCandidature);
  });

  afterEach(() => http.verify());

  function repondre(methode: string, url: string, corps: object, status = 200): void {
    const requete = http.expectOne((r) => r.method === methode && r.url === url);
    requete.flush(corps, { status, statusText: status >= 400 ? 'Erreur' : 'OK' });
  }

  it('enchaîne entreprise → offre → analyse → candidature → score', () => {
    const execution = service.nouvelleExecution();
    let resultat: ResultatCreation | undefined;
    execution.executer(ENTREE).subscribe((r) => (resultat = r));

    const entreprise = http.expectOne('/api/entreprises');
    expect(entreprise.request.body).toEqual({ nom: 'Ubisoft' });
    expect(execution.etats().entreprise).toBe('enCours');
    entreprise.flush({ id: 'e1' }, { status: 201, statusText: 'Created' });

    const offre = http.expectOne('/api/offres-emploi');
    expect(offre.request.body).toMatchObject({
      titre: 'Développeur outils',
      entrepriseId: 'e1',
      modeTravail: 'Hybride',
    });
    offre.flush({ id: 'o1' }, { status: 201, statusText: 'Created' });

    repondre('POST', '/api/offres-emploi/o1/analyse', { id: 'o1', competences: [] });
    const candidature = http.expectOne('/api/candidatures');
    expect(candidature.request.body).toEqual({ offreEmploiId: 'o1' });
    candidature.flush({ id: 'c1' }, { status: 201, statusText: 'Created' });
    repondre('POST', '/api/candidatures/c1/score', {
      valeur: 80,
      pointsForts: [],
      manques: [],
      calculeLeUtc: '',
    });

    expect(resultat).toEqual({ candidatureId: 'c1', offreId: 'o1', avertissements: [] });
    expect(Object.values(execution.etats()).every((e) => e === 'reussie')).toBe(true);
  });

  it('réutilise une entreprise existante sans la recréer', () => {
    const execution = service.nouvelleExecution();
    execution.executer({ ...ENTREE, entreprise: { id: 'e9', nom: 'Coveo' } }).subscribe();
    http.expectNone('/api/entreprises');
    expect(execution.etats().entreprise).toBe('ignoree');
    expect(http.expectOne('/api/offres-emploi').request.body.entrepriseId).toBe('e9');
  });

  it('crée quand même la candidature si l’analyse IA échoue (503), avec un avertissement et sans notification d’erreur', () => {
    const execution = service.nouvelleExecution();
    let resultat: ResultatCreation | undefined;
    execution.executer(ENTREE).subscribe((r) => (resultat = r));

    repondre('POST', '/api/entreprises', { id: 'e1' }, 201);
    repondre('POST', '/api/offres-emploi', { id: 'o1' }, 201);
    repondre('POST', '/api/offres-emploi/o1/analyse', { title: "Service d'IA indisponible" }, 503);
    repondre('POST', '/api/candidatures', { id: 'c1' }, 201);
    repondre('POST', '/api/candidatures/c1/score', { title: 'Profil introuvable' }, 400);

    expect(resultat).toEqual({
      candidatureId: 'c1',
      offreId: 'o1',
      avertissements: [AVERTISSEMENT_ANALYSE, AVERTISSEMENT_SCORE],
    });
    expect(execution.etats().analyse).toBe('avertissement');
    expect(execution.etats().candidature).toBe('reussie');
    // Requêtes « silencieuses » : l'intercepteur n'affiche pas de toast, le dialogue présente l'avertissement.
    expect(snackBar.open).not.toHaveBeenCalled();
  });

  it('s’arrête sur un échec bloquant puis reprend sans recréer l’entreprise ni l’offre', () => {
    const execution = service.nouvelleExecution();
    let erreur: unknown;
    execution.executer(ENTREE).subscribe({ error: (e) => (erreur = e) });

    repondre('POST', '/api/entreprises', { id: 'e1' }, 201);
    repondre('POST', '/api/offres-emploi', { id: 'o1' }, 201);
    repondre('POST', '/api/offres-emploi/o1/analyse', { id: 'o1', competences: [] });
    repondre('POST', '/api/candidatures', { title: 'Erreur', detail: 'Base indisponible.' }, 500);

    expect(erreur).toBeInstanceOf(EchecCreation);
    expect((erreur as EchecCreation).etape).toBe('candidature');
    expect((erreur as EchecCreation).message).toContain('Base indisponible.');
    expect(execution.etats().candidature).toBe('echec');

    let resultat: ResultatCreation | undefined;
    execution.executer(ENTREE).subscribe((r) => (resultat = r));
    http.expectNone('/api/entreprises');
    http.expectNone('/api/offres-emploi');
    repondre('POST', '/api/candidatures', { id: 'c2' }, 201);
    repondre('POST', '/api/candidatures/c2/score', {
      valeur: 50,
      pointsForts: [],
      manques: [],
      calculeLeUtc: '',
    });
    expect(resultat?.candidatureId).toBe('c2');
  });
});
