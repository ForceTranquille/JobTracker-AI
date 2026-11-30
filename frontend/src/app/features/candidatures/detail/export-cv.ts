/**
 * CV adapté : lecture du texte structuré renvoyé par l'API (« # » nom, « ## » sections, « - » puces) et export
 * en Word (.docx, bibliothèque docx chargée à la demande) ou en PDF (impression du navigateur).
 */

export type BlocCv =
  | { type: 'nom'; texte: string }
  | { type: 'section'; texte: string }
  | { type: 'puce'; texte: string }
  | { type: 'paragraphe'; texte: string };

/** Retire le gras Markdown éventuel (« **C#** » → « C# »). */
function nettoyer(texte: string): string {
  return texte.replace(/\*\*(.+?)\*\*/g, '$1').replace(/__(.+?)__/g, '$1').trim();
}

/** Découpe le CV en blocs ; les lignes vides séparent les paragraphes. */
export function analyserCv(texte: string): BlocCv[] {
  const blocs: BlocCv[] = [];
  for (const brute of texte.replace(/\r\n?/g, '\n').split('\n')) {
    const ligne = brute.trim();
    if (!ligne) {
      continue;
    }
    if (/^#\s+/.test(ligne)) {
      blocs.push({ type: 'nom', texte: nettoyer(ligne.replace(/^#\s+/, '')) });
    } else if (/^#{2,}\s+/.test(ligne)) {
      blocs.push({ type: 'section', texte: nettoyer(ligne.replace(/^#{2,}\s+/, '')) });
    } else if (/^[-*•]\s+/.test(ligne)) {
      blocs.push({ type: 'puce', texte: nettoyer(ligne.replace(/^[-*•]\s+/, '')) });
    } else {
      blocs.push({ type: 'paragraphe', texte: nettoyer(ligne) });
    }
  }
  return blocs;
}

/** Nom de fichier sûr : « CV - Rabi Marhoum - Développeur .NET ». */
export function nomFichierCv(blocs: readonly BlocCv[], poste: string | null): string {
  const nom = blocs.find((b) => b.type === 'nom')?.texte ?? 'CV';
  const morceaux = ['CV', nom, poste ?? ''].map((m) => m.replace(/[\\/:*?"<>|]+/g, ' ').replace(/\s+/g, ' ').trim()).filter(Boolean);
  return morceaux.join(' - ').slice(0, 120);
}

function echapperHtml(texte: string): string {
  return texte.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
}

/** Page HTML autonome, mise en page pour l'impression (A4 / Lettre, marges de 2 cm). */
export function htmlCv(blocs: readonly BlocCv[], titre: string): string {
  let corps = '';
  let dansListe = false;
  const fermerListe = () => {
    if (dansListe) {
      corps += '</ul>';
      dansListe = false;
    }
  };
  blocs.forEach((bloc, index) => {
    if (bloc.type === 'puce') {
      if (!dansListe) {
        corps += '<ul>';
        dansListe = true;
      }
      corps += `<li>${echapperHtml(bloc.texte)}</li>`;
      return;
    }
    fermerListe();
    if (bloc.type === 'nom') {
      corps += `<h1>${echapperHtml(bloc.texte)}</h1>`;
    } else if (bloc.type === 'section') {
      corps += `<h2>${echapperHtml(bloc.texte)}</h2>`;
    } else {
      const sousTitre = index > 0 && blocs[index - 1].type === 'nom';
      corps += `<p${sousTitre ? ' class="titre"' : ''}>${echapperHtml(bloc.texte)}</p>`;
    }
  });
  fermerListe();
  return `<!doctype html><html lang="fr-CA"><head><meta charset="utf-8"><title>${echapperHtml(titre)}</title>
<style>
@page { margin: 2cm; }
body { font-family: Calibri, "Segoe UI", Arial, sans-serif; font-size: 11pt; line-height: 1.4; color: #111; margin: 0; }
h1 { font-size: 22pt; margin: 0 0 2pt; }
.titre { font-size: 12.5pt; color: #3f3f8f; margin: 0 0 10pt; }
h2 { font-size: 12pt; text-transform: uppercase; letter-spacing: .04em; color: #3f3f8f;
  border-bottom: 1px solid #c7c9e6; padding-bottom: 2pt; margin: 14pt 0 6pt; break-after: avoid; }
p { margin: 0 0 6pt; }
ul { margin: 0 0 6pt; padding-left: 16pt; }
li { margin: 0 0 3pt; break-inside: avoid; }
</style></head><body>${corps}</body></html>`;
}

/** Ouvre la boîte d'impression du navigateur (« Enregistrer en PDF »). Faux si la fenêtre est bloquée. */
export function imprimerCv(blocs: readonly BlocCv[], titre: string): boolean {
  const cadre = document.createElement('iframe');
  cadre.setAttribute('aria-hidden', 'true');
  cadre.style.cssText = 'position:fixed;right:0;bottom:0;width:0;height:0;border:0;';
  document.body.appendChild(cadre);
  const fenetre = cadre.contentWindow;
  if (!fenetre) {
    cadre.remove();
    return false;
  }
  fenetre.document.open();
  fenetre.document.write(htmlCv(blocs, titre));
  fenetre.document.close();
  const titreOriginal = document.title;
  // Le titre de la page devient le nom de fichier proposé par « Enregistrer en PDF ».
  document.title = titre;
  setTimeout(() => {
    fenetre.focus();
    fenetre.print();
    document.title = titreOriginal;
    setTimeout(() => cadre.remove(), 1000);
  }, 50);
  return true;
}

/** Document Word (.docx) : nom en titre, sections avec filet, puces natives. */
export async function genererDocxCv(blocs: readonly BlocCv[]): Promise<Blob> {
  const { AlignmentType, BorderStyle, Document, HeadingLevel, Packer, Paragraph, TextRun } = await import('docx');
  const accent = '3F3F8F';
  const paragraphes = blocs.map((bloc, index) => {
    switch (bloc.type) {
      case 'nom':
        return new Paragraph({
          heading: HeadingLevel.TITLE,
          spacing: { after: 40 },
          children: [new TextRun({ text: bloc.texte, bold: true, size: 44, color: '111111' })],
        });
      case 'section':
        return new Paragraph({
          heading: HeadingLevel.HEADING_2,
          spacing: { before: 280, after: 120 },
          border: { bottom: { style: BorderStyle.SINGLE, size: 6, color: 'C7C9E6', space: 2 } },
          keepNext: true,
          children: [new TextRun({ text: bloc.texte.toUpperCase(), bold: true, size: 24, color: accent })],
        });
      case 'puce':
        return new Paragraph({
          bullet: { level: 0 },
          spacing: { after: 60 },
          children: [new TextRun({ text: bloc.texte, size: 22 })],
        });
      default: {
        const sousTitre = index > 0 && blocs[index - 1].type === 'nom';
        return new Paragraph({
          alignment: AlignmentType.LEFT,
          spacing: { after: sousTitre ? 200 : 120 },
          children: [new TextRun({ text: bloc.texte, size: sousTitre ? 25 : 22, color: sousTitre ? accent : '111111' })],
        });
      }
    }
  });

  const document = new Document({
    creator: 'JobTracker-AI',
    styles: { default: { document: { run: { font: 'Calibri' } } } },
    sections: [
      {
        properties: { page: { margin: { top: 1134, bottom: 1134, left: 1134, right: 1134 } } },
        children: paragraphes,
      },
    ],
  });
  return Packer.toBlob(document);
}

/** Déclenche le téléchargement d'un fichier. */
export function telecharger(blob: Blob, nomFichier: string): void {
  const url = URL.createObjectURL(blob);
  const lien = document.createElement('a');
  lien.href = url;
  lien.download = nomFichier;
  document.body.appendChild(lien);
  lien.click();
  lien.remove();
  setTimeout(() => URL.revokeObjectURL(url), 1000);
}
