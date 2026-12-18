import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap, provideRouter } from '@angular/router';

import { Entreprise, OffreEmploi } from '../../core/models/api.models';
import { ServiceNotifications } from '../../core/notifications/service-notifications';
import { PageFormulaireOffre } from './formulaire-offre';

const ENTREPRISE: Entreprise = {
  id: 'e1',
  nom: 'NKOUDOU Technologies',
  ville: 'Montréal',
  secteur: null,
  siteWeb: null,
  createdAtUtc: '',
  updatedAtUtc: null,
};

const OFFRE: OffreEmploi = {
  id: 'o1',
  titre: 'Développeur .NET/C#',
  description: 'Développer et migrer des API en C#.',
  url: 'https://to.indeed.com/aarbwjt7c9y2',
  entrepriseId: 'e1',
  localisation: 'Montréal, QC',
  typeEmploi: 'Contrat',
  modeTravail: 'Hybride',
  salaire: { minimum: 70000, maximum: 80000, devise: 'CAD' },
  datePublication: '2026-12-17',
  competences: [{ nom: 'C#', importance: 'Obligatoire', anneesMinimum: 3 }],
  createdAtUtc: '',
  updatedAtUtc: null,
};

describe('PageFormulaireOffre', () => {
  let fixture: ComponentFixture<PageFormulaireOffre>;
  let http: HttpTestingController;
  let racine: HTMLElement;

  async function demarrer(id: string | null, requete: Record<string, string> = {}): Promise<void> {
    TestBed.configureTestingModule({
      imports: [PageFormulaireOffre],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              paramMap: convertToParamMap(id ? { id } : {}),
              queryParamMap: convertToParamMap(requete),
            },
          },
        },
        {
          provide: ServiceNotifications,
          useValue: { succes: vi.fn(), erreur: vi.fn(), info: vi.fn() },
        },
      ],
    });
    fixture = TestBed.createComponent(PageFormulaireOffre);
    http = TestBed.inject(HttpTestingController);
    racine = fixture.nativeElement;
    vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    http.expectOne('/api/entreprises').flush([ENTREPRISE]);
    if (id) http.expectOne(`/api/offres-emploi/${id}`).flush(OFFRE);
    await fixture.whenStable();
  }

  afterEach(() => http.verify());

  it('remplit le formulaire avec l’offre à modifier', async () => {
    await demarrer('o1');

    expect(racine.textContent).toContain('Modifier l’offre');
    expect(racine.querySelector<HTMLInputElement>('#offre-titre')!.value).toBe(
      'Développeur .NET/C#',
    );
    expect(racine.querySelector<HTMLInputElement>('#offre-date')!.value).toBe('2026-12-17');
    expect(racine.querySelector<HTMLSelectElement>('#offre-type')!.value).toBe('Contrat');
  });

  it('envoie la modification sans toucher aux compétences de l’offre', async () => {
    await demarrer('o1');
    racine.querySelector<HTMLInputElement>('#offre-titre')!.value =
      'Développeur .NET/C# – Télétravail hybride';
    racine.querySelector<HTMLInputElement>('#offre-titre')!.dispatchEvent(new Event('input'));

    racine.querySelector<HTMLFormElement>('form')!.dispatchEvent(new Event('submit'));

    const requete = http.expectOne({ method: 'PUT', url: '/api/offres-emploi/o1' });
    expect(requete.request.body).toMatchObject({
      titre: 'Développeur .NET/C# – Télétravail hybride',
      entrepriseId: 'e1',
      datePublication: '2026-12-17',
      salaire: { minimum: 70000, maximum: 80000, devise: 'CAD' },
    });
    expect(requete.request.body).not.toHaveProperty('competences');
    requete.flush(OFFRE);
    expect(TestBed.inject(Router).navigateByUrl).toHaveBeenCalledWith('/offres/o1');
  });

  it('revient à la candidature d’origine, mais jamais vers une adresse externe', async () => {
    await demarrer('o1', { retour: '/candidatures/c1' });
    racine.querySelector<HTMLFormElement>('form')!.dispatchEvent(new Event('submit'));
    http.expectOne({ method: 'PUT', url: '/api/offres-emploi/o1' }).flush(OFFRE);
    expect(TestBed.inject(Router).navigateByUrl).toHaveBeenCalledWith('/candidatures/c1');
  });

  it('ignore un retour vers un autre site', async () => {
    await demarrer('o1', { retour: '//exemple.com' });
    racine.querySelector<HTMLFormElement>('form')!.dispatchEvent(new Event('submit'));
    http.expectOne({ method: 'PUT', url: '/api/offres-emploi/o1' }).flush(OFFRE);
    expect(TestBed.inject(Router).navigateByUrl).toHaveBeenCalledWith('/offres/o1');
  });

  it('reste un formulaire de création sans identifiant', async () => {
    await demarrer(null);

    expect(racine.textContent).toContain('Nouvelle offre');
    expect(racine.querySelector<HTMLInputElement>('#offre-titre')!.value).toBe('');
  });
});
