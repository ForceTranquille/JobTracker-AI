/**
 * Gabarit Word de l'utilisateur : son propre .docx, dont les balises sont remplies avec le CV adapté.
 *
 * Balises reconnues (syntaxe docxtemplater, une balise seule sur sa ligne pour les boucles) :
 *
 *   {nom}  {titre}
 *   {#introduction} {texte} {/introduction}   lignes placées avant la première section
 *   {#sections}
 *     {titre}                                  titre de la section (« Expérience professionnelle »)
 *     {#elements}
 *       {#entete} {texte} {/entete}            ligne d'en-tête de poste (« Employeur, ville (dates) : poste »)
 *       {#puce} {texte} {/puce}                élément de liste
 *       {#paragraphe} {texte} {/paragraphe}    paragraphe ordinaire
 *     {/elements}
 *   {/sections}
 *
 * Tout le reste du document (coordonnées, photo, couleurs, polices, marges) est gardé tel quel.
 * Les bibliothèques (docxtemplater, pizzip, docx) sont chargées seulement au moment de l'export.
 */
import { BlocCv } from './export-cv';

/** Élément d'une section : un seul des trois indicateurs est vrai. */
export interface ElementGabarit {
  texte: string;
  entete: boolean;
  puce: boolean;
  paragraphe: boolean;
}

export interface SectionGabarit {
  titre: string;
  elements: ElementGabarit[];
}

export interface DonneesGabarit {
  nom: string;
  titre: string;
  introduction: { texte: string }[];
  sections: SectionGabarit[];
}

/** Erreur de gabarit, avec un message prêt à afficher. */
export class ErreurGabarit extends Error {}

/** Type MIME d'un document Word. */
const TYPE_DOCX = 'application/vnd.openxmlformats-officedocument.wordprocessingml.document';

/** Balises minimales attendues dans un gabarit utile. */
const BALISES_ESSENTIELLES = ['{nom}', '{#sections}'];

/**
 * Transforme le CV découpé en blocs en données pour le gabarit. Le premier paragraphe après le nom est le titre
 * visé ; les autres lignes placées avant la première section vont dans « introduction ». Un paragraphe suivi de
 * puces est un en-tête de poste, comme dans la mise en page par défaut.
 */
export function donneesGabarit(blocs: readonly BlocCv[]): DonneesGabarit {
  const donnees: DonneesGabarit = { nom: '', titre: '', introduction: [], sections: [] };
  let section: SectionGabarit | null = null;

  blocs.forEach((bloc, index) => {
    switch (bloc.type) {
      case 'nom':
        donnees.nom ||= bloc.texte;
        return;
      case 'section':
        section = { titre: bloc.texte, elements: [] };
        donnees.sections.push(section);
        return;
      default: {
        if (bloc.type === 'paragraphe' && !donnees.titre && !section && blocs[index - 1]?.type === 'nom') {
          donnees.titre = bloc.texte;
          return;
        }
        if (!section) {
          donnees.introduction.push({ texte: bloc.texte });
          return;
        }
        const entete = bloc.type === 'paragraphe' && blocs[index + 1]?.type === 'puce';
        (section as SectionGabarit).elements.push({
          texte: bloc.texte,
          entete,
          puce: bloc.type === 'puce',
          paragraphe: bloc.type === 'paragraphe' && !entete,
        });
      }
    }
  });
  return donnees;
}

interface ErreurDocxtemplater {
  properties?: {
    id?: string;
    xtag?: string;
    explanation?: string;
    errors?: ErreurDocxtemplater[];
  };
}

/** Identifiants d'erreur docxtemplater qui concernent une balise. */
const IDS_BALISE = new Set([
  'unclosed_tag',
  'unclosed_loop',
  'unopened_tag',
  'unopened_loop',
  'closing_tag_does_not_match_opening_tag',
  'duplicate_open_tag',
  'duplicate_close_tag',
]);

/** Message en français pour une erreur de balise signalée par docxtemplater. */
function expliquer(erreur: ErreurDocxtemplater): string {
  const balise = erreur.properties?.xtag ? `« ${erreur.properties.xtag} »` : 'une balise';
  switch (erreur.properties?.id) {
    case 'unclosed_tag':
    case 'unclosed_loop':
      return `${balise} est ouverte mais jamais fermée.`;
    case 'unopened_tag':
    case 'unopened_loop':
      return `${balise} est fermée sans avoir été ouverte.`;
    case 'closing_tag_does_not_match_opening_tag':
      return `la fermeture de ${balise} ne correspond pas à la balise ouverte.`;
    case 'duplicate_open_tag':
    case 'duplicate_close_tag':
      return `${balise} contient une accolade en trop.`;
    default:
      return `${balise} est mal formée.`;
  }
}

/** Traduit l'erreur levée par docxtemplater (souvent plusieurs erreurs regroupées) en ErreurGabarit. */
export function traduireErreurGabarit(erreur: unknown): ErreurGabarit {
  const brute = erreur as ErreurDocxtemplater;
  const toutes = brute?.properties?.errors?.length ? brute.properties.errors : brute?.properties ? [brute] : [];
  // Seules les erreurs qui visent une balise sont expliquées ; les autres (type de fichier non reconnu…) donnent
  // le message générique.
  const liste = toutes.filter((e) => e.properties?.xtag || IDS_BALISE.has(e.properties?.id ?? ''));
  if (liste.length === 0) {
    return new ErreurGabarit('Le gabarit Word n’a pas pu être lu. Vérifiez qu’il s’ouvre bien dans Word.');
  }
  const details = [...new Set(liste.map(expliquer))].slice(0, 3).join(' ');
  return new ErreurGabarit(`Votre gabarit contient une erreur de balise : ${details}`);
}

