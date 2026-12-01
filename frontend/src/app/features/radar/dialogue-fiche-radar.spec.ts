import { DIALOG_DATA, Dialog, DialogRef } from '@angular/cdk/dialog';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';

import { EntrepriseRadar } from '../../core/models/api.models';
import { ServiceConfirmation } from '../../shared/ui/service-confirmation';
import { DialogueFicheRadar } from './dialogue-fiche-radar';

const FAVORI: EntrepriseRadar = {
  id: 'f1', nom: 'CGI', ville: 'Montréal', secteur: 'Finance', siteCarrieres: null, statut: 'AContacter', contactNom: null,
  contactPoste: null, contactCourriel: null, contactLinkedIn: null, notes: null, offresActives: 4, tendance: null,
  offresVuesLeUtc: null, createdAtUtc: '2026-11-30T12:00:00Z', updatedAtUtc: null,
};

describe('DialogueFicheRadar', () => {
  let fixture: ComponentFixture<DialogueFicheRadar>;
  let http: HttpTestingController;
  let racine: HTMLElement;
  let fermer: ReturnType<typeof vi.fn>;
  let confirmer: ReturnType<typeof vi.fn>;

  const champ = (id: string) => racine.querySelector<HTMLInputElement | HTMLSelectElement | HTMLTextAreaElement>(`#${id}`)!;
  const saisir = (id: string, valeur: string) => {
    const element = champ(id);
    element.value = valeur;
    element.dispatchEvent(new Event(element instanceof HTMLSelectElement ? 'change' : 'input'));
  };
  const soumettre = () => racine.querySelector('form')!.dispatchEvent(new Event('submit'));

  beforeEach(async () => {
    fermer = vi.fn();
    confirmer = vi.fn(() => of(true));
    TestBed.configureTestingModule({
      imports: [DialogueFicheRadar],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: DIALOG_DATA, useValue: FAVORI },
        { provide: DialogRef, useValue: { close: fermer } },
        { provide: ServiceConfirmation, useValue: { confirmer } },
        { provide: Dialog, useValue: {} },
      ],
    });
    fixture = TestBed.createComponent(DialogueFicheRadar);
    http = TestBed.inject(HttpTestingController);
    racine = fixture.nativeElement;
    await fixture.whenStable();
  });

  afterEach(() => http.verify());

  it('enregistre le statut, le contact et les notes', async () => {
    saisir('fiche-statut', 'CandidatureEnvoyee');
    saisir('fiche-contact-nom', '  Julie Roy ');
    saisir('fiche-contact-courriel', 'julie.roy@exemple.test');
    saisir('fiche-notes', 'Relancer lundi.');
    soumettre();

    const requete = http.expectOne((r) => r.method === 'PUT' && r.url === '/api/radar/favoris/f1');
    expect(requete.request.body).toEqual({
      statut: 'CandidatureEnvoyee', ville: 'Montréal', secteur: 'Finance', siteCarrieres: null, contactNom: 'Julie Roy',
      contactPoste: null, contactCourriel: 'julie.roy@exemple.test', contactLinkedIn: null, notes: 'Relancer lundi.',
    });
    requete.flush(null, { status: 204, statusText: 'No Content' });

    expect(fermer).toHaveBeenCalledWith(
      expect.objectContaining({ action: 'enregistre', favori: expect.objectContaining({ statut: 'CandidatureEnvoyee', contactNom: 'Julie Roy' }) }),
    );
  });

  it('refuse une adresse invalide sans rien envoyer', async () => {
    saisir('fiche-carrieres', 'cgi.com/carrieres');
    soumettre();
    await fixture.whenStable();

    expect(racine.querySelector('#fiche-carrieres-erreur')?.textContent).toContain('adresse complète');
    expect(champ('fiche-carrieres').getAttribute('aria-invalid')).toBe('true');
  });

  it('montre le lien du profil LinkedIn saisi', async () => {
    saisir('fiche-contact-linkedin', 'https://www.linkedin.com/in/julie-roy');
    await fixture.whenStable();

    expect(racine.querySelector('a[href="https://www.linkedin.com/in/julie-roy"]')?.textContent).toContain('Ouvrir le profil');
  });

  it('affiche dans la fiche une erreur de l’API', async () => {
    soumettre();
    http.expectOne('/api/radar/favoris/f1').flush(
      { title: 'Données invalides.', errors: { contactCourriel: ['Le courriel du contact n’est pas valide.'] } },
      { status: 400, statusText: 'Bad Request' },
    );
    await fixture.whenStable();

    expect(racine.querySelector('[role="alert"]')?.textContent).toContain('courriel du contact');
    expect(fermer).not.toHaveBeenCalled();
  });

  it('retire l’entreprise après confirmation', async () => {
    [...racine.querySelectorAll<HTMLButtonElement>('button')].find((b) => b.textContent?.includes('Retirer du radar'))!.click();

    expect(confirmer).toHaveBeenCalledWith(expect.objectContaining({ titre: 'Retirer CGI du radar ?', danger: true }));
    http.expectOne((r) => r.method === 'DELETE' && r.url === '/api/radar/favoris/f1').flush(null, { status: 204, statusText: 'No Content' });
    expect(fermer).toHaveBeenCalledWith({ action: 'retire', id: 'f1' });
  });

  it('ne retire rien si la confirmation est refusée', async () => {
    confirmer.mockReturnValue(of(false));

    [...racine.querySelectorAll<HTMLButtonElement>('button')].find((b) => b.textContent?.includes('Retirer du radar'))!.click();

    expect(fermer).not.toHaveBeenCalled();
  });
});
