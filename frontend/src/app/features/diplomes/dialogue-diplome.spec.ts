import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import axe from 'axe-core';

import { Diplome, LectureDiplome } from '../../core/models/api.models';
import { DialogueDiplome, DonneesDialogueDiplome } from './dialogue-diplome';

const URL = '/api/profil/diplomes';

const BAC: Diplome = {
  id: 'd2',
  titre: 'Baccalauréat technologique',
  etablissement: 'Lycée technique',
  pays: 'Maroc',
  anneeObtention: 2004,
  niveau: 'Secondaire',
  domaine: null,
  niveauEquivalence: null,
  estObtenuAuCanada: false,
  niveauReconnu: null,
  pieces: [],
  manques: ['PieceDiplome', 'Equivalence', 'NiveauEquivalence', 'ReleveNotes'],
};

const LECTURE_VIDE: LectureDiplome = {
  typePiece: null,
  titre: null,
  etablissement: null,
  pays: null,
  anneeObtention: null,
  niveau: null,
  domaine: null,
  niveauEquivalence: null,
  diplomeCorrespondantId: null,
};

describe('DialogueDiplome', () => {
  let fixture: ComponentFixture<DialogueDiplome>;
  let http: HttpTestingController;
  let racine: HTMLElement;
  let fermer: ReturnType<typeof vi.fn>;

  const champ = <T extends HTMLElement = HTMLInputElement>(id: string) => racine.querySelector<T>(`#${id}`)!;
  const saisir = (id: string, valeur: string) => {
    const element = champ<HTMLInputElement | HTMLSelectElement>(id);
    element.value = valeur;
    element.dispatchEvent(new Event(element instanceof HTMLSelectElement ? 'change' : 'input'));
  };
  const soumettre = async () => {
    racine.querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();
  };

  async function demarrer(donnees: DonneesDialogueDiplome): Promise<void> {
    fermer = vi.fn();
    TestBed.configureTestingModule({
      imports: [DialogueDiplome],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: DIALOG_DATA, useValue: donnees },
        { provide: DialogRef, useValue: { close: fermer } },
      ],
    });
    fixture = TestBed.createComponent(DialogueDiplome);
    http = TestBed.inject(HttpTestingController);
    racine = fixture.nativeElement;
    await fixture.whenStable();
  }

  afterEach(() => http.verify());

  it('crée un diplôme saisi à la main', async () => {
    await demarrer({ diplomes: [] });

    saisir('diplome-titre', 'AEC Spécialiste en IA');
    saisir('diplome-etablissement', 'Collège de Bois-de-Boulogne');
    saisir('diplome-annee', '2026');
    await soumettre();

    const requete = http.expectOne({ method: 'POST', url: URL });
    expect(requete.request.body).toEqual({
      titre: 'AEC Spécialiste en IA',
      etablissement: 'Collège de Bois-de-Boulogne',
      pays: 'Canada',
      anneeObtention: 2026,
      niveau: 'Aec',
      domaine: null,
      niveauEquivalence: null,
    });
    requete.flush({ ...BAC, id: 'd9' });
    expect(fermer).toHaveBeenCalledWith(expect.objectContaining({ id: 'd9' }));
  });

  it('refuse une fiche incomplète sans rien envoyer et met le focus sur le premier champ', async () => {
    await demarrer({ diplomes: [] });

    saisir('diplome-annee', '1800');
    await soumettre();

    expect(racine.querySelectorAll('.champ__erreur')).toHaveLength(3);
    expect(document.activeElement?.id).toBe('diplome-titre');
  });

  it('montre le repère québécois seulement pour un diplôme étranger', async () => {
    await demarrer({ diplomes: [] });
    expect(champ('diplome-equivalence')).toBeNull();

    saisir('diplome-pays', 'Maroc');
    await fixture.whenStable();

    expect(champ('diplome-equivalence')).not.toBeNull();
  });

  it('crée le diplôme lu par l’IA puis joint le fichier déposé', async () => {
    const fichier = new File(['%PDF-1.7'], 'AEC.pdf', { type: 'application/pdf' });
    await demarrer({
      diplomes: [],
      fichier,
      lecture: { ...LECTURE_VIDE, typePiece: 'Diplome', titre: 'AEC Analyste-programmeur', etablissement: 'Bdeb', pays: 'Canada', anneeObtention: 2020, niveau: 'Aec' },
    });

    expect(champ('diplome-titre').value).toBe('AEC Analyste-programmeur');
    await soumettre();

    http.expectOne({ method: 'POST', url: URL }).flush({ ...BAC, id: 'd5', pieces: [] });
    const piece = http.expectOne({ method: 'POST', url: `${URL}/d5/pieces` });
    expect((piece.request.body as FormData).get('type')).toBe('Diplome');
    piece.flush({ id: 'p1', type: 'Diplome', nomFichier: 'AEC.pdf', typeContenu: 'application/pdf', tailleOctets: 8, ajouteeLeUtc: '2026-12-17T12:00:00Z' });

    expect(fermer).toHaveBeenCalledWith(expect.objectContaining({ id: 'd5', pieces: [expect.objectContaining({ id: 'p1' })] }));
  });

  it('rattache une équivalence au diplôme étranger et enregistre son repère', async () => {
    const fichier = new File(['%PDF-1.7'], 'Evaluation.pdf', { type: 'application/pdf' });
    await demarrer({
      diplomes: [BAC],
      fichier,
      lecture: { ...LECTURE_VIDE, typePiece: 'Equivalence', niveauEquivalence: 'Dec', diplomeCorrespondantId: 'd2' },
    });

    expect(champ<HTMLSelectElement>('diplome-cible').value).toBe('d2');
    expect(champ('diplome-titre')).toBeNull();
    expect(champ<HTMLSelectElement>('diplome-equivalence-existant').value).toBe('Dec');
    await soumettre();

    const modification = http.expectOne({ method: 'PUT', url: `${URL}/d2` });
    expect(modification.request.body.niveauEquivalence).toBe('Dec');
    expect(modification.request.body.titre).toBe('Baccalauréat technologique');
    modification.flush({ ...BAC, niveauEquivalence: 'Dec', niveauReconnu: 'Dec' });
    http.expectOne({ method: 'POST', url: `${URL}/d2/pieces` }).flush({ id: 'p2', type: 'Equivalence', nomFichier: 'Evaluation.pdf', typeContenu: 'application/pdf', tailleOctets: 8, ajouteeLeUtc: '2026-12-17T12:00:00Z' });

    expect(fermer).toHaveBeenCalled();
  });

  it('joint un relevé à un diplôme existant sans réécrire sa fiche', async () => {
    await demarrer({
      diplomes: [{ ...BAC, niveauEquivalence: 'Dec' }],
      fichier: new File(['%PDF-1.7'], 'Relevé.pdf', { type: 'application/pdf' }),
      lecture: { ...LECTURE_VIDE, typePiece: 'ReleveNotes', diplomeCorrespondantId: 'd2' },
    });

    await soumettre();

    http.expectNone({ method: 'PUT', url: `${URL}/d2` });
    http.expectOne({ method: 'POST', url: `${URL}/d2/pieces` }).flush({ id: 'p3', type: 'ReleveNotes', nomFichier: 'Relevé.pdf', typeContenu: 'application/pdf', tailleOctets: 8, ajouteeLeUtc: '2026-12-17T12:00:00Z' });
    expect(fermer).toHaveBeenCalled();
  });

  it('garde le repère du diplôme choisi à la main et ne le réécrit pas', async () => {
    await demarrer({
      diplomes: [{ ...BAC, niveauEquivalence: 'Dec' }],
      fichier: new File(['%PDF-1.7'], 'Relevé.pdf', { type: 'application/pdf' }),
      lecture: { ...LECTURE_VIDE, typePiece: 'ReleveNotes' },
    });

    saisir('diplome-cible', 'd2');
    await fixture.whenStable();
    expect(champ<HTMLSelectElement>('diplome-equivalence-existant').value).toBe('Dec');
    await soumettre();

    http.expectNone({ method: 'PUT', url: `${URL}/d2` });
    http.expectOne({ method: 'POST', url: `${URL}/d2/pieces` }).flush({ id: 'p4', type: 'ReleveNotes', nomFichier: 'Relevé.pdf', typeContenu: 'application/pdf', tailleOctets: 8, ajouteeLeUtc: '2026-12-17T12:00:00Z' });
    expect(fermer).toHaveBeenCalled();
  });

  it('garde la saisie et affiche l’erreur de l’API', async () => {
    await demarrer({ diplomes: [] });
    saisir('diplome-titre', 'AEC');
    saisir('diplome-etablissement', 'Bdeb');
    await soumettre();

    http.expectOne({ method: 'POST', url: URL }).flush(
      { detail: 'L’année d’obtention doit être comprise entre 1950 et 2100.' },
      { status: 422, statusText: 'Unprocessable Entity' },
    );
    await fixture.whenStable();

    expect(racine.querySelector('[role="alert"]')?.textContent).toContain('1950');
    expect(champ('diplome-titre').value).toBe('AEC');
    expect(fermer).not.toHaveBeenCalled();
  });

  it('ne présente aucune violation d’accessibilité', async () => {
    await demarrer({ diplomes: [BAC], fichier: new File(['x'], 'a.pdf'), lecture: null });

    const resultat = await axe.run(racine, {
      runOnly: { type: 'tag', values: ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'] },
      rules: { 'color-contrast': { enabled: false }, 'target-size': { enabled: false } },
    });
    expect(resultat.violations.map((v) => v.id)).toEqual([]);
  });
});
