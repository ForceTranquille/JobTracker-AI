import Docxtemplater from 'docxtemplater';
import PizZip from 'pizzip';

import { analyserCv } from './export-cv';
import {
  decouperEntete,
  donneesGabarit,
  ErreurGabarit,
  genererGabaritExemple,
  paragraphesXml,
  remplirGabarit,
  traduireErreurGabarit,
  verifierGabarit,
} from './gabarit-cv';

const CV = `# Rabi Marhoum
Développeur full stack .NET / Angular
> Laval, QC · rabi@exemple.com
Sainte-Julienne (Québec)

## Profil
Développeur full stack cumulant 5 ans d'expérience.

## Expérience professionnelle
TELUS Santé, Montréal (2021 – 2024) : analyste-programmeur
- Maintenance d'API ASP.NET
- Intégration Kafka
Novitek International (2020) : technicien
- Soutien informatique

## Compétences clés
- C#
- Angular
`;

/** Texte brut d'un .docx (balises restantes comprises). */
async function texteDocx(blob: Blob): Promise<string> {
  const zip = new PizZip(await blob.arrayBuffer());
  return new Docxtemplater(zip, { paragraphLoop: true, linebreaks: true }).getFullText();
}

/** Construit un .docx minimal dont le corps contient les paragraphes donnés. */
function docxAvec(...paragraphes: string[]): ArrayBuffer {
  const corps = paragraphes.map((p) => `<w:p><w:r><w:t xml:space="preserve">${p}</w:t></w:r></w:p>`).join('');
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
      + `<w:body>${corps}</w:body></w:document>`,
  );
  return zip.generate({ type: 'arraybuffer' });
}

