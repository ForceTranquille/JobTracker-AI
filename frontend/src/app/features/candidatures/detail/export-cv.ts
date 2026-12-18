/**
 * CV adapté : lecture du texte structuré renvoyé par l'API (« # » nom, « ## » sections, « - » puces) et export
 * en Word (.docx, bibliothèque docx chargée à la demande) ou en PDF (impression du navigateur).
 *
 * Gabarit : Calibri, titres de section bleus soulignés, bandeau « empreinte digitale » sous l'en-tête,
 * format Lettre. Le bandeau est une image servie par le frontend ; s'il ne se charge pas, le CV sort sans.
 */

/** Couleurs du gabarit. */
const BLEU_FONCE = '1F4E79';
const BLEU = '2E75B6';
const ENCRE = '262626';
const GRIS = '595959';

/** Image du bandeau (dossier public du frontend). */
export const CHEMIN_BANDEAU = 'cv/bandeau-empreinte.png';

/**
 * Unité du CV après analyse. Le paragraphe qui suit le nom est traité comme le titre professionnel ; la ligne
 * « > » ajoutée par l'API sous ce titre porte les coordonnées du profil.
 */
export type BlocCv =
  | { type: 'nom'; texte: string }
  | { type: 'coordonnees'; texte: string }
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
    // La ligne « > » n'est une ligne de coordonnées que dans l'en-tête ; plus bas, c'est un paragraphe ordinaire.
    const dansEntete = !blocs.some((b) => b.type === 'section');
    if (dansEntete && /^>\s*/.test(ligne)) {
      const coordonnees = nettoyer(ligne.replace(/^>\s*/, ''));
      if (coordonnees) blocs.push({ type: 'coordonnees', texte: coordonnees });
    } else if (/^#\s+/.test(ligne)) {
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

/** Paragraphe suivi de puces (« Employeur, ville (dates) : poste ») : affiché en gras comme un en-tête. */
function enteteDePoste(blocs: readonly BlocCv[], index: number): boolean {
  return blocs[index].type === 'paragraphe' && blocs[index + 1]?.type === 'puce';
}

/**
 * Vrai pour le dernier bloc de l'en-tête (nom, titre, coordonnées) : le bandeau se place juste après lui.
 * L'en-tête se termine sur les coordonnées si elles suivent le nom ou le titre, sinon sur le titre.
 */
function finEntete(blocs: readonly BlocCv[], index: number): boolean {
  const bloc = blocs[index];
  if (bloc.type === 'coordonnees') {
    const precedent = blocs[index - 1];
    return precedent?.type === 'nom' || (precedent !== undefined && estTitre(blocs, index - 1));
  }
  return estTitre(blocs, index) && blocs[index + 1]?.type !== 'coordonnees';
}

/** Vrai pour le titre visé : le paragraphe qui suit directement le nom. */
function estTitre(blocs: readonly BlocCv[], index: number): boolean {
  return blocs[index].type === 'paragraphe' && index > 0 && blocs[index - 1].type === 'nom';
}

/** Le texte vient de l'IA : on l'échappe avant de l'écrire dans le document d'impression. */
function echapperHtml(texte: string): string {
  return texte.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
}

/** Page HTML autonome, mise en page pour l'impression (format Lettre), avec le bandeau sous le titre s'il est fourni. */
export function htmlCv(blocs: readonly BlocCv[], titre: string, urlBandeau: string | null = null): string {
  let corps = '';
  let dansListe = false;
  const fermerListe = () => {
    if (dansListe) {
      corps += '</ul>';
      dansListe = false;
    }
  };
  // Les puces consécutives sont regroupées dans une même liste <ul>.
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
    } else if (bloc.type === 'coordonnees') {
      corps += `<p class="coordonnees">${echapperHtml(bloc.texte)}</p>`;
    } else {
      const sousTitre = estTitre(blocs, index);
      const classe = sousTitre ? ' class="titre"' : enteteDePoste(blocs, index) ? ' class="poste"' : '';
      corps += `<p${classe}>${echapperHtml(bloc.texte)}</p>`;
    }
    if (urlBandeau && finEntete(blocs, index)) {
      corps += `<img class="bandeau" src="${echapperHtml(urlBandeau)}" alt="">`;
    }
  });
  fermerListe();
  return `<!doctype html><html lang="fr-CA"><head><meta charset="utf-8"><title>${echapperHtml(titre)}</title>
<style>
@page { size: letter; margin: 1.3cm 1.5cm; }
body { font-family: Calibri, Carlito, "Segoe UI", Arial, sans-serif; font-size: 10.5pt; line-height: 1.35; color: #${ENCRE}; margin: 0; }
h1 { font-size: 22pt; margin: 0; color: #${ENCRE}; }
.titre { font-size: 13pt; font-weight: 700; color: #${BLEU_FONCE}; margin: 0 0 6pt; }
.coordonnees { font-size: 9.5pt; color: #${GRIS}; margin: -3pt 0 6pt; }
.poste { font-weight: 700; margin: 8pt 0 2pt; }
.bandeau { display: block; width: 100%; height: 0.36in; object-fit: cover; margin: 0 0 8pt; }
h2 { font-size: 11pt; text-transform: uppercase; color: #${BLEU_FONCE};
  border-bottom: 1px solid #${BLEU}; padding-bottom: 1pt; margin: 12pt 0 5pt; break-after: avoid; }
p { margin: 0 0 5pt; }
ul { margin: 0 0 5pt; padding-left: 15pt; }
li { margin: 0 0 2pt; break-inside: avoid; }
li::marker { color: #${BLEU}; }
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
  // Adresse absolue : le cadre n'hérite pas de la base de l'application, un chemin relatif n'y trouverait pas l'image.
  fenetre.document.write(htmlCv(blocs, titre, new URL(CHEMIN_BANDEAU, document.baseURI).href));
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

/** Charge l'image du bandeau ; null si elle est introuvable (le CV sort alors sans bandeau). */
export async function chargerBandeau(): Promise<ArrayBuffer | null> {
  try {
    const reponse = await fetch(new URL(CHEMIN_BANDEAU, document.baseURI).href);
    return reponse.ok ? await reponse.arrayBuffer() : null;
  } catch {
    return null;
  }
}

/** Document Word (.docx) au format Lettre : nom, titre, bandeau, sections soulignées, puces natives. */
export async function genererDocxCv(blocs: readonly BlocCv[]): Promise<Blob> {
  const { AlignmentType, BorderStyle, Document, HeadingLevel, ImageRun, LevelFormat, Packer, Paragraph, TextRun } =
    await import('docx');
  // Tailles docx en demi-points (21 = 10,5 pt) et espacements en twips (20 par point), comme la version imprimée.
  const bandeau = await chargerBandeau();
  /** Ajoute le bandeau après le dernier bloc de l'en-tête, s'il a pu être chargé. */
  const avecBandeau = (index: number, paragraphe: InstanceType<typeof Paragraph>) =>
    !bandeau || !finEntete(blocs, index)
      ? [paragraphe]
      : [
          paragraphe,
          new Paragraph({
            spacing: { after: 120 },
            children: [
              new ImageRun({
                type: 'png',
                data: bandeau,
                transformation: { width: 708, height: 35 },
                altText: { name: 'bandeau', title: 'Bandeau', description: 'Bandeau décoratif' },
              }),
            ],
          }),
        ];
  const paragraphes = blocs.flatMap((bloc, index) => {
    switch (bloc.type) {
      case 'nom':
        return [
          new Paragraph({
            heading: HeadingLevel.TITLE,
            spacing: { after: 0 },
            children: [new TextRun({ text: bloc.texte, bold: true, size: 44, color: ENCRE })],
          }),
        ];
      case 'coordonnees':
        return avecBandeau(
          index,
          new Paragraph({
            spacing: { after: 80 },
            children: [new TextRun({ text: bloc.texte, size: 19, color: GRIS })],
          }),
        );
      case 'section':
        return [
          new Paragraph({
            heading: HeadingLevel.HEADING_2,
            spacing: { before: 220, after: 80 },
            border: { bottom: { style: BorderStyle.SINGLE, size: 6, color: BLEU, space: 1 } },
            keepNext: true,
            children: [new TextRun({ text: bloc.texte.toUpperCase(), bold: true, size: 22, color: BLEU_FONCE })],
          }),
        ];
      case 'puce':
        return [
          new Paragraph({
            numbering: { reference: 'puces', level: 0 },
            spacing: { after: 30 },
            children: [new TextRun({ text: bloc.texte, size: 21 })],
          }),
        ];
      default: {
        const sousTitre = estTitre(blocs, index);
        const poste = !sousTitre && enteteDePoste(blocs, index);
        const paragraphe = new Paragraph({
          alignment: AlignmentType.LEFT,
          spacing: { before: poste ? 120 : 0, after: sousTitre ? 80 : poste ? 30 : 100 },
          keepNext: poste,
          children: [
            new TextRun({
              text: bloc.texte,
              size: sousTitre ? 26 : 21,
              bold: sousTitre || poste,
              color: sousTitre ? BLEU_FONCE : ENCRE,
            }),
          ],
        });
        return avecBandeau(index, paragraphe);
      }
    }
  });

  const document = new Document({
    creator: 'JobTracker-AI',
    styles: {
      default: { document: { run: { font: 'Calibri', size: 21, color: ENCRE } } },
    },
    numbering: {
      config: [
        {
          reference: 'puces',
          levels: [
            {
              level: 0,
              format: LevelFormat.BULLET,
              text: '•',
              alignment: AlignmentType.LEFT,
              style: { run: { color: BLEU }, paragraph: { indent: { left: 360, hanging: 240 } } },
            },
          ],
        },
      ],
    },
    sections: [
      {
        properties: {
          // Format Lettre (8,5 × 11 po) en twips ; marges de 1,3 cm en haut et en bas, 1,5 cm sur les côtés.
          page: { size: { width: 12240, height: 15840 }, margin: { top: 737, bottom: 737, left: 850, right: 850 } },
        },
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
  // On libère l'URL après coup : la révoquer tout de suite peut annuler le téléchargement dans certains navigateurs.
  setTimeout(() => URL.revokeObjectURL(url), 1000);
}
