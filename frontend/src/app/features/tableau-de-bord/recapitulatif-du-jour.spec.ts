import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import axe from 'axe-core';

import { Recapitulatif } from '../../core/models/api.models';
import { ServiceNotifications } from '../../core/notifications/service-notifications';
import { RecapitulatifDuJour } from './recapitulatif-du-jour';

const RECAP: Recapitulatif = {
  jour: '2026-12-01',
  scoreMin: 70,
  nombreOffresAPostuler: 7,
  estVide: false,
  relancesDues: [{ id: 'c1', titre: 'Développeur .NET', entreprise: 'Desjardins', url: null, depuis: '2026-11-28', jours: 3 }],
  etapesRadar: [{ favoriId: 'f1', entreprise: 'CGI', action: 'Relancer Julie', le: '2026-12-01', joursDeRetard: 0 }],
  candidaturesAEnvoyer: [],
  offresAPostuler: [
    { id: 'o1', titre: 'Développeur Angular', entreprise: 'Mirego', lieu: 'Québec', score: 91, url: 'https://exemple.test/1', modeTravail: 'Hybride', joursEnAttente: 1 },
  ],
};

describe('RecapitulatifDuJour', () => {
  let fixture: ComponentFixture<RecapitulatifDuJour>;
  let http: HttpTestingController;
  let racine: HTMLElement;
  const notifications = { succes: vi.fn(), erreur: vi.fn(), avertissement: vi.fn() };

  beforeEach(async () => {
    notifications.succes.mockReset();
    notifications.erreur.mockReset();
    notifications.avertissement.mockReset();
    TestBed.configureTestingModule({
      imports: [RecapitulatifDuJour],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), { provide: ServiceNotifications, useValue: notifications }],
    });
    fixture = TestBed.createComponent(RecapitulatifDuJour);
    http = TestBed.inject(HttpTestingController);
    racine = fixture.nativeElement;
    await fixture.whenStable();
  });

  afterEach(() => http.verify());

  it('liste ce qui attend une action, le plus urgent en premier, avec un lien pour agir', async () => {
    http.expectOne('/api/recapitulatif').flush(RECAP);
    await fixture.whenStable();

    expect([...racine.querySelectorAll('.groupe__titre')].map((t) => t.textContent?.trim())).toEqual([
      'Relances',
      'Radar d’embauche',
      'Offres à 70 % ou plus sans candidature (la meilleure sur 7)',
    ]);
    const liens = [...racine.querySelectorAll<HTMLAnchorElement>('a.ligne')];
    expect(liens[0].getAttribute('href')).toBe('/candidatures/c1');
    expect(liens[0].classList).toContain('ligne--urgente');
    expect(liens[1].getAttribute('href')).toBe('/radar?fiche=f1');
    expect(liens[1].classList).not.toContain('ligne--urgente');
    expect(liens[2].textContent).toContain('Québec, hybride, trouvée il y a 1 jour');
    expect(racine.textContent).toContain('3 choses à faire');
  });

  it('dit simplement qu’il n’y a rien à faire', async () => {
    http.expectOne('/api/recapitulatif').flush({ ...RECAP, relancesDues: [], etapesRadar: [], offresAPostuler: [], nombreOffresAPostuler: 0, estVide: true });
    await fixture.whenStable();

    expect(racine.textContent).toContain('Rien n’attend de réponse aujourd’hui');
  });

  it('envoie le récapitulatif et explique pourquoi s’il n’est pas parti', async () => {
    http.expectOne('/api/recapitulatif').flush(RECAP);
    await fixture.whenStable();
    const bouton = [...racine.querySelectorAll<HTMLButtonElement>('button')].find((b) => b.textContent?.includes('M’envoyer'))!;

    bouton.click();
    http.expectOne((r) => r.method === 'POST' && r.url === '/api/recapitulatif/envoyer').flush({
      envoye: false, raison: 'Aucun canal configuré.', erreurs: [], recapitulatif: RECAP,
    });
    expect(notifications.erreur).toHaveBeenCalledWith('Aucun canal configuré.');

    bouton.click();
    http.expectOne('/api/recapitulatif/envoyer').flush({ envoye: true, raison: null, erreurs: [], recapitulatif: RECAP });
    expect(notifications.succes).toHaveBeenCalledWith('Récapitulatif envoyé.');

    bouton.click();
    await fixture.whenStable();
    expect(bouton.disabled).toBe(true);
    http.expectOne('/api/recapitulatif/envoyer').flush({ envoye: true, raison: null, erreurs: ['ntfy : 500'], recapitulatif: RECAP });
    expect(notifications.avertissement).toHaveBeenCalledWith('Récapitulatif envoyé, sauf par : ntfy : 500');
  });

  it('annonce combien d’offres sont montrées sur le total', async () => {
    const offre = RECAP.offresAPostuler[0];
    const huit = Array.from({ length: 8 }, (_, i) => ({ ...offre, id: `o${i}` }));
    http.expectOne('/api/recapitulatif').flush({ ...RECAP, offresAPostuler: huit, nombreOffresAPostuler: 23 });
    await fixture.whenStable();

    const offres = racine.querySelector('#recap-offres')!.closest('section')!;
    expect(offres.querySelector('h3')?.textContent).toContain('5 meilleures sur 23');
    expect(offres.querySelectorAll('li').length).toBe(5);
  });

  it('dit aussi le total quand l’API renvoie plus d’offres que la carte n’en montre', async () => {
    const offre = RECAP.offresAPostuler[0];
    const huit = Array.from({ length: 8 }, (_, i) => ({ ...offre, id: `o${i}` }));
    http.expectOne('/api/recapitulatif').flush({ ...RECAP, offresAPostuler: huit, nombreOffresAPostuler: 8 });
    await fixture.whenStable();

    expect(racine.querySelector('#recap-offres')?.textContent).toContain('5 meilleures sur 8');
  });

  it('propose de réessayer si le chargement échoue', async () => {
    http.expectOne('/api/recapitulatif').flush(null, { status: 500, statusText: 'Erreur' });
    await fixture.whenStable();
    racine.querySelector<HTMLButtonElement>('.message .lien')!.click();
    http.expectOne('/api/recapitulatif').flush(RECAP);
  });

  it('ne présente aucune violation d’accessibilité', async () => {
    http.expectOne('/api/recapitulatif').flush(RECAP);
    await fixture.whenStable();
    const resultat = await axe.run(racine, { rules: { 'color-contrast': { enabled: false } } });
    expect(resultat.violations.map((v) => v.id)).toEqual([]);
  });
});
