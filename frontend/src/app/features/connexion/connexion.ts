import { HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  inject,
  input,
  signal,
  Injector,
} from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';

import { focaliserPremiereErreur } from '../../shared/focus';
import { ServiceAuthentification } from '../../core/auth/service-authentification';
import { messageErreur } from '../../core/http/message-erreur';
import { Bouton } from '../../shared/ui/bouton';
import { Icone } from '../../shared/ui/icone';

/**
 * Connexion : carte centrée, erreurs en ligne annoncées (role="alert"), bouton afficher/masquer le mot de passe.
 * Aucun test cognitif (WCAG 3.3.8) ; le gestionnaire de mots de passe est permis (autocomplete).
 */
@Component({
  selector: 'app-page-connexion',
  imports: [ReactiveFormsModule, Bouton, Icone],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <main class="page" id="contenu">
      <div class="carte">
        <div class="marque">
          <svg viewBox="0 0 20 20" width="30" height="30" aria-hidden="true" focusable="false">
            <defs>
              <linearGradient id="degrade-embleme-connexion" x1="0" y1="0" x2="0" y2="1">
                <stop offset="0" stop-color="#2b9bff" />
                <stop offset="1" stop-color="#0066d6" />
              </linearGradient>
            </defs>
            <rect width="20" height="20" rx="5.5" fill="url(#degrade-embleme-connexion)" />
            <rect x="4.5" y="5" width="3" height="10" rx="1.2" fill="var(--couleur-sur-accent)" />
            <rect
              x="8.5"
              y="5"
              width="3"
              height="7"
              rx="1.2"
              fill="var(--couleur-sur-accent)"
              opacity="0.85"
            />
            <rect
              x="12.5"
              y="5"
              width="3"
              height="4.5"
              rx="1.2"
              fill="var(--couleur-sur-accent)"
              opacity="0.7"
            />
          </svg>
          <span class="mot">JobTracker</span>
        </div>
        <h1 class="titre">Connexion</h1>
        <p class="sous-titre">Retrouvez vos candidatures, vos scores et vos relances.</p>

        @if (erreurServeur(); as message) {
          <div class="alerte alerte--danger" role="alert" id="connexion-erreur">
            <app-icone nom="alerte" />
            <p>{{ message }}</p>
          </div>
        }

        <form [formGroup]="formulaire" (ngSubmit)="soumettre()" novalidate>
          <div class="champ">
            <label class="champ__libelle" for="connexion-utilisateur">Nom d’utilisateur</label>
            <input
              id="connexion-utilisateur"
              class="saisie"
              type="text"
              formControlName="nomUtilisateur"
              autocomplete="username"
              autocapitalize="none"
              spellcheck="false"
              aria-required="true"
              [attr.aria-invalid]="erreurChamp('nomUtilisateur') ? 'true' : null"
              [attr.aria-describedby]="
                erreurChamp('nomUtilisateur') ? 'connexion-utilisateur-erreur' : null
              "
            />
            @if (erreurChamp('nomUtilisateur')) {
              <p class="champ__erreur" id="connexion-utilisateur-erreur">
                <app-icone nom="alerte" />Saisissez votre nom d’utilisateur.
              </p>
            }
          </div>

          <div class="champ">
            <label class="champ__libelle" for="connexion-mdp">Mot de passe</label>
            <div class="mot-de-passe">
              <input
                id="connexion-mdp"
                class="saisie"
                [type]="visible() ? 'text' : 'password'"
                formControlName="motDePasse"
                autocomplete="current-password"
                aria-required="true"
                [attr.aria-invalid]="erreurChamp('motDePasse') ? 'true' : null"
                [attr.aria-describedby]="erreurChamp('motDePasse') ? 'connexion-mdp-erreur' : null"
              />
              <button
                type="button"
                class="bascule"
                aria-controls="connexion-mdp"
                [attr.aria-pressed]="visible()"
                [attr.aria-label]="
                  visible() ? 'Masquer le mot de passe' : 'Afficher le mot de passe'
                "
                (click)="visible.set(!visible())"
              >
                <app-icone [nom]="visible() ? 'masquer' : 'voir'" />
              </button>
            </div>
            @if (erreurChamp('motDePasse')) {
              <p class="champ__erreur" id="connexion-mdp-erreur">
                <app-icone nom="alerte" />Saisissez votre mot de passe.
              </p>
            }
          </div>

          <button
            appBouton
            variante="primaire"
            taille="lg"
            [bloc]="true"
            type="submit"
            [chargement]="enCours()"
            [disabled]="enCours()"
          >
            {{ enCours() ? 'Connexion…' : 'Se connecter' }}
          </button>
        </form>
      </div>
    </main>
  `,
  styles: `
    .page {
      min-height: 100vh;
      display: grid;
      place-items: center;
      padding: var(--espace-6) var(--espace-4);
      background: var(--couleur-fond);
    }
    .page:focus {
      outline: none;
    }
    .carte {
      width: min(400px, 100%);
      padding: var(--espace-8);
      border: 1px solid var(--couleur-bordure-discrete);
      border-radius: var(--rayon-lg);
      background: var(--couleur-surface);
      box-shadow: var(--ombre-md);
    }
    .marque {
      display: flex;
      align-items: center;
      gap: var(--espace-2);
      margin-bottom: var(--espace-8);
    }
    .mot {
      font-size: var(--texte-lg);
      font-weight: var(--graisse-demi);
      letter-spacing: var(--approche-grand-titre);
    }
    .titre {
      font-size: var(--texte-xl);
      letter-spacing: var(--approche-grand-titre);
    }
    .sous-titre {
      margin-top: var(--espace-1);
      color: var(--couleur-texte-secondaire);
    }
    .alerte {
      margin-top: var(--espace-5);
    }
    form {
      display: flex;
      flex-direction: column;
      gap: var(--espace-4);
      margin-top: var(--espace-6);
    }
    form button[type='submit'] {
      margin-top: var(--espace-2);
    }
    .mot-de-passe {
      position: relative;
    }
    .mot-de-passe .saisie {
      padding-right: 44px;
    }
    .bascule {
      position: absolute;
      top: 50%;
      right: 4px;
      transform: translateY(-50%);
      display: grid;
      place-items: center;
      width: 32px;
      height: 28px;
      border: 0;
      border-radius: var(--rayon-sm);
      background: none;
      color: var(--couleur-texte-secondaire);
    }
    .bascule:hover {
      background: var(--couleur-surface-survol);
      color: var(--couleur-texte);
    }
    @media (max-width: 480px) {
      .carte {
        padding: var(--espace-6) var(--espace-5);
      }
    }
  `,
})
export class PageConnexion {
  private readonly auth = inject(ServiceAuthentification);
  private readonly router = inject(Router);
  private readonly hote = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injecteur = inject(Injector);

  /** URL demandée avant la redirection vers la connexion (paramètre ?retour=). */
  readonly retour = input<string>();

  /** Connexion en cours : le bouton affiche son indicateur et ne peut pas être recliqué. */
  protected readonly enCours = signal(false);
  /** Le formulaire a été soumis : les champs vides sont signalés même s'ils n'ont pas été visités. */
  protected readonly soumis = signal(false);
  /** Mot de passe affiché en clair (bouton afficher/masquer). */
  protected readonly visible = signal(false);
  /** Refus ou panne renvoyés par l'API, affichés au-dessus du formulaire. */
  protected readonly erreurServeur = signal<string | null>(null);
  /** Identifiants ; seule la présence est vérifiée ici, l'API juge du reste. */
  protected readonly formulaire = inject(NonNullableFormBuilder).group({
    nomUtilisateur: ['', Validators.required],
    motDePasse: ['', Validators.required],
  });

  /** Vrai si le champ est vide et que son erreur doit s'afficher. */
  protected erreurChamp(nom: 'nomUtilisateur' | 'motDePasse'): boolean {
    const c = this.formulaire.controls[nom];
    return c.invalid && (c.touched || this.soumis());
  }

  /**
   * Connecte l'utilisateur puis le renvoie à la page demandée. Un 401 donne un message clair sans préciser
   * lequel des deux champs est faux.
   */
  protected soumettre(): void {
    this.soumis.set(true);
    if (this.formulaire.invalid) {
      this.formulaire.markAllAsTouched();
      focaliserPremiereErreur(this.hote, this.injecteur);
      return;
    }
    const { nomUtilisateur, motDePasse } = this.formulaire.getRawValue();
    this.enCours.set(true);
    this.erreurServeur.set(null);
    this.auth.connexion(nomUtilisateur, motDePasse).subscribe({
      next: () => {
        const cible = this.retour();
        void this.router.navigateByUrl(
          // Seul un chemin interne est suivi : « //site.com » ou une URL complète ouvriraient une redirection.
          cible && cible.startsWith('/') && !cible.startsWith('//') ? cible : '/tableau-de-bord',
        );
      },
      error: (erreur: unknown) => {
        this.enCours.set(false);
        this.erreurServeur.set(
          erreur instanceof HttpErrorResponse && erreur.status === 401
            ? 'Nom d’utilisateur ou mot de passe incorrect. Vérifiez-les, puis réessayez.'
            : erreur instanceof HttpErrorResponse
              ? messageErreur(erreur)
              : 'Connexion impossible pour le moment.',
        );
      },
    });
  }
}
