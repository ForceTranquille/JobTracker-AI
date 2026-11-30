/**
 * Vérifications automatiques d'accessibilité (axe-core) sur des composants clés rendus dans jsdom.
 *
 * Règles WCAG 2.0/2.1/2.2 niveaux A et AA uniquement (runOnly). Désactivées, car jsdom ne calcule
 * ni mise en page ni rendu :
 *   - color-contrast : vérifiée à la place par scripts/verifier-contrastes.ts sur les jetons ;
 *   - target-size : dépend des dimensions réelles (toutes nulles dans jsdom), vérifiée sur captures.
 */
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { Type } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import axe from 'axe-core';

import { Coquille } from '../core/layout/coquille';
import { Candidature } from '../core/models/api.models';
import { CarteKanban } from '../features/candidatures/kanban/carte-kanban';
import { CarteTableau } from '../features/candidatures/kanban/carte-tableau';
import { BarreFiltres } from '../features/candidatures/kanban/barre-filtres';
import { PageKanban } from '../features/candidatures/kanban/kanban';
import { ListeCandidatures } from '../features/candidatures/kanban/liste-candidatures';
import { parametresParDefaut } from '../features/candidatures/kanban/parametres-tableau';
import { TableauKanban } from '../features/candidatures/kanban/tableau-kanban';
import { PanneauCandidature } from '../features/candidatures/panneau/panneau-candidature';
import { PageConnexion } from '../features/connexion/connexion';
import { offreSuggereeTest } from '../features/offres-suggerees/donnees-test';
import { PageOffresSuggerees } from '../features/offres-suggerees/page-offres-suggerees';
import { AnneauScore } from '../shared/ui/anneau-score';
import { EtatVide } from '../shared/ui/etat-vide';

const OPTIONS: axe.RunOptions = {
  runOnly: { type: 'tag', values: ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'] },
  rules: { 'color-contrast': { enabled: false }, 'target-size': { enabled: false } },
};

async function violations(element: Element): Promise<string[]> {
  const resultat = await axe.run(element, OPTIONS);
  return resultat.violations.map(
    (v) => `${v.id} : ${v.help} → ${v.nodes.map((n) => n.target.join(' ')).join(', ')}`,
  );
}

async function rendre<T>(
  composant: Type<T>,
  entrees: Record<string, unknown> = {},
  fournisseurs: unknown[] = [],
): Promise<ComponentFixture<T>> {
  TestBed.configureTestingModule({
    imports: [composant],
    providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), ...(fournisseurs as never[])],
  });
  const fixture = TestBed.createComponent(composant);
  for (const [nom, valeur] of Object.entries(entrees)) {
    fixture.componentRef.setInput(nom, valeur);
  }
  await fixture.whenStable();
  return fixture;
}

