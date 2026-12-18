import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { DialogueOffrePublique } from './dialogue-offre-publique';

const CORPS = {
  code: 'technicien-informatique',
  libelle: 'Technicienne ou technicien en informatique',
  categorie: 'Technique',
  niveauMinimum: 'Aec' as const,
  conditions: 'DEC en informatique, ou AEC pertinente.',
};

describe('DialogueOffrePublique', () => {
  let fixture: ComponentFixture<DialogueOffrePublique>;
  let racine: HTMLElement;
  let http: HttpTestingController;
  const fermer = vi.fn();

  beforeEach(async () => {
    TestBed.configureTestingModule({
      imports: [DialogueOffrePublique],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: DIALOG_DATA, useValue: { corps: [CORPS] } },
        { provide: DialogRef, useValue: { close: fermer } },
      ],
    });
    fixture = TestBed.createComponent(DialogueOffrePublique);
    racine = fixture.nativeElement;
    http = TestBed.inject(HttpTestingController);
    await fixture.whenStable();
  });

  afterEach(() => http.verify());

  const saisir = (id: string, valeur: string) => {
    const champ = racine.querySelector<HTMLInputElement | HTMLTextAreaElement>(`#${id}`)!;
    champ.value = valeur;
    champ.dispatchEvent(new Event('input'));
  };

  it('remplit les dates d’inscription vides à partir de l’annonce collée, et laisse la fin vide sinon', async () => {
    saisir('offre-titre', 'ÉTUDIANT - Une ou un technicien(ne) en informatique');
    saisir('offre-organisme', 'Sûreté du Québec');
    saisir('offre-exigences', 'Soumets ta candidature durant la période d’inscription suivante : Du 14 au 18 décembre 2026 à 23h59');
    await fixture.whenStable();

    expect(racine.querySelector<HTMLInputElement>('#offre-debut')!.value).toBe('2026-12-14');
    expect(racine.querySelector<HTMLInputElement>('#offre-fin')!.value).toBe('2026-12-18');
    expect(racine.textContent).toContain('Dates d’inscription trouvées dans le texte');
  });

  it('accepte une annonce entière (plus de 4 000 caractères) et une fin d’inscription vide', async () => {
    saisir('offre-titre', 'Technicien en informatique');
    saisir('offre-organisme', 'Sûreté du Québec');
    saisir('offre-exigences', 'Exigences. '.repeat(500));
    racine.querySelector<HTMLFormElement>('form')!.dispatchEvent(new Event('submit'));

    const requete = http.expectOne({ method: 'POST' });
    expect(requete.request.body.finInscription).toBeNull();
    expect(requete.request.body.exigences.length).toBeGreaterThan(4000);
  });

  it('signale un texte trop long sous le champ et y place le curseur', async () => {
    saisir('offre-titre', 'Technicien en informatique');
    saisir('offre-organisme', 'Sûreté du Québec');
    saisir('offre-exigences', 'x'.repeat(20_001));
    racine.querySelector<HTMLFormElement>('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();

    expect(racine.textContent).toContain('Texte trop long');
    expect(document.activeElement?.id).toBe('offre-exigences');
  });
});
