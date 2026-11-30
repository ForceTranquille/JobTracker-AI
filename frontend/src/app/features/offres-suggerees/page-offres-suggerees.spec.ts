import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { offreSuggereeTest } from './donnees-test';
import { PageOffresSuggerees } from './page-offres-suggerees';

const score = (valeur: number) => ({ valeur, pointsForts: [], manques: [], calculeLeUtc: '2026-11-29T12:00:00Z' });
const RESUME = { fournisseur: 'Adzuna', nombreNouvelles: 3, meilleurScore: 91, derniereCollecteUtc: '2026-11-29T12:30:00Z' };

describe('PageOffresSuggerees', () => {
  let fixture: ComponentFixture<PageOffresSuggerees>;
  let http: HttpTestingController;
  let racine: HTMLElement;

  const titres = () => [...racine.querySelectorAll('a.titre__lien')].map((a) => a.textContent?.replace(' (ouvre un nouvel onglet)', '').trim());

  async function demarrer(offres = [
    offreSuggereeTest('faible', { titre: 'Faible', score: score(35) }),
    offreSuggereeTest('eleve', { titre: 'Élevée', score: score(91) }),
    offreSuggereeTest('moyen', { titre: 'Moyenne', score: score(64) }),
  ], resume: object = RESUME): Promise<void> {
    TestBed.configureTestingModule({
      imports: [PageOffresSuggerees],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    fixture = TestBed.createComponent(PageOffresSuggerees);
    http = TestBed.inject(HttpTestingController);
    racine = fixture.nativeElement;
    http.expectOne('/api/offres-suggerees/resume').flush(resume);
    const liste = http.expectOne((r) => r.url === '/api/offres-suggerees');
    expect(liste.request.params.get('statut')).toBe('Nouvelle');
    liste.flush(offres);
    await fixture.whenStable();
  }

  it('affiche les offres triées par score décroissant et le compteur de l’onglet Nouvelles', async () => {
    await demarrer();

    expect(titres()).toEqual(['Élevée', 'Moyenne', 'Faible']);
    expect(racine.querySelector('#onglet-Nouvelle .compteur')?.textContent).toBe('3');
    expect(racine.querySelector('.bandeau')).toBeNull();
  });

  it('filtre par score minimal et propose de retirer le filtre quand rien ne correspond', async () => {
    await demarrer();
    const select = racine.querySelector<HTMLSelectElement>('#filtre-score-suggestions')!;

    select.value = '50';
    select.dispatchEvent(new Event('change'));
    await fixture.whenStable();
    expect(titres()).toEqual(['Élevée', 'Moyenne']);

    select.value = '85';
    select.dispatchEvent(new Event('change'));
    await fixture.whenStable();
    expect(titres()).toEqual(['Élevée']);

    await demarrerSansOffreAuSeuil();
  });

  async function demarrerSansOffreAuSeuil(): Promise<void> {
    TestBed.resetTestingModule();
    await demarrer([offreSuggereeTest('faible', { titre: 'Faible', score: score(35) })]);
    const select = racine.querySelector<HTMLSelectElement>('#filtre-score-suggestions')!;
    select.value = '70';
    select.dispatchEvent(new Event('change'));
    await fixture.whenStable();
    expect(racine.textContent).toContain('Aucune offre avec un score de 70 ou plus');
    [...racine.querySelectorAll('button')].find((b) => b.textContent?.includes('Afficher toutes les offres'))!.click();
    await fixture.whenStable();
    expect(titres()).toEqual(['Faible']);
  }

  it('charge l’onglet Ignorées et propose « Restaurer »', async () => {
    await demarrer();

    racine.querySelector<HTMLButtonElement>('#onglet-Ignoree')!.click();
    await fixture.whenStable();
    const requete = http.expectOne((r) => r.url === '/api/offres-suggerees');
    expect(requete.request.params.get('statut')).toBe('Ignoree');
    requete.flush([offreSuggereeTest('i', { titre: 'Ignorée', statut: 'Ignoree' })]);
    await fixture.whenStable();

    expect(titres()).toEqual(['Ignorée']);
    expect(racine.querySelector('#panneau-Ignoree')?.hasAttribute('hidden')).toBe(false);
    expect(racine.querySelector('#panneau-Nouvelle')?.hasAttribute('hidden')).toBe(true);
    expect(racine.textContent).toContain('Restaurer');
  });

  it('ajoute une offre aux candidatures puis la retire de la liste', async () => {
    await demarrer();

    const bouton = [...racine.querySelectorAll('button')].find((b) =>
      b.textContent?.includes('Ajouter à mes candidatures : « Élevée »'),
    )!;
    bouton.click();
    await fixture.whenStable();
    const ajout = http.expectOne('/api/offres-suggerees/eleve/ajouter');
    expect(ajout.request.method).toBe('POST');
    ajout.flush({ candidatureId: 'c1', offreEmploiId: 'e1' }, { status: 201, statusText: 'Created' });
    http.expectOne('/api/offres-suggerees/resume').flush({ ...RESUME, nombreNouvelles: 2 });
    await fixture.whenStable();

    expect(titres()).toEqual(['Moyenne', 'Faible']);
    expect(racine.querySelector('#onglet-Nouvelle .compteur')?.textContent).toBe('2');
  });

  it('« Actualiser maintenant » lance la collecte et recharge la liste', async () => {
    await demarrer([], { ...RESUME, nombreNouvelles: 0, derniereCollecteUtc: null });
    expect(racine.textContent).toContain('Aucune offre suggérée pour l’instant');

    const bouton = [...racine.querySelectorAll('button')].find((b) => b.textContent?.includes('Actualiser maintenant'))!;
    bouton.click();
    await fixture.whenStable();
    expect(bouton.getAttribute('aria-busy') ?? racine.querySelector('button[aria-busy="true"]')).not.toBeNull();

    http
      .expectOne('/api/offres-suggerees/actualiser')
      .flush({ fournisseur: 'Adzuna', recherches: 36, trouvees: 12, nouvelles: 1, analysees: 1, erreurs: [] });
    http.expectOne('/api/offres-suggerees/resume').flush(RESUME);
    http.expectOne((r) => r.url === '/api/offres-suggerees').flush([offreSuggereeTest('n', { titre: 'Nouvelle offre' })]);
    await fixture.whenStable();

    expect(titres()).toEqual(['Nouvelle offre']);
  });

  it('affiche le bandeau des offres d’exemple quand la source est « Exemple »', async () => {
    await demarrer([offreSuggereeTest('x', { source: 'Exemple' })], { ...RESUME, fournisseur: 'Exemple' });

    expect(racine.querySelector('.bandeau')?.textContent).toContain('Ajoutez vos clés Adzuna gratuites');
    expect(racine.querySelector('.bandeau a')?.getAttribute('href')).toContain('JobTracker-AI#offres-sugg');
  });
});
