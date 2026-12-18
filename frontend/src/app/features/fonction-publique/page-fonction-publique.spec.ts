import { Dialog } from '@angular/cdk/dialog';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import axe from 'axe-core';
import { of } from 'rxjs';

import { FonctionPublique, OffreFonctionPublique } from '../../core/models/api.models';
import { ServiceNotifications } from '../../core/notifications/service-notifications';
import { ServiceConfirmation } from '../../shared/ui/service-confirmation';
import { echeance, ongletDe, tonVerdict } from './fonction-publique';
import { PageFonctionPublique } from './page-fonction-publique';

const CORPS = { code: 'technicien-informatique', libelle: 'Technicienne ou technicien en informatique', categorie: 'Technique', niveauMinimum: 'Aec' as const, conditions: 'AEC d’un an.' };

const OFFRE: OffreFonctionPublique = {
  id: 'o1',
  titre: 'Technicien en informatique',
  organisme: 'Revenu Québec',
  corps: CORPS,
  lieu: 'Montréal',
  numeroOffre: null,
  url: 'https://emplois.carrieres.gouv.qc.ca/offre/1',
  debutInscription: null,
  finInscription: '2026-12-19',
  anneesExperienceExigees: null,
  exigences: 'AEC en informatique',
  statut: 'AEtudier',
  source: 'Manuelle',
  dateCandidature: null,
  ajouteeLeUtc: '2026-12-17T12:00:00Z',
  verdict: 'Admissible',
  raison: 'Votre AEC répond à l’exigence (AEC ou plus).',
  joursRestants: 2,
  expiree: false,
  priorite: 100,
};

const DONNEES: FonctionPublique = {
  offres: [
    OFFRE,
    { ...OFFRE, id: 'o2', titre: 'Analyste fonctionnel', verdict: 'AVerifier', joursRestants: 25, priorite: 45, finInscription: '2027-01-11' },
    { ...OFFRE, id: 'o3', titre: 'Ancienne offre', expiree: true, joursRestants: null, priorite: 0, finInscription: '2026-12-01' },
    { ...OFFRE, id: 'o4', titre: 'Envoyée', statut: 'CandidatureEnvoyee', dateCandidature: '2026-12-10', priorite: 0 },
  ],
  niveauReconnu: 'Aec',
  anneesExperience: 4,
  corps: [CORPS],
};

describe('fonction-publique', () => {
  it('range une offre expirée ou écartée dans les archives', () => {
    expect(ongletDe(OFFRE)).toBe('aFaire');
    expect(ongletDe({ ...OFFRE, expiree: true })).toBe('archives');
    expect(ongletDe({ ...OFFRE, statut: 'Ecartee' })).toBe('archives');
    expect(ongletDe({ ...OFFRE, statut: 'CandidatureEnvoyee', expiree: true })).toBe('envoyees');
  });

  it('écrit le compte à rebours selon l’urgence', () => {
    expect(echeance({ ...OFFRE, joursRestants: 0 })).toEqual({ ton: 'danger', texte: 'Dernier jour aujourd’hui' });
    expect(echeance(OFFRE).texte).toBe('Plus que 2 jours');
    expect(echeance({ ...OFFRE, joursRestants: 30 }).ton).toBe('neutre');
    expect(echeance({ ...OFFRE, joursRestants: null, finInscription: null }).texte).toBe('Sans date limite');
    expect(echeance({ ...OFFRE, expiree: true, joursRestants: null }).texte).toContain('Terminée le');
  });

  it('colore le verdict en vert, jaune ou gris', () => {
    expect(tonVerdict('Admissible')).toBe('succes');
    expect(tonVerdict('AVerifier')).toBe('avertissement');
    expect(tonVerdict('NonAdmissible')).toBe('neutre');
  });
});

