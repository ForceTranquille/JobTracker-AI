import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import PizZip from 'pizzip';

import { GabaritCv } from '../../../core/models/api.models';
import { OngletCv } from './onglet-cv';

const URL_GABARIT = '/api/profil/gabarit-cv';
const GABARIT: GabaritCv = { nomFichier: 'CV Rabi.docx', tailleOctets: 40_000, modifieLeUtc: '2026-11-30T12:00:00Z' };
const CV = '# Rabi Marhoum\nDéveloppeur .NET\n## Profil\nDéveloppeur full stack.';

/** .docx valide dont une boucle n'est jamais fermée. */
function gabaritMalForme(): ArrayBuffer {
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
      + '<w:body><w:p><w:r><w:t>{#sections}</w:t></w:r></w:p></w:body></w:document>',
  );
  return zip.generate({ type: 'arraybuffer' });
}

describe('OngletCv', () => {
  let fixture: ComponentFixture<OngletCv>;
  let http: HttpTestingController;
  let racine: HTMLElement;

  const boutons = () => [...racine.querySelectorAll('button')].map((b) => b.textContent?.trim());
  const bouton = (libelle: string) =>
    [...racine.querySelectorAll<HTMLButtonElement>('button')].find((b) => b.textContent?.trim() === libelle)!;

  /** Laisse passer les promesses en attente puis répond à la prochaine requête qui correspond. */
  async function repondre(url: string, corps: unknown, statut = 200): Promise<void> {
    for (let i = 0; i < 50; i++) {
      const requetes = http.match(url);
      if (requetes.length) {
        requetes[0].flush(corps as never, { status: statut, statusText: statut === 204 ? 'No Content' : 'OK' });
        return;
      }
      await new Promise((resolve) => setTimeout(resolve, 5));
    }
    throw new Error(`Aucune requête vers ${url}.`);
  }

  async function demarrer(gabarit: GabaritCv | null): Promise<void> {
    TestBed.configureTestingModule({
      imports: [OngletCv],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    fixture = TestBed.createComponent(OngletCv);
    fixture.componentRef.setInput('cv', CV);
    http = TestBed.inject(HttpTestingController);
    racine = fixture.nativeElement;
    await repondre(URL_GABARIT, gabarit, gabarit ? 200 : 204);
    await fixture.whenStable();
  }

  /** Noms des fichiers téléchargés (clic sur le lien créé par telecharger()). */
  let telecharges: string[];

  beforeEach(() => {
    telecharges = [];
    URL.createObjectURL ??= () => '';
    URL.revokeObjectURL ??= () => undefined;
    vi.spyOn(URL, 'createObjectURL').mockReturnValue('blob:cv');
    vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(function (this: HTMLAnchorElement) {
      telecharges.push(this.download);
    });
  });

  afterEach(() => {
    http.verify();
    vi.restoreAllMocks();
  });

  it('sans gabarit, propose le Word par défaut et renvoie vers le profil', async () => {
    await demarrer(null);

    expect(boutons()).toContain('Word (.docx)');
    expect(boutons()).not.toContain('Word (mise en page par défaut)');
    expect(racine.querySelector('a[href="/profil"]')).not.toBeNull();
  });

  it('avec un gabarit, propose « mon gabarit » et la mise en page par défaut', async () => {
    await demarrer(GABARIT);

    expect(boutons()).toEqual(expect.arrayContaining(['Word (mon gabarit)', 'Word (mise en page par défaut)', 'PDF']));
    expect(racine.textContent).toContain('« CV Rabi.docx »');
  });

  it('explique une balise mal fermée du gabarit au moment de l’export', async () => {
    await demarrer(GABARIT);
    const echecs: string[] = [];
    fixture.componentInstance.echecExport.subscribe((m) => echecs.push(m));

    bouton('Word (mon gabarit)').click();
    await repondre(URL_GABARIT, GABARIT);
    await repondre(`${URL_GABARIT}/fichier`, gabaritMalForme());
    for (let i = 0; i < 50 && echecs.length === 0; i++) {
      await new Promise((resolve) => setTimeout(resolve, 10));
    }

    expect(echecs[0]).toContain('jamais fermée');
    expect(echecs[0]).toContain('mise en page par défaut');
    expect(telecharges).toEqual([]);
  });

  it('exporte avec la mise en page par défaut si le gabarit a été supprimé entre-temps', async () => {
    await demarrer(GABARIT);

    bouton('Word (mon gabarit)').click();
    await repondre(URL_GABARIT, null, 204);
    for (let i = 0; i < 100 && telecharges.length === 0; i++) {
      await new Promise((resolve) => setTimeout(resolve, 10));
    }
    await fixture.whenStable();

    // Aucune demande du fichier : le CV sort dans la mise en page par défaut.
    expect(telecharges).toEqual(['CV - Rabi Marhoum.docx']);
    expect(boutons()).toContain('Word (.docx)');
  });
});
