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
});
