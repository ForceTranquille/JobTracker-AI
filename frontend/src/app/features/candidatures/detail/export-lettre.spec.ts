import { htmlLettre, nomFichierLettre, paragraphesLettre } from './export-lettre';

describe('export de la lettre', () => {
  it('découpe en paragraphes et garde les retours simples', () => {
    const texte = 'Madame, Monsieur,\r\n\r\nJe postule au poste **Développeur .NET**.\nMerci.\n\n\nRabi Marhoum\nSainte-Julienne';

    expect(paragraphesLettre(texte)).toEqual([
      ['Madame, Monsieur,'],
      ['Je postule au poste Développeur .NET.', 'Merci.'],
      ['Rabi Marhoum', 'Sainte-Julienne'],
    ]);
  });

  it('propose un nom de fichier sûr', () => {
    expect(nomFichierLettre('Développeur C#/.NET', 'Desjardins')).toBe('Lettre de motivation - Développeur C# .NET - Desjardins');
    expect(nomFichierLettre(null, null)).toBe('Lettre de motivation');
  });

  it('encode le HTML de la lettre', () => {
    const html = htmlLettre('Bonjour <script>\nligne 2', 'Lettre');

    expect(html).toContain('<p>Bonjour &lt;script&gt;<br>ligne 2</p>');
    expect(html).not.toContain('<script>');
  });
});
