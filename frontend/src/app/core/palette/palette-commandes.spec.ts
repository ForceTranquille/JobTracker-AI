import { DialogRef } from '@angular/cdk/dialog';
import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';

import { Commande, filtrerCommandes } from './commandes';
import { PaletteCommandes } from './palette-commandes';
import { ServiceCommandes } from './service-commandes';

function commande(
  id: string,
  libelle: string,
  groupe: Commande['groupe'],
  executer = vi.fn(),
  detail?: string,
): Commande {
  return { id, libelle, groupe, icone: 'recherche', executer, detail };
}

describe('filtrerCommandes', () => {
  const commandes = [
    commande('n', 'Nouvelle candidature', 'Actions'),
    commande('a', 'Offres', 'Aller à'),
    commande('c1', 'Développeur .NET', 'Candidatures', vi.fn(), 'Desjardins'),
    commande('o1', 'Analyste', 'Offres', vi.fn(), 'Hydro-Québec'),
  ];

  it('sans requête : actions et navigation seulement', () => {
    expect(filtrerCommandes(commandes, '').map((g) => g.groupe)).toEqual(['Actions', 'Aller à']);
  });

  it('cherche dans le libellé et le détail (entreprise), accents ignorés', () => {
    const groupes = filtrerCommandes(commandes, 'hydro quebec');
    expect(groupes).toHaveLength(1);
    expect(groupes[0].commandes[0].id).toBe('o1');
    expect(filtrerCommandes(commandes, 'desjardins')[0].commandes[0].id).toBe('c1');
  });
});

describe('PaletteCommandes (clavier, motif combobox)', () => {
  const fermer = vi.fn();
  const allerOffres = vi.fn();
  const ouvrirCandidature = vi.fn();

  async function creer() {
    fermer.mockReset();
    TestBed.configureTestingModule({
      imports: [PaletteCommandes],
      providers: [
        { provide: DialogRef, useValue: { close: fermer } },
        {
          provide: ServiceCommandes,
          useValue: {
            commandesFixes: () => [
              commande('nouvelle', 'Nouvelle candidature', 'Actions'),
              commande('aller-offres', 'Offres', 'Aller à', allerOffres),
            ],
            chargerRecherche: () =>
              of([
                commande(
                  'candidature-c1',
                  'Développeur .NET',
                  'Candidatures',
                  ouvrirCandidature,
                  'Desjardins',
                ),
              ]),
          },
        },
      ],
    });
    const fixture = TestBed.createComponent(PaletteCommandes);
    await fixture.whenStable();
    const champ: HTMLInputElement = fixture.nativeElement.querySelector('[role="combobox"]');
    const touche = async (key: string) => {
      champ.dispatchEvent(new KeyboardEvent('keydown', { key, bubbles: true, cancelable: true }));
      await fixture.whenStable();
    };
    const saisir = async (texte: string) => {
      champ.value = texte;
      champ.dispatchEvent(new Event('input'));
      await fixture.whenStable();
    };
    return { fixture, champ, touche, saisir };
  }

  it('désigne la première option par aria-activedescendant et parcourt la liste en boucle', async () => {
    const { champ, touche } = await creer();
    expect(champ.getAttribute('aria-activedescendant')).toBe('palette-nouvelle');
    await touche('ArrowDown');
    expect(champ.getAttribute('aria-activedescendant')).toBe('palette-aller-offres');
    await touche('ArrowDown');
    expect(champ.getAttribute('aria-activedescendant')).toBe('palette-nouvelle');
    await touche('ArrowUp');
    expect(champ.getAttribute('aria-activedescendant')).toBe('palette-aller-offres');
  });

  it('marque l’option active avec aria-selected', async () => {
    const { fixture, touche } = await creer();
    await touche('ArrowDown');
    const selectionnees = fixture.nativeElement.querySelectorAll(
      '[role="option"][aria-selected="true"]',
    );
    expect(selectionnees).toHaveLength(1);
    expect(selectionnees[0].id).toBe('palette-aller-offres');
  });

  it('Entrée ferme la palette puis exécute la commande active', async () => {
    const { touche } = await creer();
    await touche('ArrowDown');
    await touche('Enter');
    expect(fermer).toHaveBeenCalledWith('aller-offres');
    expect(allerOffres).toHaveBeenCalled();
  });

  it('filtre les candidatures à la saisie et annonce le nombre de résultats', async () => {
    const { fixture, champ, saisir, touche } = await creer();
    await saisir('desjardins');
    expect(champ.getAttribute('aria-activedescendant')).toBe('palette-candidature-c1');
    expect(fixture.nativeElement.querySelector('[aria-live]').textContent).toContain('1 résultat');
    await touche('Enter');
    expect(ouvrirCandidature).toHaveBeenCalled();
  });

  it('Échap ferme la palette', async () => {
    const { touche } = await creer();
    await touche('Escape');
    expect(fermer).toHaveBeenCalled();
  });
});
