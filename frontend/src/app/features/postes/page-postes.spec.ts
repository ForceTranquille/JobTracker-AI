import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import axe from 'axe-core';

import { PosteTrouve } from '../../core/models/api.models';
import { PagePostes } from './page-postes';

function poste(cle: string, province: string, autres: Partial<PosteTrouve> = {}): PosteTrouve {
  return {
    cle, titre: `Poste ${cle}`, entreprise: 'CGI', lieu: 'Laval, QC', province, url: `https://exemple.test/${cle}`,
    extrait: 'C# et Angular', datePublication: '2026-12-01', salaireMin: 80000, salaireMax: 95000, modeTravail: 'Hybride',
    source: 'Adzuna', ...autres,
  };
}

describe('PagePostes', () => {
  let fixture: ComponentFixture<PagePostes>;
  let http: HttpTestingController;
  let racine: HTMLElement;

  const titres = () => [...racine.querySelectorAll('.titre a')].map((e) => e.firstChild?.textContent);
  const bouton = (texte: string) => [...racine.querySelectorAll('button')].find((b) => b.textContent?.includes(texte))!;

  async function saisir(selecteur: string, valeur: string): Promise<void> {
    const champ = racine.querySelector<HTMLInputElement | HTMLSelectElement>(selecteur)!;
    champ.value = valeur;
    champ.dispatchEvent(new Event('input'));
    champ.dispatchEvent(new Event('change'));
    await fixture.whenStable();
  }

  function lancer(): void {
    racine.querySelector('form')!.dispatchEvent(new Event('submit'));
  }

  async function resultats(postes: PosteTrouve[], erreurs: string[] = []): Promise<void> {
    await saisir('#postes-cnp', '21232');
    lancer();
    http.expectOne((r) => r.url === '/api/postes').flush({ postes, motsCles: ['software developer'], erreurs });
    await fixture.whenStable();
  }

  beforeEach(async () => {
    TestBed.configureTestingModule({
      imports: [PagePostes],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    fixture = TestBed.createComponent(PagePostes);
    http = TestBed.inject(HttpTestingController);
    racine = fixture.nativeElement;
    http.expectOne('/api/radar/cnp').flush([{ code: '21232', titre: 'Développeurs de logiciels' }]);
    await fixture.whenStable();
  });

  afterEach(() => http.verify());

  it('propose toutes les provinces et n’envoie que les critères remplis', async () => {
    expect(racine.querySelectorAll('#postes-province option')).toHaveLength(14);
    await saisir('#postes-cnp', '21232');
    lancer();
    const requete = http.expectOne((r) => r.url === '/api/postes').request;
    expect(requete.urlWithParams).toBe('/api/postes?codeCnp=21232');
  });

  it('cherche par mots-clés dans une province', async () => {
    await saisir('#postes-mots', ' archives ');
    await saisir('#postes-province', 'ON');
    lancer();
    const { params } = http.expectOne((r) => r.url === '/api/postes').request;
    expect([params.get('motsCles'), params.get('codeCnp'), params.get('province')]).toEqual(['archives', null, 'ON']);
  });

  it('demande un critère avant de chercher', async () => {
    lancer();
    await fixture.whenStable();
    expect(racine.querySelector('[role=alert]')?.textContent).toContain('Choisissez un métier');
  });

  it('compte les postes par province et filtre les résultats', async () => {
    await resultats([poste('1', 'QC'), poste('2', 'AB'), poste('3', 'AB', { titre: 'Analyste' })]);
    expect([...racine.querySelectorAll('.province')].map((b) => b.textContent?.replace(/\s+/g, ' ').trim())).toEqual([
      'Canada 3', 'Québec 1', 'Alberta 2',
    ]);

    bouton('Alberta').click();
    await fixture.whenStable();
    expect(titres()).toEqual(['Poste 2', 'Analyste']);

    await saisir('.barre__filtre', 'analyste');
    expect(titres()).toEqual(['Analyste']);
  });

  it('affiche les postes par tranches', async () => {
    await resultats(Array.from({ length: 35 }, (_, i) => poste(`${i}`, 'QC')));
    expect(titres()).toHaveLength(30);
    bouton('Afficher plus (5)').click();
    await fixture.whenStable();
    expect(titres()).toHaveLength(35);
  });

  it('signale une source en panne', async () => {
    await resultats([poste('1', 'QC')], ['Jooble : limite atteinte.']);
    expect(racine.querySelector('.alerte')?.textContent).toContain('Jooble : limite atteinte.');
  });

  it('ajoute un poste aux candidatures en réutilisant l’entreprise connue', async () => {
    await resultats([poste('1', 'QC')]);
    bouton('Ajouter à mes candidatures').click();
    http.expectOne('/api/entreprises').flush([{ id: 'e1', nom: 'cgi' }]);
    const offre = http.expectOne('/api/offres-emploi');
    expect(offre.request.body).toMatchObject({ entrepriseId: 'e1', titre: 'Poste 1', url: 'https://exemple.test/1' });
    offre.flush({ id: 'o1' });
    http.expectOne('/api/offres-emploi/o1/analyse').flush({});
    http.expectOne('/api/candidatures').flush({ id: 'c1' });
    http.expectOne('/api/candidatures/c1/score').flush({});
    await fixture.whenStable();
    expect(racine.querySelector('a[href="/candidatures/c1"]')).not.toBeNull();
  });

  it('propose de réessayer après une erreur', async () => {
    await saisir('#postes-mots', '.NET');
    lancer();
    http.expectOne((r) => r.url === '/api/postes').flush(null, { status: 503, statusText: 'x' });
    await fixture.whenStable();
    expect(bouton('Réessayer')).toBeTruthy();
  });

  it('respecte WCAG A et AA', async () => {
    await resultats([poste('1', 'QC'), poste('2', 'ON')]);
    const { violations } = await axe.run(racine, {
      runOnly: { type: 'tag', values: ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'] },
      rules: { 'color-contrast': { enabled: false }, 'target-size': { enabled: false } },
    });
    expect(violations.map((v) => v.id)).toEqual([]);
  });
});
