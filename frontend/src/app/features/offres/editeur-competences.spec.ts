import { ComponentFixture, TestBed } from '@angular/core/testing';

import { CompetenceRequise } from '../../core/models/api.models';
import { EditeurCompetences } from './editeur-competences';

describe('EditeurCompetences', () => {
  let fixture: ComponentFixture<EditeurCompetences>;
  let racine: HTMLElement;
  let emis: CompetenceRequise[] | null;

  async function demarrer(competences: CompetenceRequise[]): Promise<void> {
    TestBed.configureTestingModule({ imports: [EditeurCompetences] });
    fixture = TestBed.createComponent(EditeurCompetences);
    fixture.componentRef.setInput('competences', competences);
    emis = null;
    fixture.componentInstance.enregistre.subscribe((liste) => (emis = liste));
    racine = fixture.nativeElement;
    await fixture.whenStable();
  }

  const saisir = (selecteur: string, valeur: string) => {
    const champ = racine.querySelector<HTMLInputElement>(selecteur)!;
    champ.value = valeur;
    champ.dispatchEvent(new Event('input'));
  };
  const enregistrer = async () => {
    racine.querySelector<HTMLFormElement>('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();
  };

  it('modifie, retire et ajoute des compétences puis émet la liste nettoyée', async () => {
    await demarrer([
      { nom: 'C#', importance: 'Obligatoire', anneesMinimum: 3 },
      { nom: 'Cobol', importance: 'Souhaitee', anneesMinimum: null },
    ]);

    saisir('#comp-ans-0', '');
    [...racine.querySelectorAll<HTMLButtonElement>('button')]
      .find((b) => b.getAttribute('aria-label') === 'Retirer Cobol')!
      .click();
    [...racine.querySelectorAll<HTMLButtonElement>('button')]
      .find((b) => b.textContent?.includes('Ajouter une compétence'))!
      .click();
    await fixture.whenStable();
    saisir('#comp-nom-2', '  Angular ');
    saisir('#comp-ans-2', '2');
    await enregistrer();

    expect(emis).toEqual([
      { nom: 'C#', importance: 'Obligatoire', anneesMinimum: null },
      { nom: 'Angular', importance: 'Obligatoire', anneesMinimum: 2 },
    ]);
  });

  it('refuse un doublon (casse et accents ignorés) sans rien émettre', async () => {
    await demarrer([{ nom: 'Résilience', importance: 'Obligatoire', anneesMinimum: null }]);
    [...racine.querySelectorAll<HTMLButtonElement>('button')]
      .find((b) => b.textContent?.includes('Ajouter une compétence'))!
      .click();
    await fixture.whenStable();
    saisir('#comp-nom-1', 'resilience');
    await enregistrer();

    expect(emis).toBeNull();
    expect(racine.textContent).toContain('apparaît deux fois');
  });

  it('refuse des années hors limites', async () => {
    await demarrer([{ nom: 'C#', importance: 'Obligatoire', anneesMinimum: null }]);
    saisir('#comp-ans-0', '75');
    await enregistrer();

    expect(emis).toBeNull();
    expect(racine.textContent).toContain('entre 0 et 60');
  });
});