describe('gabarit Word du CV', () => {
  it('range le CV en nom, titre, introduction et sections typées', () => {
    const donnees = donneesGabarit(analyserCv(CV));

    expect(donnees.nom).toBe('Rabi Marhoum');
    expect(donnees.titre).toBe('Développeur full stack .NET / Angular');
    expect(donnees.introduction).toEqual([{ texte: 'Sainte-Julienne (Québec)' }]);
    expect(donnees.sections.map((s) => s.titre)).toEqual(['Profil', 'Expérience professionnelle', 'Compétences clés']);
    expect(donnees.sections[0].elements).toEqual([
      {
        texte: "Développeur full stack cumulant 5 ans d'expérience.",
        entreprise: '',
        periode: '',
        poste: '',
        entete: false,
        puce: false,
        paragraphe: true,
      },
    ]);
    expect(donnees.sections[1].elements.map((e) => [e.texte, e.entete, e.puce])).toEqual([
      ['TELUS Santé, Montréal (2021 – 2024) : analyste-programmeur', true, false],
      ["Maintenance d'API ASP.NET", false, true],
      ['Intégration Kafka', false, true],
      ['Novitek International (2020) : technicien', true, false],
      ['Soutien informatique', false, true],
    ]);
  });

  it('sort la ligne « > » des coordonnées de l’introduction, même sans titre', () => {
    const avecTitre = donneesGabarit(analyserCv('# Rabi\nDéveloppeur\n> Laval · rabi@exemple.com\n## Profil\nTexte'));
    expect(avecTitre.titre).toBe('Développeur');
    expect(avecTitre.coordonnees).toBe('Laval · rabi@exemple.com');
    expect(avecTitre.introduction).toEqual([]);

    const sansTitre = donneesGabarit(analyserCv('# Rabi\n> Laval\n## Profil'));
    expect(sansTitre.titre).toBe('');
    expect(sansTitre.coordonnees).toBe('Laval');
  });

  it('découpe l’en-tête de poste en employeur, période et poste', () => {
    expect(decouperEntete('TELUS Santé (anciennement Morneau Shepell), Montréal (2021 – 2024) : Développeur')).toEqual({
      entreprise: 'TELUS Santé (anciennement Morneau Shepell), Montréal',
      periode: '2021 – 2024',
      poste: 'Développeur',
    });
    expect(decouperEntete('Observatoire Hydro-Québec (2026, projet de cours)')).toEqual({
      entreprise: 'Observatoire Hydro-Québec',
      periode: '2026, projet de cours',
      poste: '',
    });
    expect(decouperEntete('Acme (anciennement Beta) : Analyste')).toEqual({
      entreprise: 'Acme (anciennement Beta)',
      periode: '',
      poste: 'Analyste',
    });
    expect(decouperEntete('Projet libre')).toEqual({ entreprise: 'Projet libre', periode: '', poste: '' });
  });

  it('empile les coordonnées une par ligne pour {coordonneesLignes}', () => {
    const donnees = donneesGabarit(analyserCv('# Rabi\nTitre\n> Laval, QC · a@b.ca · github.com/rabi\n## Profil'));
    expect(donneesGabarit(analyserCv('# R')).coordonneesLignes).toBe('');
    expect(donnees.coordonneesLignes).toBe('Laval, QC\na@b.ca\ngithub.com/rabi');
  });

  it('tolère un CV sans titre ni section', () => {
    expect(donneesGabarit(analyserCv('# Rabi'))).toEqual({
      nom: 'Rabi',
      titre: '',
      coordonnees: '',
      coordonneesLignes: '',
      introduction: [],
      sections: [],
    });
  });

  it('remplit le gabarit d’exemple sans laisser de balise', async () => {
    const exemple = await genererGabaritExemple();
    const texteExemple = await texteDocx(exemple);
    expect(texteExemple).toContain('{nom}');
    expect(texteExemple).toContain('{#sections}');
    expect(texteExemple).toContain('{entreprise}');
    expect(texteExemple).toContain('{coordonneesLignes}');

    const cv = await remplirGabarit(await exemple.arrayBuffer(), analyserCv(CV));
    const texte = await texteDocx(cv);

    expect(texte).toContain('Rabi Marhoum');
    expect(texte).toContain('Développeur full stack .NET / Angular');
    expect(texte).toContain('Sainte-Julienne (Québec)');
    expect(texte).toContain('Expérience professionnelle');
    // Mise en page Signature : employeur, période et poste séparés.
    expect(texte).toContain('TELUS Santé, Montréal');
    expect(texte).toContain('2021 – 2024');
    expect(texte).toContain('analyste-programmeur');
    expect(texte).toContain('Intégration Kafka');
    expect(texte).toContain('Laval, QC');
    expect(texte).toContain('rabi@exemple.com');
    expect(texte).not.toMatch(/[{}]/);
    // Ordre conservé : la section Expérience précède Compétences, et TELUS précède Novitek.
    expect(texte.indexOf('Expérience professionnelle')).toBeLessThan(texte.indexOf('Compétences clés'));
    expect(texte.indexOf('TELUS')).toBeLessThan(texte.indexOf('Novitek'));
  });

  it('garde le texte fixe du gabarit et laisse vide une balise inconnue', async () => {
    const modele = docxAvec('CV de {nom}', 'Téléphone : 514 000-0000', 'Inconnue : [{balise_inconnue}]');

    const texte = await texteDocx(await remplirGabarit(modele, analyserCv(CV)));

    expect(texte).toContain('CV de Rabi Marhoum');
    expect(texte).toContain('Téléphone : 514 000-0000');
    expect(texte).toContain('Inconnue : []');
  });

  it('explique une balise mal fermée en français', async () => {
    const modele = docxAvec('{#sections}', '{titre}');

    await expect(remplirGabarit(modele, analyserCv(CV))).rejects.toThrow(ErreurGabarit);
    await expect(remplirGabarit(modele, analyserCv(CV))).rejects.toThrow(/sections.*jamais fermée/);
  });

  it('refuse un fichier qui n’est pas un document Word', async () => {
    const pasUnDocx = new TextEncoder().encode('bonjour').buffer as ArrayBuffer;

    await expect(remplirGabarit(pasUnDocx, analyserCv(CV))).rejects.toThrow(/pas un document Word lisible/);
    await expect(verifierGabarit(pasUnDocx)).rejects.toThrow(ErreurGabarit);
  });

  it('signale les balises absentes et les boucles qui partagent leur ligne', async () => {
    expect(await verifierGabarit(docxAvec('{nom}', '{titre}', '{#introduction}', '{texte}', '{/introduction}', '{#sections}', '{/sections}')))
      .toEqual({ absentes: [], conseillees: [], enLigne: [] });

    const vide = await verifierGabarit(docxAvec('Mon CV sans balise'));
    expect(vide.absentes).toEqual(['{nom}', '{#sections}']);
    expect(vide.conseillees).toEqual(['{titre}', '{#introduction}']);

    const enLigne = await verifierGabarit(docxAvec('{nom}', '{#sections}', '{#puce}{texte}{/puce}', '{/sections}'));
    expect(enLigne.enLigne).toEqual(['{#puce}', '{/puce}']);
  });

  it('trouve les balises placées dans l’en-tête de page', async () => {
    const zip = new PizZip(docxAvec('{#sections}', '{/sections}'));
    zip.file(
      'word/header1.xml',
      '<?xml version="1.0" encoding="UTF-8"?><w:hdr xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main">'
        + '<w:p><w:r><w:t>{nom}</w:t></w:r></w:p></w:hdr>',
    );

    expect((await verifierGabarit(zip.generate({ type: 'arraybuffer' }))).absentes).toEqual([]);
  });

  it('recolle une balise coupée en plusieurs morceaux par Word', () => {
    expect(paragraphesXml('<w:p><w:r><w:t>{#pu</w:t></w:r><w:r><w:t xml:space="preserve">ce}</w:t></w:r></w:p><w:p/>'))
      .toEqual(['{#puce}']);
  });

  it('donne un message générique pour une erreur inattendue', () => {
    expect(traduireErreurGabarit(new Error('boom')).message).toContain('n’a pas pu être lu');
  });
});
