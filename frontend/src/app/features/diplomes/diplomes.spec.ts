import { Diplome } from '../../core/models/api.models';
import { estAuCanada, etatDossier, prochainTypePiece, sousTitre, tailleLisible, verifierFichier } from './diplomes';

const AEC: Diplome = {
  id: 'd1',
  titre: 'AEC Analyste-programmeur',
  etablissement: 'Collège de Bois-de-Boulogne',
  pays: 'Canada',
  anneeObtention: 2020,
  niveau: 'Aec',
  domaine: 'Informatique',
  niveauEquivalence: null,
  estObtenuAuCanada: true,
  niveauReconnu: 'Aec',
  pieces: [],
  manques: ['PieceDiplome', 'ReleveNotes'],
};

const fichier = (nom: string, type: string, taille = 1000) => new File([new Uint8Array(taille)], nom, { type });

describe('diplomes', () => {
  it('accepte un PDF et une photo, refuse Word et HEIC avec un message clair', () => {
    expect(verifierFichier(fichier('AEC.pdf', 'application/pdf'))).toBeNull();
    expect(verifierFichier(fichier('IMG_0042.JPG', 'image/jpeg'))).toBeNull();
    expect(verifierFichier(fichier('diplome.docx', 'application/vnd.openxmlformats-officedocument.wordprocessingml.document'))).toContain('PDF ou une photo');
    expect(verifierFichier(fichier('IMG_0042.HEIC', 'image/heic'))).toContain('HEIC');
  });

  it('refuse un fichier vide ou de plus de 10 Mo', () => {
    expect(verifierFichier(fichier('vide.pdf', 'application/pdf', 0))).toContain('vide');
    expect(verifierFichier(fichier('gros.pdf', 'application/pdf', 10 * 1024 * 1024 + 1))).toContain('10 Mo');
  });

  it('reconnaît le Canada comme l’API, accents et casse ignorés', () => {
    expect(estAuCanada(' Québec ')).toBe(true);
    expect(estAuCanada('CANADA')).toBe(true);
    expect(estAuCanada('qc')).toBe(true);
    expect(estAuCanada('Maroc')).toBe(false);
  });

  it('distingue un dossier complet, à compléter ou presque complet', () => {
    expect(etatDossier({ ...AEC, manques: [] })).toEqual({ ton: 'succes', libelle: 'Dossier complet' });
    expect(etatDossier(AEC).libelle).toBe('À compléter');
    expect(etatDossier({ ...AEC, manques: ['ReleveNotes'] }).libelle).toBe('Presque complet');
  });

  it('propose d’abord la pièce qui manque', () => {
    expect(prochainTypePiece(AEC)).toBe('Diplome');
    expect(prochainTypePiece({ ...AEC, manques: ['Equivalence', 'ReleveNotes'] })).toBe('Equivalence');
    expect(prochainTypePiece({ ...AEC, manques: ['ReleveNotes'] })).toBe('ReleveNotes');
    expect(prochainTypePiece({ ...AEC, manques: [] })).toBe('Autre');
  });

  it('formate la taille et la ligne de description', () => {
    expect(tailleLisible(200)).toBe('1 Ko');
    expect(tailleLisible(2.5 * 1024 * 1024)).toMatch(/^2,5\s?Mo$/);
    expect(sousTitre(AEC)).toBe('Collège de Bois-de-Boulogne · Canada · 2020');
    expect(sousTitre({ ...AEC, anneeObtention: null })).toContain('année inconnue');
  });
});