describe('PageFonctionPublique', () => {
  let fixture: ComponentFixture<PageFonctionPublique>;
  let http: HttpTestingController;
  let racine: HTMLElement;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      imports: [PageFonctionPublique],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: Dialog, useValue: { open: vi.fn(() => ({ closed: of(undefined) })) } },
        { provide: ServiceNotifications, useValue: { succes: vi.fn(), erreur: vi.fn() } },
        { provide: ServiceConfirmation, useValue: { confirmer: vi.fn(() => of(true)) } },
      ],
    });
    fixture = TestBed.createComponent(PageFonctionPublique);
    http = TestBed.inject(HttpTestingController);
    racine = fixture.nativeElement;
    http.expectOne('/api/fonction-publique/offres').flush(DONNEES);
    http.expectOne('/api/profil/diplomes').flush({ diplomes: [], niveauLePlusEleve: null, dossiersIncomplets: 0 });
    await fixture.whenStable();
  });

  afterEach(() => http.verify());

  it('montre les offres à faire par priorité, avec leur badge et leur raison', async () => {
    const titres = [...racine.querySelectorAll('.offre__titre')].map((t) => t.textContent?.trim());
    expect(titres).toEqual(['Technicien en informatique', 'Analyste fonctionnel']);
    expect(racine.textContent).toContain('Admissible');
    expect(racine.textContent).toContain('À vérifier');
    expect(racine.textContent).toContain('Plus que 2 jours');
    expect(racine.textContent).toContain('Niveau reconnu : AEC · 4 ans d’expérience');
  });

  it('note la candidature et fait passer l’offre dans « Envoyées »', async () => {
    const bouton = [...racine.querySelectorAll<HTMLButtonElement>('button')].find((b) => b.textContent?.includes('J’ai postulé'))!;
    bouton.click();
    const requete = http.expectOne({ method: 'PUT', url: '/api/fonction-publique/offres/o1/statut' });
    expect(requete.request.body.statut).toBe('CandidatureEnvoyee');
    requete.flush({ ...OFFRE, statut: 'CandidatureEnvoyee', priorite: 0 });
    await fixture.whenStable();

    expect([...racine.querySelectorAll('.offre__titre')].map((t) => t.textContent?.trim())).toEqual(['Analyste fonctionnel']);
  });

  it('filtre par mot (sans tenir compte des accents) et par admissibilité, compteurs compris', async () => {
    const compteurAFaire = () => racine.querySelector('#onglet-aFaire')?.textContent?.replace(/\D/g, '');
    const champ = racine.querySelector<HTMLInputElement>('#fp-recherche')!;
    champ.value = 'analyste';
    champ.dispatchEvent(new Event('input'));
    await fixture.whenStable();
    expect([...racine.querySelectorAll('.offre__titre')].map((t) => t.textContent?.trim())).toEqual(['Analyste fonctionnel']);
    expect(racine.textContent).toContain('1 offre sur 4');
    expect(compteurAFaire()).toBe('1');
    // Le rang reste celui de la liste complète : l'analyste est la 2e priorité.
    expect(racine.querySelector('.offre__rang')?.textContent).toContain('2');

    champ.value = 'revenu quebec';
    champ.dispatchEvent(new Event('input'));
    const caseAdmissible = racine.querySelector<HTMLInputElement>('.filtre-case input')!;
    caseAdmissible.checked = true;
    caseAdmissible.dispatchEvent(new Event('change'));
    await fixture.whenStable();
    expect([...racine.querySelectorAll('.offre__titre')].map((t) => t.textContent?.trim())).toEqual(['Technicien en informatique']);
  });

  it('propose d’effacer la recherche quand rien ne correspond', async () => {
    const champ = racine.querySelector<HTMLInputElement>('#fp-recherche')!;
    champ.value = 'pilote';
    champ.dispatchEvent(new Event('input'));
    await fixture.whenStable();
    expect(racine.textContent).toContain('Aucune offre ne correspond');

    [...racine.querySelectorAll<HTMLButtonElement>('button')].find((b) => b.textContent?.includes('Effacer les filtres'))!.click();
    await fixture.whenStable();
    expect(racine.querySelectorAll('.offre__titre')).toHaveLength(2);
  });

  it('signale que les offres trouvées sont dans un autre onglet', async () => {
    const champ = racine.querySelector<HTMLInputElement>('#fp-recherche')!;
    champ.value = 'envoyee';
    champ.dispatchEvent(new Event('input'));
    await fixture.whenStable();
    expect(racine.textContent).toContain('Rien dans cet onglet');
  });

  it('retire les filtres quand une alerte est importée, pour montrer les nouvelles offres', async () => {
    const champ = racine.querySelector<HTMLInputElement>('#fp-recherche')!;
    champ.value = 'analyste';
    champ.dispatchEvent(new Event('input'));
    await fixture.whenStable();

    (fixture.componentInstance as unknown as { alerteImportee(o: OffreFonctionPublique[]): void }).alerteImportee([
      { ...OFFRE, id: 'o9', titre: 'Technicien en réseau', priorite: 90 },
    ]);
    await fixture.whenStable();

    expect(racine.querySelector<HTMLInputElement>('#fp-recherche')!.value).toBe('');
    expect(racine.textContent).toContain('Technicien en réseau');
  });

  it('ouvre Emplois en ligne dans un nouvel onglet', () => {
    const lien = racine.querySelector<HTMLAnchorElement>('a[href="https://emplois.carrieres.gouv.qc.ca/"]')!;
    expect(lien.target).toBe('_blank');
    expect(lien.rel).toContain('noopener');
  });

  it('ne présente aucune violation d’accessibilité', async () => {
    const resultat = await axe.run(racine, {
      runOnly: { type: 'tag', values: ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'] },
      rules: { 'color-contrast': { enabled: false }, 'target-size': { enabled: false } },
    });
    expect(resultat.violations.map((v) => v.id)).toEqual([]);
  });
});

describe('historiqueAlertes', () => {
  it('compte les offres venues d’alertes par jour, le plus récent d’abord', async () => {
    const { historiqueAlertes } = await import('./import-alerte');
    const jours = historiqueAlertes([
      { ...OFFRE, source: 'AlerteCourriel', ajouteeLeUtc: '2026-12-15T15:00:00Z' },
      { ...OFFRE, source: 'AlerteCourriel', ajouteeLeUtc: '2026-12-17T15:00:00Z' },
      { ...OFFRE, source: 'AlerteCourriel', ajouteeLeUtc: '2026-12-17T16:00:00Z' },
      { ...OFFRE, source: 'Manuelle', ajouteeLeUtc: '2026-12-17T16:00:00Z' },
    ]);
    expect(jours.map((j) => j.nombre)).toEqual([2, 1]);
  });
});
