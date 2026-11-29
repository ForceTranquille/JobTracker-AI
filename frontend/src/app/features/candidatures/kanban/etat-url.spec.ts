import {
  filtresDepuisParams,
  paramsDepuisFiltres,
  paramsDepuisVue,
  vueDepuisParams,
} from './etat-url';
import { FILTRES_VIDES, FiltresTableau, filtresActifs } from './filtrer-cartes';

describe('état de la page dans l’adresse', () => {
  it('sans paramètre : vue Tableau, aucun filtre', () => {
    expect(vueDepuisParams({})).toBe('tableau');
    const filtres = filtresDepuisParams({});
    expect(filtres).toEqual(FILTRES_VIDES);
    expect(filtresActifs(filtres)).toBe(false);
  });

  it('lit la vue Liste et ignore une vue inconnue', () => {
    expect(vueDepuisParams({ vue: 'liste' })).toBe('liste');
    expect(vueDepuisParams({ vue: 'calendrier' })).toBe('tableau');
    expect(paramsDepuisVue('liste')).toEqual({ vue: 'liste' });
    expect(paramsDepuisVue('tableau')).toEqual({ vue: null });
  });

  it('fait l’aller-retour filtres → paramètres → filtres', () => {
    const filtres: FiltresTableau = {
      recherche: 'angular',
      scoreMinimum: 70,
      relanceDue: true,
      entreprises: ['e1', 'e2'],
      typesEmploi: ['Contrat'],
      modesTravail: ['Hybride', 'Teletravail'],
    };
    const params = paramsDepuisFiltres(filtres);
    expect(params).toEqual({
      q: 'angular',
      entreprise: 'e1,e2',
      score: '70',
      relance: '1',
      type: 'Contrat',
      mode: 'Hybride,Teletravail',
    });
    expect(filtresDepuisParams(params)).toEqual(filtres);
  });

  it('retire les paramètres des filtres vides (fusion avec l’adresse courante)', () => {
    expect(paramsDepuisFiltres(FILTRES_VIDES)).toEqual({
      q: null,
      entreprise: null,
      score: null,
      relance: null,
      type: null,
      mode: null,
    });
  });

  it('ignore les valeurs invalides, accepte les paramètres répétés et dédoublonne', () => {
    const filtres = filtresDepuisParams({
      score: 'abc',
      relance: 'oui',
      type: ['Contrat', 'Inconnu', 'Contrat'],
      mode: 'Hybride,,Mars',
      entreprise: ['e1', 'e1,e3'],
    });
    expect(filtres.scoreMinimum).toBeNull();
    expect(filtres.relanceDue).toBe(false);
    expect(filtres.typesEmploi).toEqual(['Contrat']);
    expect(filtres.modesTravail).toEqual(['Hybride']);
    expect(filtres.entreprises).toEqual(['e1', 'e3']);
    expect(filtresDepuisParams({ score: '150' }).scoreMinimum).toBeNull();
  });
});
