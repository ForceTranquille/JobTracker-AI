import { Diplome } from '../../core/models/api.models';
import { ManqueDossierDiplome, TypePieceDiplome } from '../../core/models/enums';
import { TonBadge } from '../../shared/ui/badge';

/** Taille maximale acceptée par l'API (10 Mo). */
export const TAILLE_MAX_PIECE = 10 * 1024 * 1024;

/** Au-delà, une photo n'est pas envoyée à la lecture automatique (limite du service d'IA). */
export const TAILLE_MAX_LECTURE_IMAGE = 5 * 1024 * 1024;

/** Types acceptés par le champ fichier ; sur iPhone, ils proposent l'appareil photo et la photothèque. */
export const TYPES_ACCEPTES = 'application/pdf,image/jpeg,image/png,image/webp';

const EXTENSIONS = ['.pdf', '.jpg', '.jpeg', '.png', '.webp'];
const TYPES_MIME = TYPES_ACCEPTES.split(',');

/**
 * Message d'erreur si le fichier ne peut pas être envoyé, sinon null. L'API revérifie le contenu réel ; ici, on
 * évite seulement un aller-retour pour un fichier manifestement refusé (Word, HEIC, trop gros).
 */
export function verifierFichier(fichier: File): string | null {
  if (fichier.size === 0) return 'Ce fichier est vide.';
  if (fichier.size > TAILLE_MAX_PIECE) {
    return 'Le fichier dépasse 10 Mo. Prenez une photo un peu moins grande ou réduisez le PDF.';
  }
  const nom = fichier.name.toLowerCase();
  const typeConnu = TYPES_MIME.includes(fichier.type) || EXTENSIONS.some((e) => nom.endsWith(e));
  if (!typeConnu) {
    return nom.endsWith('.heic') || nom.endsWith('.heif')
      ? 'Les photos HEIC ne sont pas prises en charge : choisissez « Le plus compatible » dans Réglages > Appareil photo > Formats, ou envoyez un PDF.'
      : 'Ce format n’est pas pris en charge : envoyez un PDF ou une photo (JPEG, PNG ou WebP).';
  }
  return null;
}

/** Taille lisible : en Ko sous 1 Mo (au moins 1 Ko), en Mo avec une décimale au-delà. */
export function tailleLisible(octets: number): string {
  return octets < 1024 * 1024
    ? `${Math.max(1, Math.round(octets / 1024))} Ko`
    : `${(octets / (1024 * 1024)).toLocaleString('fr-CA', { maximumFractionDigits: 1 })} Mo`;
}

/** Ton de la pastille d'un manque : ce qui bloque une candidature passe avant le relevé, souvent facultatif. */
export function tonManque(manque: ManqueDossierDiplome): TonBadge {
  return manque === 'ReleveNotes' ? 'neutre' : 'avertissement';
}

/** État affiché d'un dossier : complet, à compléter (pièce bloquante) ou presque complet (relevé seulement). */
export function etatDossier(diplome: Diplome): { ton: TonBadge; libelle: string } {
  if (diplome.manques.length === 0) return { ton: 'succes', libelle: 'Dossier complet' };
  const bloquants = diplome.manques.filter((m) => m !== 'ReleveNotes').length;
  return bloquants > 0
    ? { ton: 'avertissement', libelle: 'À compléter' }
    : { ton: 'neutre', libelle: 'Presque complet' };
}

/**
 * Type proposé pour la prochaine pièce : ce qui manque d'abord (diplôme, puis équivalence, puis relevé), sinon
 * « Autre ».
 */
export function prochainTypePiece(diplome: Diplome): TypePieceDiplome {
  if (diplome.manques.includes('PieceDiplome')) return 'Diplome';
  if (diplome.manques.includes('Equivalence')) return 'Equivalence';
  if (diplome.manques.includes('ReleveNotes')) return 'ReleveNotes';
  return 'Autre';
}

/** Vrai si le pays saisi désigne le Canada (aucune équivalence requise) ; même règle que l'API. */
export function estAuCanada(pays: string): boolean {
  const n = pays
    .trim()
    .normalize('NFD')
    .replace(/\p{Mn}/gu, '')
    .toLowerCase();
  return n === 'canada' || n === 'quebec' || n === 'qc';
}

/** Ligne de description d'un diplôme : « Collège de Bois-de-Boulogne · Canada · 2020 ». */
export function sousTitre(diplome: Diplome): string {
  return [diplome.etablissement, diplome.pays, diplome.anneeObtention ?? 'En cours ou année inconnue'].join(' · ');
}