describe('Accessibilité (axe-core, WCAG 2.2 A/AA)', () => {
  it('détecte bien une violation (témoin : bouton sans nom, champ sans étiquette)', async () => {
    const temoin = document.createElement('div');
    temoin.innerHTML = '<button type="button"></button><input type="text" />';
    document.body.appendChild(temoin);
    try {
      const ids = (await violations(temoin)).map((v) => v.split(' ')[0]);
      expect(ids).toEqual(expect.arrayContaining(['button-name', 'label']));
    } finally {
      temoin.remove();
    }
  });

  it('coquille : lien d’évitement, repères, navigation, bascule de thème', async () => {
    const fixture = await rendre(Coquille);
    const racine: HTMLElement = fixture.nativeElement;
    expect(racine.querySelector('a.lien-evitement')?.getAttribute('href')).toBe('#contenu');
    expect(racine.querySelector('main#contenu')).not.toBeNull();
    expect(racine.querySelector('nav[aria-label="Navigation principale"]')).not.toBeNull();
    expect(await violations(racine)).toEqual([]);
  });

  it('carte du Kanban : lien et bouton « Déplacer vers… » distincts, sans imbrication', async () => {
    const carte: CarteTableau = {
      statut: 'Postulee',
      titreOffre: 'Développeur full stack .NET',
      nomEntreprise: 'Desjardins',
      activiteLe: '2026-11-25T12:00:00Z',
      candidature: {
        id: 'c1',
        statut: 'Postulee',
        relanceEstDue: true,
        score: { valeur: 78, pointsForts: [], manques: [], calculeLeUtc: '2026-11-25T12:00:00Z' },
      } as unknown as Candidature,
    };
    const fixture = await rendre(CarteKanban, { carte });
    const racine: HTMLElement = fixture.nativeElement;
    const bouton = racine.querySelector('button.bouton-menu');
    expect(bouton?.getAttribute('aria-label')).toBe(
      'Déplacer « Développeur full stack .NET » vers…',
    );
    expect(racine.querySelector('a button, button a')).toBeNull();
    expect(racine.textContent).toContain('Score 78 sur 100');
    expect(await violations(racine)).toEqual([]);
  });

  it('page de connexion : champs étiquetés, erreurs liées par aria-describedby', async () => {
    const fixture = await rendre(PageConnexion);
    const racine: HTMLElement = fixture.nativeElement;
    expect(await violations(racine)).toEqual([]);

    racine.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    await fixture.whenStable();
    const champ = racine.querySelector('#connexion-utilisateur')!;
    expect(champ.getAttribute('aria-invalid')).toBe('true');
    expect(
      racine.querySelector(`#${champ.getAttribute('aria-describedby')}`)?.textContent,
    ).toContain('Saisissez votre nom d’utilisateur');
    expect(await violations(racine)).toEqual([]);
  });

  it('anneau de score et état vide', async () => {
    const anneau = await rendre(AnneauScore, { valeur: 78 });
    expect(anneau.nativeElement.getAttribute('aria-label')).toBe(
      'Correspondance : 78 sur 100, correspondance élevée',
    );
    expect(await violations(anneau.nativeElement)).toEqual([]);
    TestBed.resetTestingModule();
    const vide = await rendre(EtatVide, {
      titre: 'Aucune candidature',
      message: 'Ajoutez-en une.',
    });
    expect(await violations(vide.nativeElement)).toEqual([]);
  });

  describe('page Candidatures (tableau à la Azure Boards)', () => {
    const score = (valeur: number, manques: string[]) => ({
      valeur,
      pointsForts: ['C#'],
      manques,
      calculeLeUtc: '2026-11-25T12:00:00Z',
    });
    const candidature = (id: string, statut: string, extra: Record<string, unknown> = {}) =>
      ({
        id,
        offreEmploiId: 'o1',
        statut,
        dateCandidature: null,
        score: null,
        notes: null,
        lettreMotivation: null,
        dateRelance: null,
        estTerminee: false,
        relanceEstDue: false,
        historique: [
          { id: 'h1', ancienStatut: null, nouveauStatut: 'Brouillon', commentaire: null, survenuLeUtc: '2026-11-20T12:00:00Z' },
        ],
        createdAtUtc: '2026-11-20T12:00:00Z',
        updatedAtUtc: null,
        ...extra,
      }) as unknown as Candidature;
    const offre = {
      id: 'o1',
      titre: 'Développeur full stack .NET',
      description: 'Texte',
      url: null,
      entrepriseId: 'e1',
      localisation: null,
      typeEmploi: 'TempsPlein',
      modeTravail: 'Hybride',
      salaire: null,
      datePublication: null,
      competences: [{ nom: 'C#', importance: 'Obligatoire', anneesMinimum: null }],
      createdAtUtc: '2026-11-20T12:00:00Z',
      updatedAtUtc: null,
    };
    const entreprise = { id: 'e1', nom: 'Desjardins', ville: null, secteur: null, siteWeb: null, createdAtUtc: '', updatedAtUtc: null };
    const carteAvecEtiquettes = (id: string, statut: Candidature['statut'], relanceDue = false): CarteTableau => ({
      statut,
      titreOffre: `Développeur ${id}`,
      nomEntreprise: 'Desjardins',
      activiteLe: '2026-11-25T12:00:00Z',
      entrepriseId: 'e1',
      typeEmploi: 'TempsPlein',
      modeTravail: 'Hybride',
      candidature: candidature(`a3f2${id}-0000`, statut, {
        relanceEstDue: relanceDue,
        dateRelance: relanceDue ? '2026-11-27' : null,
        score: score(64, ['Kafka (obligatoire)', 'Azure DevOps : peu d’expérience', 'Docker', 'AWS', 'Java']),
      }),
    });

    it('page : sélecteur de vue en groupe radio, filtres étiquetés, colonnes repliées atteignables', async () => {
      const fixture = await rendre(PageKanban);
      const http = TestBed.inject(HttpTestingController);
      http.expectOne('/api/candidatures').flush([
        candidature('a3f20000-1', 'Postulee', { score: score(82, ['Kafka']) }),
        candidature('b1000000-2', 'Refusee', { estTerminee: true }),
      ]);
      http.expectOne('/api/offres-emploi').flush([offre]);
      http.expectOne('/api/entreprises').flush([entreprise]);
      await fixture.whenStable();
      const racine: HTMLElement = fixture.nativeElement;

      const radios = racine.querySelectorAll<HTMLInputElement>('input[type="radio"][name="vue-candidatures"]');
      expect(radios).toHaveLength(2);
      expect(racine.querySelector('fieldset.segments legend')?.textContent).toContain('Affichage');
      expect(racine.querySelector('[role="search"]')).not.toBeNull();
      const deplier = racine.querySelector('button.bouton-deplier');
      expect(deplier?.getAttribute('aria-expanded')).toBe('false');
      expect(deplier?.getAttribute('aria-label')).toContain('Déplier la colonne Refusée');
      expect(racine.querySelector('button.ajout')?.textContent).toContain('Nouvelle candidature');
      expect(await violations(racine)).toEqual([]);
    });

    it('barre de filtres avec puces actives retirables', async () => {
      const fixture = await rendre(BarreFiltres, {
        filtres: {
          recherche: 'angular',
          scoreMinimum: 75,
          relanceDue: true,
          entreprises: ['e1'],
          typesEmploi: ['Contrat'],
          modesTravail: [],
        },
        entreprises: [{ valeur: 'e1', libelle: 'Desjardins' }],
        resume: '1 candidature sur 4',
      });
      const racine: HTMLElement = fixture.nativeElement;
      const puces = [...racine.querySelectorAll('ul[aria-label="Filtres actifs"] button')];
      expect(puces.map((b) => b.getAttribute('aria-label'))).toContain('Retirer le filtre Entreprise : Desjardins');
      expect(racine.querySelector('button[aria-pressed="true"]')?.textContent).toContain('Relance due');
      expect(racine.querySelector('app-filtre-multiple button')?.getAttribute('aria-expanded')).toBe('false');
      expect(await violations(racine)).toEqual([]);
    });

    it('carte avec étiquettes, numéro court et relance due', async () => {
      const fixture = await rendre(CarteKanban, { carte: carteAvecEtiquettes('1', 'Postulee', true) });
      const racine: HTMLElement = fixture.nativeElement;
      expect(racine.querySelector('.numero')?.textContent).toBe('#A3F2');
      const etiquettes = [...racine.querySelectorAll('ul[aria-label="Compétences manquantes"] li')].map((l) =>
        l.textContent?.trim(),
      );
      expect(etiquettes.slice(0, 3)).toEqual(['Kafka', 'Azure DevOps', 'Docker']);
      expect(etiquettes[3]).toContain('et 2 autres');
      expect(racine.textContent).toContain('Score 64 sur 100, moyen');
      expect(racine.querySelector('.carte')?.classList).toContain('plage-moyen');
      expect(await violations(racine)).toEqual([]);
    });

    it('tableau avec couloirs, colonne repliée et limite dépassée (texte, pas seulement couleur)', async () => {
      const fixture = await rendre(TableauKanban, {
        cartes: [carteAvecEtiquettes('1', 'Postulee', true), carteAvecEtiquettes('2', 'Postulee'), carteAvecEtiquettes('3', 'Brouillon')],
        totaux: { Brouillon: 1, Postulee: 2, Entrevue: 0, Offre: 0, Acceptee: 0, Refusee: 0, Abandonnee: 0 },
        parametres: { ...parametresParDefaut(), couloirs: true, limites: { Postulee: 1 } },
      });
      const racine: HTMLElement = fixture.nativeElement;
      expect(racine.textContent).toContain('2 candidatures, limite de 1 dépassée');
      expect(racine.querySelector('.alerte-limite')?.textContent).toContain('Limite dépassée');
      const couloirs = [...racine.querySelectorAll('.couloir__bouton')];
      expect(couloirs.map((b) => b.getAttribute('aria-expanded'))).toEqual(['true', 'true']);
      expect(racine.querySelectorAll('button.bouton-deplier')).toHaveLength(2);
      expect(racine.querySelector('ul[aria-label="Postulée, couloir À relancer"]')).not.toBeNull();
      expect(await violations(racine)).toEqual([]);
    });

    it('vue Liste : en-têtes triables (aria-sort), lien dans la cellule du titre', async () => {
      const fixture = await rendre(ListeCandidatures, {
        cartes: [carteAvecEtiquettes('1', 'Postulee', true), carteAvecEtiquettes('2', 'Entrevue')],
      });
      const racine: HTMLElement = fixture.nativeElement;
      expect(racine.querySelector('th[aria-sort="descending"]')?.textContent).toContain('Mis à jour');
      racine.querySelector<HTMLButtonElement>('th.col-score button')!.click();
      await fixture.whenStable();
      expect(racine.querySelector('th[aria-sort]')?.textContent).toContain('Score');
      expect(racine.querySelectorAll('tbody td.col-poste a[href]')).toHaveLength(2);
      expect(await violations(racine)).toEqual([]);
    });

    it('panneau latéral : titre, « Ouvrir en pleine page », bouton fermer nommé, détail chargé', async () => {
      const fermer = vi.fn();
      const fixture = await rendre(PanneauCandidature, {}, [
        { provide: DIALOG_DATA, useValue: { id: 'a3f20000-1' } },
        { provide: DialogRef, useValue: { close: fermer } },
      ]);
      const http = TestBed.inject(HttpTestingController);
      http.expectOne('/api/candidatures/a3f20000-1').flush(candidature('a3f20000-1', 'Postulee', { score: score(82, []) }));
      await fixture.whenStable();
      http.expectOne('/api/offres-emploi/o1').flush(offre);
      await fixture.whenStable();
      http.expectOne('/api/entreprises/e1').flush(entreprise);
      await fixture.whenStable();
      const racine: HTMLElement = fixture.nativeElement;
      expect(racine.querySelector('#titre-panneau-candidature')?.textContent).toContain('Développeur full stack .NET');
      expect(racine.querySelector('h1')).toBeNull();
      expect(racine.textContent).toContain('#A3F2');
      expect(racine.querySelector('a[href="/candidatures/a3f20000-1"]')?.textContent).toContain('Ouvrir en pleine page');
      racine.querySelector<HTMLButtonElement>('button[aria-label="Fermer le panneau"]')!.click();
      expect(fermer).toHaveBeenCalled();
      expect(await violations(racine)).toEqual([]);
    });
  });
  it('page Offres suggérées : onglets, filtre étiqueté, cartes, liens externes annoncés, bandeau d’exemple', async () => {
    const fixture = await rendre(PageOffresSuggerees);
    const http = TestBed.inject(HttpTestingController);
    http
      .expectOne('/api/offres-suggerees/resume')
      .flush({ fournisseur: 'Exemple', nombreNouvelles: 3, meilleurScore: 88, derniereCollecteUtc: '2026-11-29T12:30:00Z' });
    http.expectOne((r) => r.url === '/api/offres-suggerees').flush([
      offreSuggereeTest('1', { source: 'Exemple', url: 'https://example.com/offres/1' }),
      offreSuggereeTest('2', {
        score: null,
        salaire: null,
        extrait: 'Texte long. '.repeat(40),
      }),
      offreSuggereeTest('3', { score: { valeur: 88, pointsForts: ['C# (obligatoire)'], manques: [], calculeLeUtc: '2026-11-29T12:30:00Z' } }),
    ]);
    await fixture.whenStable();
    const racine: HTMLElement = fixture.nativeElement;

    expect(racine.querySelectorAll('[role="tab"]')).toHaveLength(3);
    expect(racine.querySelector('[role="tab"][aria-selected="true"]')?.textContent).toContain('Nouvelles');
    expect(racine.querySelector('label[for="filtre-score-suggestions"]')?.textContent).toContain('Score minimal');
    expect(racine.querySelector('.bandeau')?.textContent).toContain('Ces offres sont des exemples');
    const liens = [...racine.querySelectorAll<HTMLAnchorElement>('a.titre__lien')];
    expect(liens).toHaveLength(3);
    expect(liens.every((a) => a.target === '_blank' && a.rel === 'noopener noreferrer')).toBe(true);
    expect(liens[0].textContent).toContain('(ouvre un nouvel onglet)');
    expect(racine.querySelector('button[aria-expanded="false"].voir-plus')?.textContent).toContain('Voir plus');
    expect(racine.textContent).toContain('Offre d’exemple');
    expect(racine.querySelector('a[href="https://www.adzuna.ca"]')?.textContent).toContain('Adzuna');
    expect(await violations(racine)).toEqual([]);
  });
});
