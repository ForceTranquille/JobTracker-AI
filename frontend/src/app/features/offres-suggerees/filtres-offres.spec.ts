import { analyserVilles, libellePays } from '../veilles/pays';
import { offreSuggereeTest } from './donnees-test';
import {
  FILTRES_VIDES,
  MODE_NON_PRECISE,
  competencesDisponibles,
  filtrerOffres,
  memeEmployeur,
  nombreFiltresActifs,
  offreDemande,
} from './offres-suggerees';

const competence = (nom: string) => ({ nom, importance: 'Obligatoire' as const, anneesMinimum: null });

describe('Offres suggérées : filtres', () => {
  const csharp = offreSuggereeTest('cs', {
    titre: 'Développeur C# back-end',
    competences: [competence('C#'), competence('SQL Server')],
    modeTravail: 'Hybride',
    pays: 'ca',
    nomVeille: 'C# back-end',
  });
  const java = offreSuggereeTest('java', {
    titre: 'Développeur Java',
    extrait: 'Spring Boot, JavaScript apprécié.',
    competences: [],
    modeTravail: 'Teletravail',
    pays: 'ma',
    nomVeille: 'Maroc',
    entrepriseSuivie: true,
  });
  const python = offreSuggereeTest('py', { titre: 'Analyste Python', extrait: '', competences: [], modeTravail: null });
  const toutes = [csharp, java, python];

  it('filtre par compétence, dans les compétences extraites ou comme mot entier du texte', () => {
    expect(filtrerOffres(toutes, { ...FILTRES_VIDES, competence: 'c#' }).map((o) => o.id)).toEqual(['cs']);
    expect(filtrerOffres(toutes, { ...FILTRES_VIDES, competence: 'Java' }).map((o) => o.id)).toEqual(['java']);
    expect(offreDemande(java, 'JavaScript')).toBe(true);
    expect(offreDemande(csharp, 'C++')).toBe(false);
  });

  it('filtre par mode de travail, y compris « non précisé »', () => {
    expect(filtrerOffres(toutes, { ...FILTRES_VIDES, mode: 'Hybride' }).map((o) => o.id)).toEqual(['cs']);
    expect(filtrerOffres(toutes, { ...FILTRES_VIDES, mode: MODE_NON_PRECISE }).map((o) => o.id)).toEqual(['py']);
  });

  it('filtre par pays (Canada par défaut), veille et entreprises suivies', () => {
    expect(filtrerOffres(toutes, { ...FILTRES_VIDES, pays: 'ca' }).map((o) => o.id)).toEqual(['cs', 'py']);
    expect(filtrerOffres(toutes, { ...FILTRES_VIDES, veille: 'Maroc' }).map((o) => o.id)).toEqual(['java']);
    expect(filtrerOffres(toutes, { ...FILTRES_VIDES, suiviesSeulement: true }).map((o) => o.id)).toEqual(['java']);
  });

  it('compte les filtres actifs', () => {
    expect(nombreFiltresActifs(FILTRES_VIDES)).toBe(0);
    expect(nombreFiltresActifs({ ...FILTRES_VIDES, scoreMin: 70, mode: 'Hybride', suiviesSeulement: true })).toBe(3);
  });

  it('propose les compétences des offres puis les compétences courantes, sans doublon', () => {
    const liste = competencesDisponibles([csharp, offreSuggereeTest('x', { competences: [competence('c#')] })]);
    expect(liste[0]).toBe('C#');
    expect(liste.filter((c) => c.toLowerCase() === 'c#')).toHaveLength(1);
    expect(liste).toContain('Python');
  });

  it('reconnaît le même employeur malgré la forme juridique et les accents', () => {
    expect(memeEmployeur('CGI inc.', 'cgi')).toBe(true);
    expect(memeEmployeur('Hydro-Québec', 'HYDRO QUEBEC')).toBe(true);
    expect(memeEmployeur('CGI', 'CGIS Logistique')).toBe(false);
  });

  it('lit les villes saisies et nomme les pays', () => {
    expect(analyserVilles('Montréal, laval ; Laval,, Terrebonne')).toEqual(['Montréal', 'laval', 'Terrebonne']);
    expect(libellePays('ma')).toBe('Maroc');
    expect(libellePays(null)).toBe('Canada');
  });
});
