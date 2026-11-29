import {
  CLE_PARAMETRES,
  ecrireParametres,
  lireParametres,
  normaliserParametres,
  parametresParDefaut,
} from './parametres-tableau';

describe('paramètres du tableau (localStorage)', () => {
  it('valeurs par défaut : tous les champs, sans couloirs, Refusée et Abandonnée repliées', () => {
    const defaut = parametresParDefaut();
    expect(Object.values(defaut.champs).every(Boolean)).toBe(true);
    expect(defaut.couloirs).toBe(false);
    expect(defaut.colonnesRepliees).toEqual(['Refusee', 'Abandonnee']);
    expect(defaut.limites).toEqual({});
  });

  it('stockage absent, bloqué ou JSON corrompu : valeurs par défaut, sans exception', () => {
    expect(lireParametres(() => null)).toEqual(parametresParDefaut());
    expect(lireParametres(() => '{pas du json')).toEqual(parametresParDefaut());
    expect(
      lireParametres(() => {
        throw new Error('SecurityError');
      }),
    ).toEqual(parametresParDefaut());
    expect(() =>
      ecrireParametres(parametresParDefaut(), () => {
        throw new Error('QuotaExceededError');
      }),
    ).not.toThrow();
  });

  it('valide champ par champ : types, bornes des limites, statuts inconnus', () => {
    const p = normaliserParametres({
      champs: { score: false, numero: 'oui' },
      couloirs: true,
      limites: { Postulee: 5, Entrevue: 0, Offre: 2.5, Refusee: 3 },
      colonnesRepliees: ['Offre', 'Inconnu', 'Offre'],
      couloirsReplies: ['autres', 4],
    });
    expect(p.champs.score).toBe(false);
    expect(p.champs.numero).toBe(true);
    expect(p.couloirs).toBe(true);
    expect(p.limites).toEqual({ Postulee: 5 });
    expect(p.colonnesRepliees).toEqual(['Offre']);
    expect(p.couloirsReplies).toEqual(['autres']);
  });

  it('fait l’aller-retour écriture → lecture', () => {
    const memoire = new Map<string, string>();
    const p = { ...parametresParDefaut(), couloirs: true, limites: { Entrevue: 3 } };
    ecrireParametres(p, (cle, valeur) => memoire.set(cle, valeur));
    expect(memoire.has(CLE_PARAMETRES)).toBe(true);
    expect(lireParametres((cle) => memoire.get(cle) ?? null)).toEqual(p);
  });
});
