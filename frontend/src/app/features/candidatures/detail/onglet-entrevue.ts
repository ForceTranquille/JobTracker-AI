import { ChangeDetectionStrategy, Component, computed, input, output, signal } from '@angular/core';

import { Bouton } from '../../../shared/ui/bouton';
import { EtatVide } from '../../../shared/ui/etat-vide';
import { Icone } from '../../../shared/ui/icone';
import { PreparationEntrevue, preparationEnTexte } from './preparation-entrevue';

/**
 * Préparation d'entrevue : l'entreprise et le poste en bref, les questions probables avec une réponse suggérée
 * (méthode STAR pour les questions d'expérience), puis les questions à poser.
 * Mode entraînement : les réponses restent fermées ; on répond à voix haute, puis on ouvre pour comparer.
 */
@Component({
  selector: 'app-onglet-entrevue',
  imports: [Bouton, EtatVide, Icone],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (preparation(); as p) {
      <div class="commandes">
        <button appBouton [variante]="entrainement() ? 'primaire' : 'secondaire'" icone="cible" type="button"
          [attr.aria-pressed]="entrainement()" (click)="entrainement.set(!entrainement())">
          Mode entraînement
        </button>
        <button appBouton [icone]="copiee() ? 'coche' : 'copier'" type="button" (click)="copier()">
          {{ copiee() ? 'Copiée' : 'Tout copier' }}
        </button>
      </div>
      @if (entrainement()) {
        <p class="indice" role="status">
          <app-icone nom="info" />Répondez à voix haute, puis ouvrez la réponse suggérée pour comparer.
        </p>
      }

      <section class="bloc" aria-labelledby="entrevue-entreprise">
        <h3 class="bloc__titre" id="entrevue-entreprise">L’entreprise et le poste</h3>
        <ul class="liste">
          @for (ligne of p.entreprise; track $index) {
            <li>{{ ligne }}</li>
          }
        </ul>
        <p class="sous-titre">À vérifier avant l’entrevue</p>
        <ul class="liste liste--secondaire">
          @for (ligne of p.aVerifier; track $index) {
            <li>{{ ligne }}</li>
          }
        </ul>
      </section>

      <section class="bloc" aria-labelledby="entrevue-questions">
        <h3 class="bloc__titre" id="entrevue-questions">Questions probables ({{ p.questions.length }})</h3>
        <ol class="questions">
          @for (q of p.questions; track $index; let i = $index) {
            <li class="question">
              <details [open]="!entrainement()">
                <summary>
                  <span class="question__numero chiffres" aria-hidden="true">{{ i + 1 }}</span>
                  <span class="question__texte">{{ q.question }}</span>
                  <span class="categorie">{{ q.categorie }}</span>
                </summary>
                <div class="reponse">
                  @if (q.star; as s) {
                    <dl class="star">
                      <dt>Situation</dt><dd>{{ s.situation }}</dd>
                      <dt>Tâche</dt><dd>{{ s.tache }}</dd>
                      <dt>Action</dt><dd>{{ s.action }}</dd>
                      <dt>Résultat</dt><dd>{{ s.resultat }}</dd>
                    </dl>
                  } @else {
                    <p>{{ q.reponse }}</p>
                  }
                  <p class="conseil"><app-icone nom="info" [taille]="14" />{{ q.conseil }}</p>
                </div>
              </details>
            </li>
          }
        </ol>
      </section>

      <section class="bloc" aria-labelledby="entrevue-poser">
        <h3 class="bloc__titre" id="entrevue-poser">Questions à poser à l’employeur</h3>
        <ul class="liste">
          @for (ligne of p.questionsAPoser; track $index) {
            <li>{{ ligne }}</li>
          }
        </ul>
      </section>

      <p class="indice">
        <app-icone nom="info" />Les passages entre crochets sont à remplacer par vos exemples réels. Rien n’est inventé :
        les réponses partent de votre profil, de votre CV et de l’offre.
      </p>
    } @else {
      <app-etat-vide icone="profil" titre="Préparation indisponible"
        message="Il faut l’offre de cette candidature et votre profil pour préparer l’entrevue." />
    }
  `,
  styles: `
    .commandes {
      display: flex;
      flex-wrap: wrap;
      gap: var(--espace-2);
      margin-bottom: var(--espace-4);
    }
    .bloc {
      margin-bottom: var(--espace-6);
    }
    .bloc__titre {
      margin-bottom: var(--espace-3);
      font-size: var(--texte-md);
    }
    .sous-titre {
      margin: var(--espace-3) 0 var(--espace-1-5);
      font-size: var(--texte-sm);
      font-weight: var(--graisse-demi);
      color: var(--couleur-texte-secondaire);
    }
    .liste {
      display: flex;
      flex-direction: column;
      gap: var(--espace-1-5);
      margin: 0;
      padding-left: var(--espace-5);
      font-size: var(--texte-md);
      line-height: var(--interligne);
    }
    .liste--secondaire {
      font-size: var(--texte-md);
      color: var(--couleur-texte-secondaire);
    }
    .questions {
      display: flex;
      flex-direction: column;
      gap: var(--espace-2);
      margin: 0;
      padding: 0;
      list-style: none;
    }
    .question details {
      border: 1px solid var(--couleur-bordure-discrete);
      border-radius: var(--rayon-lg);
      background: var(--couleur-surface);
      box-shadow: var(--ombre-xs);
    }
    summary {
      display: flex;
      align-items: flex-start;
      gap: var(--espace-3);
      padding: var(--espace-3) var(--espace-4);
      border-radius: var(--rayon-lg);
      cursor: pointer;
      list-style: none;
    }
    summary::-webkit-details-marker {
      display: none;
    }
    summary:focus-visible {
      outline: var(--focus-anneau);
      outline-offset: var(--focus-decalage);
    }
    .question__numero {
      flex: none;
      display: grid;
      place-items: center;
      width: 24px;
      height: 24px;
      border-radius: var(--rayon-plein);
      background: var(--couleur-accent-discret);
      color: var(--couleur-accent-texte);
      font-size: var(--texte-xs);
      font-weight: var(--graisse-demi);
    }
    .question__texte {
      flex: 1;
      font-size: var(--texte-md);
      font-weight: var(--graisse-demi);
      line-height: 24px;
    }
    .categorie {
      flex: none;
      padding: 2px var(--espace-2);
      border-radius: var(--rayon-plein);
      background: var(--couleur-surface-discrete);
      color: var(--couleur-texte-secondaire);
      font-size: var(--texte-xs);
      line-height: 20px;
    }
    .reponse {
      padding: 0 var(--espace-4) var(--espace-4) calc(var(--espace-4) + 24px + var(--espace-3));
      font-size: var(--texte-md);
      line-height: var(--interligne-lecture);
    }
    .star {
      display: grid;
      grid-template-columns: max-content 1fr;
      gap: var(--espace-1-5) var(--espace-3);
      margin: 0;
    }
    .star dt {
      font-weight: var(--graisse-demi);
      color: var(--couleur-accent-texte);
    }
    .star dd {
      margin: 0;
    }
    .conseil {
      display: flex;
      gap: var(--espace-1-5);
      margin-top: var(--espace-3);
      font-size: var(--texte-base);
      color: var(--couleur-texte-secondaire);
    }
    .conseil app-icone {
      margin-top: 2px;
    }
    .indice {
      display: flex;
      gap: var(--espace-1-5);
      margin-bottom: var(--espace-4);
      max-width: 72ch;
      font-size: var(--texte-sm);
      color: var(--couleur-texte-secondaire);
    }
    @media (max-width: 640px) {
      summary {
        flex-wrap: wrap;
      }
      .reponse {
        padding-left: var(--espace-4);
      }
      .star {
        grid-template-columns: 1fr;
      }
      .star dd {
        margin-bottom: var(--espace-2);
      }
    }
  `,
})
export class OngletEntrevue {
  /** Préparation calculée par le parent ; null tant que l'offre n'est pas chargée (état vide affiché). */
  readonly preparation = input<PreparationEntrevue | null>(null);
  /** Titre du poste, repris en tête du texte copié. */
  readonly poste = input<string | null>(null);
  /** Le presse-papiers a refusé la copie. */
  readonly echecCopie = output<void>();

  /** Mode entraînement : les réponses suggérées sont repliées pour qu'on s'exerce avant de les lire. */
  protected readonly entrainement = signal(false);
  /** Vrai deux secondes après une copie réussie. */
  protected readonly copiee = signal(false);
  /** Version texte de la préparation, celle qui part dans le presse-papiers. */
  private readonly texte = computed(() => {
    const p = this.preparation();
    return p ? preparationEnTexte(p, this.poste() ?? 'Entrevue') : '';
  });

  /** Copie toute la préparation, réponses comprises même en mode entraînement. */
  protected async copier(): Promise<void> {
    try {
      await navigator.clipboard.writeText(this.texte());
      this.copiee.set(true);
      setTimeout(() => this.copiee.set(false), 2000);
    } catch {
      this.echecCopie.emit();
    }
  }
}