/** Remplit le gabarit .docx avec le CV. Lève ErreurGabarit si le fichier ou ses balises sont invalides. */
export async function remplirGabarit(modele: ArrayBuffer, blocs: readonly BlocCv[]): Promise<Blob> {
  const [{ default: PizZip }, { default: Docxtemplater }] = await Promise.all([import('pizzip'), import('docxtemplater')]);
  let zip: InstanceType<typeof PizZip>;
  try {
    zip = new PizZip(modele);
  } catch {
    throw new ErreurGabarit('Le gabarit n’est pas un document Word lisible. Téléversez-le de nouveau dans Profil.');
  }
  try {
    const document = new Docxtemplater(zip, {
      paragraphLoop: true,
      linebreaks: true,
      // Une balise inconnue sort vide plutôt qu'« undefined ».
      nullGetter: () => '',
    });
    document.render(donneesGabarit(blocs));
    return new Blob([document.toArrayBuffer({ compression: 'DEFLATE' })], { type: TYPE_DOCX });
  } catch (erreur) {
    throw traduireErreurGabarit(erreur);
  }
}

/**
 * Vérifie un gabarit avant de l'envoyer : lisible par docxtemplater et porteur des balises essentielles.
 * Retourne la liste des balises essentielles absentes (vide si tout va bien). Lève ErreurGabarit si le fichier
 * est illisible ou si une balise est mal formée.
 */
export async function verifierGabarit(modele: ArrayBuffer): Promise<string[]> {
  const [{ default: PizZip }, { default: Docxtemplater }] = await Promise.all([import('pizzip'), import('docxtemplater')]);
  let zip: InstanceType<typeof PizZip>;
  try {
    zip = new PizZip(modele);
  } catch {
    throw new ErreurGabarit('Ce fichier n’est pas un document Word lisible (.docx).');
  }
  try {
    const document = new Docxtemplater(zip, { paragraphLoop: true, linebreaks: true });
    const texte = document.getFullText();
    return BALISES_ESSENTIELLES.filter((balise) => !texte.includes(balise));
  } catch (erreur) {
    throw traduireErreurGabarit(erreur);
  }
}

/**
 * Gabarit d'exemple à télécharger : toutes les balises, déjà mises en forme (nom en grand, sections soulignées,
 * puces natives). L'utilisateur le modifie dans Word (coordonnées, couleurs, police) puis le téléverse.
 */
export async function genererGabaritExemple(): Promise<Blob> {
  const { AlignmentType, BorderStyle, Document, LevelFormat, Packer, Paragraph, TextRun } = await import('docx');
  const BLEU = '2E75B6';
  const BLEU_FONCE = '1F4E79';
  const GRIS = '7F7F7F';

  const ligne = (texte: string, options: { gras?: boolean; taille?: number; couleur?: string; apres?: number } = {}) =>
    new Paragraph({
      spacing: { after: options.apres ?? 0 },
      children: [new TextRun({ text: texte, bold: options.gras, size: options.taille, color: options.couleur })],
    });
  /** Balise de boucle seule sur sa ligne : la ligne disparaît du CV final. */
  const balise = (texte: string) => ligne(texte, { couleur: GRIS, taille: 16 });

  const document = new Document({
    creator: 'JobTracker-AI',
    styles: { default: { document: { run: { font: 'Calibri', size: 21, color: '262626' } } } },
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
          page: { size: { width: 12240, height: 15840 }, margin: { top: 737, bottom: 737, left: 850, right: 850 } },
        },
        children: [
          ligne('{nom}', { gras: true, taille: 44 }),
          ligne('{titre}', { gras: true, taille: 26, couleur: BLEU_FONCE }),
          ligne('Votre ville · 514 000-0000 · vous@exemple.com · linkedin.com/in/vous', { couleur: GRIS, apres: 160 }),
          balise('{#introduction}'),
          ligne('{texte}', { apres: 80 }),
          balise('{/introduction}'),
          balise('{#sections}'),
          new Paragraph({
            spacing: { before: 220, after: 80 },
            border: { bottom: { style: BorderStyle.SINGLE, size: 6, color: BLEU, space: 1 } },
            keepNext: true,
            children: [new TextRun({ text: '{titre}', bold: true, size: 22, color: BLEU_FONCE, allCaps: true })],
          }),
          balise('{#elements}'),
          balise('{#entete}'),
          new Paragraph({
            spacing: { before: 120, after: 30 },
            keepNext: true,
            children: [new TextRun({ text: '{texte}', bold: true })],
          }),
          balise('{/entete}'),
          balise('{#puce}'),
          new Paragraph({ numbering: { reference: 'puces', level: 0 }, spacing: { after: 30 }, children: [new TextRun('{texte}')] }),
          balise('{/puce}'),
          balise('{#paragraphe}'),
          ligne('{texte}', { apres: 100 }),
          balise('{/paragraphe}'),
          balise('{/elements}'),
          balise('{/sections}'),
        ],
      },
    ],
  });
  return Packer.toBlob(document);
}
