import { analyserCv, htmlCv, nomFichierCv } from './export-cv';

const CV = `# Rabi Marhoum
Développeur full stack .NET / Angular

## Profil
Développeur **full stack** cumulant 5 an(s) d'expérience.

## Compétences clés
- C# (5 an(s))
* Angular (3 an(s))
`;

describe('export du CV', () => {
  it('découpe le texte en nom, sections, puces et paragraphes', () => {
    expect(analyserCv(CV)).toEqual([
      { type: 'nom', texte: 'Rabi Marhoum' },
      { type: 'paragraphe', texte: 'Développeur full stack .NET / Angular' },
      { type: 'section', texte: 'Profil' },
      { type: 'paragraphe', texte: "Développeur full stack cumulant 5 an(s) d'expérience." },
      { type: 'section', texte: 'Compétences clés' },
      { type: 'puce', texte: 'C# (5 an(s))' },
      { type: 'puce', texte: 'Angular (3 an(s))' },
    ]);
  });

  it('produit un nom de fichier sans caractère interdit', () => {
    expect(nomFichierCv(analyserCv(CV), 'Développeur .NET / Azure')).toBe('CV - Rabi Marhoum - Développeur .NET Azure');
  });

  it('échappe le HTML et regroupe les puces dans une liste', () => {
    const html = htmlCv(analyserCv('# A <b>\n- un\n- deux\nfin'), 'CV');
    expect(html).toContain('<h1>A &lt;b&gt;</h1>');
    expect(html).toContain('<ul><li>un</li><li>deux</li></ul>');
    expect(html).toContain('<p>fin</p>');
  });

  it('place le bandeau sous le titre quand son adresse est fournie', () => {
    const html = htmlCv(analyserCv(CV), 'CV', 'https://exemple.test/cv/bandeau-empreinte.png');
    expect(html).toContain(
      '<p class="titre">Développeur full stack .NET / Angular</p><img class="bandeau" src="https://exemple.test/cv/bandeau-empreinte.png" alt="">',
    );
  });

  it('sort sans bandeau quand aucune adresse n\'est fournie', () => {
    expect(htmlCv(analyserCv(CV), 'CV')).not.toContain('class="bandeau"');
  });

  it('met en gras la ligne de poste qui précède des puces', () => {
    const html = htmlCv(analyserCv('# A\nTitre\n## Expérience\nTELUS Santé (2021 – 2024)\n- maintien'), 'CV');
    expect(html).toContain('<p class="poste">TELUS Santé (2021 – 2024)</p><ul><li>maintien</li></ul>');
  });

  it('reconnaît la ligne « > » des coordonnées et place le bandeau après elle', () => {
    const blocs = analyserCv('# A\nTitre\n> Laval · a@b.ca\n## Profil\nTexte');
    expect(blocs[2]).toEqual({ type: 'coordonnees', texte: 'Laval · a@b.ca' });

    const html = htmlCv(blocs, 'CV', 'bandeau.png');
    expect(html).toContain(
      '<p class="titre">Titre</p><p class="coordonnees">Laval · a@b.ca</p><img class="bandeau" src="bandeau.png" alt="">',
    );
    expect(html.match(/class="bandeau"/g)).toHaveLength(1);
  });

  it('garde le bandeau sous le titre quand le CV n’a pas de coordonnées', () => {
    const html = htmlCv(analyserCv('# A\nTitre\n## Profil'), 'CV', 'bandeau.png');
    expect(html).toContain('<p class="titre">Titre</p><img class="bandeau"');
  });

  it('garde une ligne « > » placée dans une section comme un paragraphe', () => {
    const blocs = analyserCv('# A\nTitre\n## Expérience\n> Migration de 40 services');
    expect(blocs[3]).toEqual({ type: 'paragraphe', texte: '> Migration de 40 services' });
  });
});
