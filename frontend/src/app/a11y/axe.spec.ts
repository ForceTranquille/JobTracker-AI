/**
 * Vérifications automatiques d'accessibilité (axe-core) sur des composants clés rendus dans jsdom.
 *
 * Règles WCAG 2.0/2.1/2.2 niveaux A et AA uniquement (runOnly). Désactivées, car jsdom ne calcule
 * ni mise en page ni rendu :
 *   - color-contrast : vérifiée à la place par scripts/verifier-contrastes.ts sur les jetons ;
 *   - target-size : dépend des dimensions réelles (toutes nulles dans jsdom), vérifiée sur captures.
 */
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { Type } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import axe from 'axe-core';

import { Coquille } from '../core/layout/coquille';
import { Candidature } from '../core/models/api.models';
import { CarteKanban } from '../features/candidatures/kanban/carte-kanban';
import { CarteTableau } from '../features/candidatures/kanban/carte-tableau';
import { PageConnexion } from '../features/connexion/connexion';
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
): Promise<ComponentFixture<T>> {
  TestBed.configureTestingModule({
    imports: [composant],
    providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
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
});
