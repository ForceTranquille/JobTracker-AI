import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import axe from 'axe-core';
import { of } from 'rxjs';

import { EntrepriseRadar, EvenementRadar } from '../../core/models/api.models';
import { ServiceConfirmation } from '../../shared/ui/service-confirmation';
import { ChangementChronologie, ChronologieRadar } from './chronologie-radar';

const hier = new Date(Date.now() - 86_400_000).toISOString();
const ENTRETIEN: EvenementRadar = { id: 'e2', etape: 'Entretien', description: 'Avec Julie', automatique: false, survenuLeUtc: hier };
const STATUT: EvenementRadar = { id: 'e1', etape: 'ChangementStatut', description: 'À contacter → Contactée', automatique: true, survenuLeUtc: hier };

const FAVORI: EntrepriseRadar = {
  id: 'f1', nom: 'CGI', ville: null, secteur: null, siteCarrieres: null, statut: 'Contactee', contactNom: 'Julie Roy',
  contactPoste: null, contactCourriel: null, contactLinkedIn: null, notes: null, offresActives: null, tendance: null,
  offresVuesLeUtc: null, createdAtUtc: hier, updatedAtUtc: null, evenements: [ENTRETIEN, STATUT], prochaineAction: null, prochaineActionLe: null,
};

describe('ChronologieRadar', () => {
  let fixture: ComponentFixture<ChronologieRadar>;
  let http: HttpTestingController;
  let racine: HTMLElement;
  let changements: ChangementChronologie[];
  let confirmer: ReturnType<typeof vi.fn>;

  const bouton = (texte: string) => [...racine.querySelectorAll<HTMLButtonElement>('button')].find((b) => b.textContent?.trim() === texte)!;
  const choisir = (etape: string) => racine.querySelector<HTMLInputElement>(`input[value="${etape}"]`)!.click();

  beforeEach(async () => {
    confirmer = vi.fn(() => of(true));
    TestBed.configureTestingModule({
      imports: [ChronologieRadar],
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: ServiceConfirmation, useValue: { confirmer } }],
    });
    fixture = TestBed.createComponent(ChronologieRadar);
    fixture.componentRef.setInput('favori', FAVORI);
    changements = [];
    fixture.componentInstance.change.subscribe((c) => changements.push(c));
    http = TestBed.inject(HttpTestingController);
    racine = fixture.nativeElement;
    document.body.appendChild(racine);
    await fixture.whenStable();
  });

  afterEach(() => {
    http.verify();
    racine.remove();
  });

  it('affiche le parcours : jalons typés et changements de statut discrets', () => {
    const jalons = [...racine.querySelectorAll('.fil > .jalon')];
    expect(jalons[0].classList).toContain('jalon--avenir');
    expect(jalons[1].getAttribute('data-famille')).toBe('entretien');
    expect(jalons[1].textContent).toContain('Avec Julie');
    expect(jalons[2].classList).toContain('jalon--statut');
    expect(jalons[2].textContent).toContain('Passée à « Contactée »');
  });

  it('n’active « Ajouter l’étape » qu’avec une étape choisie, et une note qu’avec un texte', async () => {
    expect(bouton('Ajouter l’étape').disabled).toBe(true);
    choisir('Note');
    await fixture.whenStable();
    expect(bouton('Ajouter l’étape').disabled).toBe(true);
    choisir('Appel');
    await fixture.whenStable();
    expect(bouton('Ajouter l’étape').disabled).toBe(false);
  });

  it('ajoute une étape datée et propose la relance qui suit', async () => {
    choisir('CvEnvoye');
    const date = racine.querySelector<HTMLInputElement>('#chronologie-date')!;
    date.value = '2026-11-25';
    date.dispatchEvent(new Event('change'));
    await fixture.whenStable();
    bouton('Ajouter l’étape').click();

    const requete = http.expectOne('/api/radar/favoris/f1/demarches');
    expect(requete.request.body.etape).toBe('CvEnvoye');
    expect(new Date(requete.request.body.survenuLeUtc).getDate()).toBe(25);
    const cv: EvenementRadar = { id: 'e3', etape: 'CvEnvoye', description: null, automatique: false, survenuLeUtc: requete.request.body.survenuLeUtc };
    requete.flush({ ...FAVORI, statut: 'CandidatureEnvoyee', evenements: [ENTRETIEN, cv, STATUT] });
    await fixture.whenStable();

    expect(changements.at(-1)?.statut).toBe('CandidatureEnvoyee');
    expect(racine.textContent).toContain('CV envoyé');
    expect(racine.textContent).toContain('Relancer Julie Roy ?');

    bouton('Prévoir').click();
    const prevue = http.expectOne((r) => r.method === 'PUT' && r.url === '/api/radar/favoris/f1/prochaine-etape');
    expect(prevue.request.body.action).toBe('Relancer Julie Roy');
    prevue.flush(null, { status: 204, statusText: 'No Content' });
    await fixture.whenStable();
    expect(changements.at(-1)?.prochaineAction).toBe('Relancer Julie Roy');
    expect(racine.querySelector('.jalon--avenir')?.textContent).toContain('dans 7 jours');
  });

  it('annonce chaque ajout, même répété', async () => {
    for (const id of ['e4', 'e5']) {
      choisir('Relance');
      await fixture.whenStable();
      bouton('Ajouter l’étape').click();
      http.expectOne('/api/radar/favoris/f1/demarches').flush({
        ...FAVORI,
        evenements: [{ id, etape: 'Relance', description: null, automatique: false, survenuLeUtc: new Date().toISOString() }],
      });
      await fixture.whenStable();
      expect(racine.querySelector('[aria-live="polite"]')?.textContent).toContain('Étape « Relance » ajoutée.');
    }
  });

  it('retire une étape après confirmation et marque la prochaine comme faite', async () => {
    racine.querySelector<HTMLButtonElement>('.jalon__retirer')!.click();
    expect(confirmer).toHaveBeenCalledWith(expect.objectContaining({ titre: 'Retirer cette étape ?' }));
    http.expectOne((r) => r.method === 'DELETE' && r.url === '/api/radar/favoris/f1/demarches/e2').flush(null, { status: 204, statusText: 'No Content' });
    await fixture.whenStable();
    expect(changements.at(-1)?.evenements.map((e) => e.id)).toEqual(['e1']);

    // Un nouveau favori en entrée remplace l'état local.
    fixture.componentRef.setInput('favori', { ...FAVORI, prochaineAction: 'Relancer', prochaineActionLe: null });
    await fixture.whenStable();
    bouton('C’est fait').click();
    const fait = http.expectOne('/api/radar/favoris/f1/prochaine-etape');
    expect(fait.request.body).toEqual({ action: null, le: null });
    fait.flush(null, { status: 204, statusText: 'No Content' });
  });

  it('Entrée dans la prochaine étape l’enregistre, sans rien d’autre', async () => {
    bouton('Prévoir la prochaine étape').click();
    await fixture.whenStable();
    const champ = racine.querySelector<HTMLInputElement>('#chronologie-prochaine-action')!;
    champ.value = 'Relancer Julie';
    champ.dispatchEvent(new Event('input'));
    const entree = new KeyboardEvent('keydown', { key: 'Enter', cancelable: true, bubbles: true });
    champ.dispatchEvent(entree);

    expect(entree.defaultPrevented).toBe(true);
    http.expectOne((r) => r.method === 'PUT' && r.url === '/api/radar/favoris/f1/prochaine-etape').flush(null, { status: 204, statusText: 'No Content' });
  });

  it('Entrée sur une pastille ajoute l’étape au lieu d’enregistrer la fiche', async () => {
    choisir('CvEnvoye');
    await fixture.whenStable();
    const entree = new KeyboardEvent('keydown', { key: 'Enter', cancelable: true, bubbles: true });
    racine.querySelector<HTMLInputElement>('input[value="CvEnvoye"]')!.dispatchEvent(entree);

    expect(entree.defaultPrevented).toBe(true);
    http.expectOne('/api/radar/favoris/f1/demarches').flush({ ...FAVORI });
  });

  it('refuse une étape datée dans le futur et signale l’enregistrement en cours', async () => {
    const occupe: boolean[] = [];
    fixture.componentInstance.occupe.subscribe((o) => occupe.push(o));
    choisir('Appel');
    const date = racine.querySelector<HTMLInputElement>('#chronologie-date')!;
    date.value = '2099-01-01';
    date.dispatchEvent(new Event('change'));
    await fixture.whenStable();
    expect(bouton('Ajouter l’étape').disabled).toBe(true);
    expect(racine.querySelector('#chronologie-date-erreur')).not.toBeNull();

    date.value = '';
    date.dispatchEvent(new Event('change'));
    await fixture.whenStable();
    bouton('Ajouter l’étape').click();
    await fixture.whenStable();
    expect(occupe.at(-1)).toBe(true);
    http.expectOne('/api/radar/favoris/f1/demarches').flush({ title: 'x' }, { status: 500, statusText: 'Erreur' });
    await fixture.whenStable();
    expect(occupe.at(-1)).toBe(false);
    expect(racine.querySelector('[role="alert"]')).not.toBeNull();
  });

  it('ne présente aucune violation d’accessibilité', async () => {
    const resultat = await axe.run(racine);
    expect(resultat.violations.map((v) => v.id)).toEqual([]);
  });
});
