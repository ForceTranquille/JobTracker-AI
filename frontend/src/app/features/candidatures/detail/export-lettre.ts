/**
 * Lettre de motivation : export en Word (.docx, bibliothèque docx chargée à la demande) ou en PDF (impression du
 * navigateur), à partir du texte affiché, retouches comprises. Mise en page sobre de lettre : Calibri 11 pt,
 * marges de 2 cm, un paragraphe par bloc séparé d'une ligne vide.
 */

/** Paragraphes de la lettre : les lignes vides séparent les paragraphes, les retours simples sont conservés. */
export function paragraphesLettre(texte: string): string[][] {
  return texte
    .replace(/\r\n?/g, '\n')
    .split(/\n\s*\n/)
    .map((bloc) =>
      bloc
        .split('\n')
        // L'IA glisse parfois du gras Markdown (**texte**) : on garde le texte, sans les astérisques.
        .map((ligne) => ligne.replace(/\*\*(.+?)\*\*/g, '$1').trim())
        .filter(Boolean),
    )
    .filter((lignes) => lignes.length > 0);
}

/** Nom de fichier sûr : « Lettre de motivation - Développeur .NET - Desjardins ». */
export function nomFichierLettre(poste: string | null, entreprise: string | null): string {
  return ['Lettre de motivation', poste ?? '', entreprise ?? '']
    .map((m) => m.replace(/[\\/:*?"<>|]+/g, ' ').replace(/\s+/g, ' ').trim())
    .filter(Boolean)
    .join(' - ')
    .slice(0, 120);
}

/** Le texte vient de l'IA et de l'utilisateur : on l'échappe avant de l'écrire dans le document d'impression. */
function echapperHtml(texte: string): string {
  return texte.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
}

/** Page HTML autonome, mise en page pour l'impression. */
export function htmlLettre(texte: string, titre: string): string {
  const corps = paragraphesLettre(texte)
    .map((lignes) => `<p>${lignes.map(echapperHtml).join('<br>')}</p>`)
    .join('');
  return `<!doctype html><html lang="fr-CA"><head><meta charset="utf-8"><title>${echapperHtml(titre)}</title>
<style>
@page { margin: 2cm; }
body { font-family: Calibri, "Segoe UI", Arial, sans-serif; font-size: 11pt; line-height: 1.5; color: #111; margin: 0; }
p { margin: 0 0 10pt; break-inside: avoid; }
</style></head><body>${corps}</body></html>`;
}

/** Ouvre la boîte d'impression du navigateur (« Enregistrer en PDF »). Faux si le cadre ne peut pas être créé. */
export function imprimerLettre(texte: string, titre: string): boolean {
  // Un cadre invisible plutôt qu'une nouvelle fenêtre : pas de bloqueur de fenêtres surgissantes,
  // et l'impression ne reprend pas l'interface de l'application.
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
  fenetre.document.write(htmlLettre(texte, titre));
  fenetre.document.close();
  const titreOriginal = document.title;
  // Le titre de la page devient le nom de fichier proposé par « Enregistrer en PDF ».
  document.title = titre;
  // Court délai pour laisser le cadre appliquer ses styles avant l'impression.
  setTimeout(() => {
    fenetre.focus();
    fenetre.print();
    document.title = titreOriginal;
    // Retrait différé : certains navigateurs lisent encore le cadre juste après print().
    setTimeout(() => cadre.remove(), 1000);
  }, 50);
  return true;
}

/** Document Word (.docx) : un paragraphe par bloc, retours de ligne conservés (adresse, signature). */
export async function genererDocxLettre(texte: string): Promise<Blob> {
  // Import dynamique : la bibliothèque docx est lourde et ne sert qu'au téléchargement.
  const { Document, Packer, Paragraph, TextRun } = await import('docx');
  const paragraphes = paragraphesLettre(texte).map(
    (lignes) =>
      new Paragraph({
        spacing: { after: 200, line: 300 },
        // size est en demi-points (22 = 11 pt) ; break ajoute un retour de ligne avant chaque ligne sauf la première.
        children: lignes.map((ligne, index) => new TextRun({ text: ligne, size: 22, break: index > 0 ? 1 : undefined })),
      }),
  );
  const document = new Document({
    creator: 'JobTracker-AI',
    styles: { default: { document: { run: { font: 'Calibri' } } } },
    sections: [
      {
        // Marges en twips : 1134 = 2 cm.
        properties: { page: { margin: { top: 1134, bottom: 1134, left: 1134, right: 1134 } } },
        children: paragraphes,
      },
    ],
  });
  return Packer.toBlob(document);
}
