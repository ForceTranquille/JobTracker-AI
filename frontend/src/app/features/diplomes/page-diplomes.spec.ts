import { Dialog } from '@angular/cdk/dialog';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import axe from 'axe-core';
import { Subject, of } from 'rxjs';

import { Diplome, DossierDiplomes } from '../../core/models/api.models';
import { ServiceNotifications } from '../../core/notifications/service-notifications';
import { ServiceConfirmation } from '../../shared/ui/service-confirmation';
import { PageDiplomes } from './page-diplomes';

const URL = '/api/profil/diplomes';

const AEC: Diplome = {
  id: 'd1',
  titre: 'AEC Analyste-programmeur',
  etablissement: 'Collège de Bois-de-Boulogne',
  pays: 'Canada',
  anneeObtention: 2020,
  niveau: 'Aec',
  domaine: 'Informatique',
  niveauEquivalence: null,
  estObtenuAuCanada: true,
  niveauReconnu: 'Aec',
  pieces: [
    { id: 'p1', type: 'Diplome', nomFichier: 'AEC.pdf', typeContenu: 'application/pdf', tailleOctets: 120_000, ajouteeLeUtc: '2026-12-17T12:00:00Z' },
  ],
  manques: ['ReleveNotes'],
};

const BAC: Diplome = {
  ...AEC,
  id: 'd2',
  titre: 'Baccalauréat technologique',
  etablissement: 'Lycée technique',
  pays: 'Maroc',
  anneeObtention: 2004,
  niveau: 'Secondaire',
  domaine: null,
  estObtenuAuCanada: false,
  niveauReconnu: null,
  pieces: [],
  manques: ['PieceDiplome', 'Equivalence', 'NiveauEquivalence', 'ReleveNotes'],
};

const DOSSIER: DossierDiplomes = { diplomes: [AEC, BAC], niveauLePlusEleve: 'Aec', dossiersIncomplets: 2 };

describe('PageDiplomes', () => {
  let fixture: ComponentFixture<PageDiplomes>;
  let http: HttpTestingController;
  let racine: HTMLElement;
  let ouvrir: ReturnType<typeof vi.fn>;
  let fermeture: Subject<Diplome | undefined>;
  let erreur: ReturnType<typeof vi.fn>;

  async function demarrer(dossier: DossierDiplomes = DOSSIER): Promise<void> {
    fermeture = new Subject();
    ouvrir = vi.fn(() => ({ closed: fermeture }));
    erreur = vi.fn();
    TestBed.configureTestingModule({
      imports: [PageDiplomes],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: Dialog, useValue: { open: ouvrir } },
        { provide: ServiceNotifications, useValue: { succes: vi.fn(), erreur, info: vi.fn() } },
        { provide: ServiceConfirmation, useValue: { confirmer: vi.fn(() => of(true)) } },
      ],
    });
    fixture = TestBed.createComponent(PageDiplomes);
    http = TestBed.inject(HttpTestingController);
    racine = fixture.nativeElement;
    http.expectOne(URL).flush(dossier);
    await fixture.whenStable();
  }

  afterEach(() => http.verify());

  it('affiche le niveau reconnu, les diplômes et ce qui manque', async () => {
    await demarrer();

    const texte = racine.textContent ?? '';
    expect(texte).toContain('AEC Analyste-programmeur');
    expect(texte).toContain('Équivalence à établir');
    expect(texte).toContain('Équivalence manquante');
    expect(texte).toContain('2 dossiers à compléter');
    expect(racine.querySelector('.synthese__valeur')?.textContent?.trim()).toBe('AEC');
    expect(racine.querySelectorAll('.diplome')).toHaveLength(2);
  });

  it('propose d’abord la pièce manquante dans le sélecteur de chaque diplôme', async () => {
    await demarrer();

    expect(racine.querySelector<HTMLSelectElement>('#type-piece-d1')!.value).toBe('ReleveNotes');
    expect(racine.querySelector<HTMLSelectElement>('#type-piece-d2')!.value).toBe('Diplome');
  });

  it('montre un état vide sans diplôme', async () => {
    await demarrer({ diplomes: [], niveauLePlusEleve: null, dossiersIncomplets: 0 });

    expect(racine.textContent).toContain('Aucun diplôme pour l’instant');
  });

  it('refuse un fichier Word sans appeler l’API, avec un message clair', async () => {
    await demarrer();

    fixture.componentInstance.analyser(new File(['x'], 'diplome.docx', { type: 'application/msword' }));
    await fixture.whenStable();

    expect(racine.querySelector('.depot__erreur')?.textContent).toContain('PDF ou une photo');
    expect(ouvrir).not.toHaveBeenCalled();
  });

  it('fait lire le document puis ouvre la fiche préremplie', async () => {
    await demarrer();
    const pdf = new File(['%PDF-1.7'], 'Relevé.pdf', { type: 'application/pdf' });

    fixture.componentInstance.analyser(pdf);
    const lecture = { typePiece: 'ReleveNotes', titre: 'AEC', etablissement: null, pays: null, anneeObtention: 2020, niveau: null, domaine: null, niveauEquivalence: null, diplomeCorrespondantId: 'd1' };
    http.expectOne(`${URL}/lecture`).flush(lecture);
    await fixture.whenStable();

    expect(ouvrir).toHaveBeenCalledTimes(1);
    expect(ouvrir.mock.calls[0][1].data).toEqual({ diplomes: DOSSIER.diplomes, fichier: pdf, lecture });

    // Fiche enregistrée : la liste est rechargée.
    fermeture.next(AEC);
    http.expectOne(URL).flush(DOSSIER);
  });

  it('ouvre quand même la fiche, vide, si l’IA ne répond pas', async () => {
    await demarrer();
    const photo = new File(['x'], 'IMG_0042.jpg', { type: 'image/jpeg' });

    fixture.componentInstance.analyser(photo);
    http.expectOne(`${URL}/lecture`).flush({ detail: 'IA indisponible' }, { status: 503, statusText: 'Service Unavailable' });
    await fixture.whenStable();

    expect(ouvrir.mock.calls[0][1].data.lecture).toBeNull();
  });

  it('n’ouvre pas la fiche quand l’API refuse le format', async () => {
    await demarrer();

    fixture.componentInstance.analyser(new File(['x'], 'faux.pdf', { type: 'application/pdf' }));
    http.expectOne(`${URL}/lecture`).flush(
      { detail: 'Ce format n’est pas pris en charge : envoyez un PDF ou une photo (JPEG, PNG ou WebP).' },
      { status: 422, statusText: 'Unprocessable Entity' },
    );
    await fixture.whenStable();

    expect(ouvrir).not.toHaveBeenCalled();
    expect(racine.querySelector('.depot__erreur')?.textContent).toContain('PDF ou une photo');
  });

  it('supprime un diplôme après confirmation et recharge la liste', async () => {
    await demarrer();

    racine.querySelector<HTMLButtonElement>('button[aria-label="Supprimer Baccalauréat technologique"]')!.click();
    http.expectOne({ method: 'DELETE', url: `${URL}/d2` }).flush(null);
    http.expectOne(URL).flush({ ...DOSSIER, diplomes: [AEC] });
  });

  it('ne présente aucune violation d’accessibilité', async () => {
    await demarrer();

    const resultat = await axe.run(racine, {
      runOnly: { type: 'tag', values: ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'] },
      rules: { 'color-contrast': { enabled: false }, 'target-size': { enabled: false } },
    });
    expect(resultat.violations.map((v) => v.id)).toEqual([]);
  });
});
