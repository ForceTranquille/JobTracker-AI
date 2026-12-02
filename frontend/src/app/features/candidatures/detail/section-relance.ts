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
  /** Date de relance enregistrée, ou null si aucune n'est planifiée. */
  readonly dateRelance = input<DateIso | null>(null);
  /** Calculé par le serveur : la date est atteinte. Affiche le badge « À faire ». */
  readonly relanceDue = input(false);
  /** Statut actuel : on ne relance pas un brouillon, la candidature n'est pas encore envoyée. */
  readonly statut = input.required<StatutCandidature>();
  /** Candidature acceptée, refusée ou abandonnée : plus de relance possible. */
  readonly estTerminee = input(false);
  /** Requête en cours chez le parent : les boutons sont désactivés pour éviter un double envoi. */
  readonly enCours = input(false);
  /** Date choisie, déjà validée (au moins demain). */
  readonly planifierLe = output<DateIso>();
  /** Demande de retirer la relance planifiée. */
  readonly annuler = output<void>();

  /**
   * Borne min du sélecteur de date, calculée une seule fois (aucune dépendance). Si la page reste ouverte
   * après minuit, le validateur dansLeFutur, qui relit la date du jour, applique quand même la règle.
   */
  protected readonly demain = computed(() => dateIsoDans(1));
  /** Date saisie. Le validateur couvre aussi la saisie au clavier, que l'attribut min ne bloque pas. */
  protected readonly date = new FormControl('', {
    nonNullable: true,
    validators: [Validators.required, dansLeFutur],
  });

  /** Pourquoi la relance ne peut pas être planifiée, ou null si elle le peut. Le message remplace les commandes. */
  protected readonly raisonIndisponible = computed(() => {
    if (this.estTerminee()) return 'Candidature terminée : aucune relance possible.';
    if (this.statut() === 'Brouillon')
      return 'Passez la candidature à « Postulée » pour planifier une relance.';
    return null;
  });

  /** Recale le champ sur la date enregistrée à chaque changement venu du serveur, sans afficher d'erreur. */
  constructor() {
    effect(() => {
      this.date.setValue(this.dateRelance() ?? '');
      this.date.markAsUntouched();
    });
  }

  /** Marque le champ comme touché pour montrer l'erreur éventuelle, puis émet la date si elle est valide. */
  protected planifier(): void {
    this.date.markAsTouched();
    if (this.date.valid) {
      this.planifierLe.emit(this.date.value);
    }
  }
}
