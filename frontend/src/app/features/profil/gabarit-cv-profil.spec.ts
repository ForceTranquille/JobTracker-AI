import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import axe from 'axe-core';
import PizZip from 'pizzip';

import { GabaritCv } from '../../core/models/api.models';
import { genererGabaritExemple } from '../candidatures/detail/gabarit-cv';
import { GabaritCvProfil } from './gabarit-cv-profil';

const URL_GABARIT = '/api/profil/gabarit-cv';
const TYPE_DOCX = 'application/vnd.openxmlformats-officedocument.wordprocessingml.document';
const GABARIT: GabaritCv = { nomFichier: 'CV Rabi.docx', tailleOctets: 48_200, modifieLeUtc: '2026-11-30T12:00:00Z' };

/** .docx minimal (types, relations et corps) dont le corps contient le texte donné. */
function docxAvec(texte: string): ArrayBuffer {
  const zip = new PizZip();
  zip.file(
    '[Content_Types].xml',
    '<?xml version="1.0" encoding="UTF-8"?><Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">'
      + '<Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>'
      + '<Default Extension="xml" ContentType="application/xml"/>'
      + '<Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/>'
      + '</Types>',
  );
  zip.file(
    '_rels/.rels',
    '<?xml version="1.0" encoding="UTF-8"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">'
      + '<Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="word/document.xml"/>'
      + '</Relationships>',
  );
  zip.file(
    'word/document.xml',
    '<?xml version="1.0" encoding="UTF-8"?><w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main">'
      + `<w:body><w:p><w:r><w:t>${texte}</w:t></w:r></w:p></w:body></w:document>`,
  );
  return zip.generate({ type: 'arraybuffer' });
}

describe('GabaritCvProfil', () => {
  let fixture: ComponentFixture<GabaritCvProfil>;
  let http: HttpTestingController;
  let racine: HTMLElement;
  let composant: GabaritCvProfil;

  async function demarrer(gabarit: GabaritCv | null): Promise<void> {
    TestBed.configureTestingModule({
      imports: [GabaritCvProfil],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    fixture = TestBed.createComponent(GabaritCvProfil);
    http = TestBed.inject(HttpTestingController);
    racine = fixture.nativeElement;
    composant = fixture.componentInstance;
    const lecture = http.expectOne(URL_GABARIT);
    if (gabarit) {
      lecture.flush(gabarit);
    } else {
      lecture.flush(null, { status: 204, statusText: 'No Content' });
    }
    await fixture.whenStable();
  }

  /** Attend la fin de la vérification asynchrone du fichier, puis la requête d'envoi. */
  async function attendreEnvoi(): Promise<ReturnType<HttpTestingController['expectOne']>> {
    for (let i = 0; i < 50; i++) {
      const requetes = http.match((r) => r.method === 'PUT' && r.url === URL_GABARIT);
      if (requetes.length) return requetes[0];
      await new Promise((resolve) => setTimeout(resolve, 10));
    }
    throw new Error('Aucun envoi du gabarit.');
  }

  afterEach(() => http.verify());

  it('sans gabarit, propose de téléverser ou de prendre le gabarit d’exemple', async () => {
    await demarrer(null);

    expect(racine.textContent).toContain('Aucun gabarit');
    expect(racine.textContent).toContain('Téléverser mon gabarit (.docx)');
    expect(racine.textContent).toContain('Gabarit d’exemple');
  });

  it('affiche le gabarit existant avec sa taille', async () => {
    await demarrer(GABARIT);

    expect(racine.querySelector('.fichier__nom')?.textContent).toBe('CV Rabi.docx');
    expect(racine.querySelector('.fichier__meta')?.textContent).toContain('47 Ko');
    expect(racine.textContent).toContain('Remplacer');
  });

  it('refuse un fichier qui n’est pas un .docx sans rien envoyer', async () => {
    await demarrer(null);

    await composant.envoyer(new File(['x'], 'CV.pdf', { type: 'application/pdf' }));
    fixture.detectChanges();

    expect(racine.querySelector('[role="alert"]')?.textContent).toContain('format .docx');
  });

  it('refuse un .docx dont une balise est mal fermée, avant l’envoi', async () => {
    await demarrer(null);

    await composant.envoyer(new File([docxAvec('{#sections}')], 'CV.docx', { type: TYPE_DOCX }));
    fixture.detectChanges();

    expect(racine.querySelector('[role="alert"]')?.textContent).toContain('jamais fermée');
  });

  it('envoie le gabarit d’exemple et affiche le fichier enregistré', async () => {
    await demarrer(null);
    const exemple = await genererGabaritExemple();

    const envoi = composant.envoyer(new File([exemple], 'Gabarit.docx', { type: TYPE_DOCX }));
    const requete = await attendreEnvoi();
    expect(requete.request.body instanceof FormData).toBe(true);
    expect((requete.request.body as FormData).get('fichier')).toBeTruthy();
    requete.flush({ ...GABARIT, nomFichier: 'Gabarit.docx' });
    await envoi;
    fixture.detectChanges();

    expect(racine.querySelector('.fichier__nom')?.textContent).toBe('Gabarit.docx');
    expect(racine.querySelector('.alerte--avertissement')).toBeNull();
    expect(racine.querySelector('.alerte--info')).toBeNull();
    await fixture.whenStable();
    expect(document.activeElement?.textContent?.trim()).toBe('Remplacer');
  });

  it('prévient quand les balises essentielles manquent', async () => {
    await demarrer(null);

    const envoi = composant.envoyer(new File([docxAvec('Mon CV sans balise')], 'CV.docx', { type: TYPE_DOCX }));
    (await attendreEnvoi()).flush(GABARIT);
    await envoi;
    fixture.detectChanges();

    expect(racine.querySelector('.alerte--avertissement')?.textContent).toContain('{nom}, {#sections}');
    expect(racine.querySelector('.alerte--info')?.textContent).toContain('{titre} ni {#introduction}');
    expect(racine.querySelector('.annonces')?.getAttribute('role')).toBe('status');
  });

  it('affiche en ligne le refus de l’API', async () => {
    await demarrer(null);

    const envoi = composant.envoyer(new File([await genererGabaritExemple()], 'CV.docx', { type: TYPE_DOCX }));
    (await attendreEnvoi()).flush(
      { title: 'Règle métier non respectée.', detail: 'Le gabarit contient des macros.' },
      { status: 422, statusText: 'Unprocessable Entity' },
    );
    await envoi;
    fixture.detectChanges();

    expect(racine.querySelector('[role="alert"]')?.textContent).toContain('macros');
  });

  it('ne présente aucune violation d’accessibilité', async () => {
    await demarrer(GABARIT);

    const resultat = await axe.run(racine, {
      runOnly: { type: 'tag', values: ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'] },
      rules: { 'color-contrast': { enabled: false }, 'target-size': { enabled: false } },
    });
    expect(resultat.violations.map((v) => v.id)).toEqual([]);
  });
});
