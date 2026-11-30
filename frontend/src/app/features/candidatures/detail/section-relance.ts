import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, effect, input, output } from '@angular/core';
import {
  AbstractControl,
  FormControl,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';

import { DateIso } from '../../../core/models/api.models';
import { StatutCandidature } from '../../../core/models/enums';
import { dateIsoDans } from '../../../shared/dates';
import { Badge } from '../../../shared/ui/badge';
import { Bouton } from '../../../shared/ui/bouton';
import { Icone } from '../../../shared/ui/icone';

/** La relance doit être postérieure à aujourd'hui (règle du domaine). */
function dansLeFutur(controle: AbstractControl<string>): ValidationErrors | null {
  return controle.value && controle.value <= dateIsoDans(0) ? { passe: true } : null;
}

/** Relance : date (sélecteur natif, accessible), planifier / modifier / annuler. */
@Component({
  selector: 'app-section-relance',
  imports: [ReactiveFormsModule, DatePipe, Badge, Bouton, Icone],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="etat">
      @if (dateRelance(); as date) {
        <app-icone [nom]="relanceDue() ? 'relance' : 'calendrier'" [class.due]="relanceDue()" />
        <p>
          Relance prévue le <strong>{{ date | date: 'd MMMM y' }}</strong>
        </p>
        @if (relanceDue()) {
          <app-badge ton="avertissement">À faire</app-badge>
        }
      } @else {
        <app-icone nom="calendrier" />
        <p class="neutre">Aucune relance planifiée.</p>
      }
    </div>

    @if (raisonIndisponible(); as raison) {
      <p class="neutre">{{ raison }}</p>
    } @else {
      <div class="commandes">
        <div class="champ">
          <label class="champ__libelle" for="date-relance">{{
            dateRelance() ? 'Nouvelle date' : 'Date de relance'
          }}</label>
          <input
            id="date-relance"
            class="saisie"
            type="date"
            [min]="demain()"
            [formControl]="date"
            [attr.aria-invalid]="date.touched && date.invalid ? 'true' : null"
            [attr.aria-describedby]="
              date.touched && date.hasError('passe') ? 'date-relance-erreur' : null
            "
          />
        </div>
        <button
          appBouton
          variante="primaire"
          type="button"
          [disabled]="date.invalid || enCours()"
          [chargement]="enCours()"
          (click)="planifier()"
        >
          {{ dateRelance() ? 'Modifier' : 'Planifier' }}
        </button>
        @if (dateRelance()) {
          <button
            appBouton
            variante="fantome"
            type="button"
            [disabled]="enCours()"
            (click)="annuler.emit()"
          >
            Annuler la relance
          </button>
        }
      </div>
      @if (date.touched && date.hasError('passe')) {
        <p class="champ__erreur" id="date-relance-erreur">
          <app-icone nom="alerte" />Choisissez une date à partir de demain.
        </p>
      }
    }
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: var(--espace-3);
    }
    .etat {
      display: flex;
      align-items: center;
      gap: var(--espace-2);
    }
    .etat app-icone {
      color: var(--couleur-texte-secondaire);
    }
    .etat .due {
      color: var(--avertissement-plein);
    }
    .commandes {
      display: flex;
      flex-wrap: wrap;
      align-items: flex-end;
      gap: var(--espace-2);
    }
    .neutre {
      color: var(--couleur-texte-secondaire);
    }
  `,
})
export class SectionRelance {
  readonly dateRelance = input<DateIso | null>(null);
  readonly relanceDue = input(false);
  readonly statut = input.required<StatutCandidature>();
  readonly estTerminee = input(false);
  readonly enCours = input(false);
  readonly planifierLe = output<DateIso>();
  readonly annuler = output<void>();

  protected readonly demain = computed(() => dateIsoDans(1));
  protected readonly date = new FormControl('', {
    nonNullable: true,
    validators: [Validators.required, dansLeFutur],
  });

  protected readonly raisonIndisponible = computed(() => {
    if (this.estTerminee()) return 'Candidature terminée : aucune relance possible.';
    if (this.statut() === 'Brouillon')
      return 'Passez la candidature à « Postulée » pour planifier une relance.';
    return null;
  });

  constructor() {
    effect(() => {
      this.date.setValue(this.dateRelance() ?? '');
      this.date.markAsUntouched();
    });
  }

  protected planifier(): void {
    this.date.markAsTouched();
    if (this.date.valid) {
      this.planifierLe.emit(this.date.value);
    }
  }
}
