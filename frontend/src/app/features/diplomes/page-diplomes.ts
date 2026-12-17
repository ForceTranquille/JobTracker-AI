import { Dialog } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  computed,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, catchError, of } from 'rxjs';

import { messageErreur } from '../../core/http/message-erreur';
import { Diplome, DossierDiplomes, LectureDiplome, PieceDiplome } from '../../core/models/api.models';
import { TYPES_PIECE_DIPLOME, TypePieceDiplome } from '../../core/models/enums';
import { ServiceNotifications } from '../../core/notifications/service-notifications';
import { ServiceDiplomes } from '../../core/services/diplomes.service';
import {
  LIBELLES_MANQUE_DIPLOME,
  LIBELLES_NIVEAU_SCOLAIRE,
  LIBELLES_TYPE_PIECE,
} from '../../shared/libelles';
import { pluriel } from '../../shared/texte';
import { Badge } from '../../shared/ui/badge';
import { Bouton } from '../../shared/ui/bouton';
import { EntetePage } from '../../shared/ui/entete-page';
import { EtatVide } from '../../shared/ui/etat-vide';
import { Icone } from '../../shared/ui/icone';
import { ServiceConfirmation } from '../../shared/ui/service-confirmation';
import { Squelette } from '../../shared/ui/squelette';
import { telecharger } from '../candidatures/detail/export-cv';
import { DialogueDiplome, DonneesDialogueDiplome } from './dialogue-diplome';
import {
  TAILLE_MAX_LECTURE_IMAGE,
  TYPES_ACCEPTES,
  etatDossier,
  prochainTypePiece,
  sousTitre,
  tailleLisible,
  tonManque,
  verifierFichier,
} from './diplomes';

/** État du chargement de la liste. */
type Etat = 'chargement' | 'pret' | 'erreur';

/**
 * Diplômes du profil : on dépose un PDF ou une photo, l'IA prépare la fiche, on vérifie. Chaque diplôme montre
 * son niveau reconnu au Québec, ses pièces et ce qui manque à son dossier.
 */
@Component({
  selector: 'app-page-diplomes',
  imports: [Badge, Bouton, EntetePage, EtatVide, Icone, Squelette],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './page-diplomes.html',
  styleUrl: './page-diplomes.scss',
})
export class PageDiplomes {
  private readonly service = inject(ServiceDiplomes);
  private readonly dialogue = inject(Dialog);
  private readonly notifications = inject(ServiceNotifications);
  private readonly confirmation = inject(ServiceConfirmation);
  private readonly destroyRef = inject(DestroyRef);
  private readonly selecteurDepot = viewChild<ElementRef<HTMLInputElement>>('selecteurDepot');
  private readonly selecteurPiece = viewChild<ElementRef<HTMLInputElement>>('selecteurPiece');

  protected readonly typesAcceptes = TYPES_ACCEPTES;
  protected readonly typesPiece = TYPES_PIECE_DIPLOME;
  protected readonly libellesNiveau = LIBELLES_NIVEAU_SCOLAIRE;
  protected readonly libellesPiece = LIBELLES_TYPE_PIECE;
  protected readonly libellesManque = LIBELLES_MANQUE_DIPLOME;

  protected readonly etat = signal<Etat>('chargement');
  protected readonly dossier = signal<DossierDiplomes | null>(null);
  /** Lecture du document déposé en cours. */
  protected readonly lecture = signal(false);
  /** Un fichier est glissé au-dessus de la zone de dépôt. */
  protected readonly survol = signal(false);
  /** Message sous la zone de dépôt (format refusé, fichier trop gros). */
  protected readonly erreurDepot = signal<string | null>(null);
  /** Type choisi pour la prochaine pièce de chaque diplôme (id → type). */
  protected readonly typeChoisi = signal<Record<string, TypePieceDiplome>>({});
  /** Pièce en cours d'envoi, de téléchargement ou de suppression (id du diplôme ou de la pièce). */
  protected readonly occupe = signal<string | null>(null);
  /** Diplôme qui recevra le fichier choisi dans le sélecteur de pièce. */
  private diplomePourPiece: Diplome | null = null;

  protected readonly diplomes = computed(() => this.dossier()?.diplomes ?? []);

  /** Phrase de résumé sous les chiffres clés. */
  protected readonly resume = computed(() => {
    const d = this.dossier();
    if (!d || d.diplomes.length === 0) return '';
    return d.dossiersIncomplets === 0
      ? 'Tous vos dossiers sont complets : prêts à joindre à une candidature.'
      : `${pluriel(d.dossiersIncomplets, 'dossier')} à compléter.`;
  });

  constructor() {
    this.charger();
  }

  /** Charge la liste ; l'échec s'affiche dans la page avec « Réessayer ». */
  protected charger(): void {
    this.service
      .lister({ silencieux: true })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (dossier) => {
          this.dossier.set(dossier);
          this.etat.set('pret');
        },
        error: () => this.etat.set('erreur'),
      });
  }

  protected sousTitre(d: Diplome): string {
    return sousTitre(d);
  }

  protected etatDossier(d: Diplome) {
    return etatDossier(d);
  }

  protected tonManque = tonManque;

  protected taille(octets: number): string {
    return tailleLisible(octets);
  }

  protected typePour(d: Diplome): TypePieceDiplome {
    return this.typeChoisi()[d.id] ?? prochainTypePiece(d);
  }

  protected choisirType(d: Diplome, evenement: Event): void {
    const type = (evenement.target as HTMLSelectElement).value as TypePieceDiplome;
    this.typeChoisi.update((choix) => ({ ...choix, [d.id]: type }));
  }

  // --- Dépôt d'un document -------------------------------------------------------------------------------------

  protected ouvrirSelecteurDepot(): void {
    this.erreurDepot.set(null);
    this.selecteurDepot()?.nativeElement.click();
  }

  protected depotChoisi(evenement: Event): void {
    const champ = evenement.target as HTMLInputElement;
    const fichier = champ.files?.[0];
    champ.value = '';
    if (fichier) this.analyser(fichier);
  }

  protected glisserAuDessus(evenement: DragEvent): void {
    evenement.preventDefault();
    if (evenement.dataTransfer) evenement.dataTransfer.dropEffect = 'copy';
    this.survol.set(true);
  }

  protected glisserHors(evenement: DragEvent): void {
    // Ignore les sorties vers un élément enfant de la zone.
    const zone = evenement.currentTarget as HTMLElement;
    if (!zone.contains(evenement.relatedTarget as Node | null)) this.survol.set(false);
  }

  protected deposer(evenement: DragEvent): void {
    evenement.preventDefault();
    this.survol.set(false);
    const fichier = evenement.dataTransfer?.files?.[0];
    if (fichier) this.analyser(fichier);
  }

  /**
   * Vérifie le fichier, le fait lire par l'IA puis ouvre la fiche préremplie. Si l'IA ne répond pas, la fiche
   * s'ouvre quand même, vide, pour ne jamais bloquer l'ajout.
   */
  analyser(fichier: File): void {
    if (this.lecture()) return;
    const refus = verifierFichier(fichier);
    this.erreurDepot.set(refus);
    if (refus) return;

    // La lecture automatique refuse les images de plus de 5 Mo : la fiche s'ouvre à remplir, avec la raison.
    if (fichier.type.startsWith('image/') && fichier.size > TAILLE_MAX_LECTURE_IMAGE) {
      this.ouvrirFiche({
        diplomes: this.diplomes(),
        fichier,
        lecture: null,
        raisonSansLecture: 'La photo dépasse 5 Mo, la limite de la lecture automatique.',
      });
      return;
    }

    this.lecture.set(true);
    this.service
      .lire(fichier, { silencieux: true })
      .pipe(
        catchError((e: unknown): Observable<LectureDiplome | null | 'refuse'> => {
          // 422 : le contenu n'est pas un PDF ou une photo, inutile d'ouvrir la fiche.
          if (e instanceof HttpErrorResponse && (e.status === 422 || e.status === 400)) {
            this.erreurDepot.set(messageErreur(e));
            return of('refuse');
          }
          return of(null);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((lecture) => {
        this.lecture.set(false);
        if (lecture !== 'refuse') this.ouvrirFiche({ diplomes: this.diplomes(), fichier, lecture });
      });
  }

  // --- Fiches -------------------------------------------------------------------------------------------------

  protected ajouterManuellement(): void {
    this.ouvrirFiche({ diplomes: this.diplomes() });
  }

  protected modifier(diplome: Diplome): void {
    this.ouvrirFiche({ diplomes: this.diplomes(), diplome });
  }

  private ouvrirFiche(donnees: DonneesDialogueDiplome): void {
    this.dialogue
      .open<Diplome, DonneesDialogueDiplome>(DialogueDiplome, {
        data: donnees,
        ariaLabelledBy: 'titre-dialogue-diplome',
        panelClass: 'dialogue-panneau',
        backdropClass: 'dialogue-fond',
        width: '600px',
        autoFocus: donnees.fichier ? 'input[formcontrolname="typePiece"]:checked' : '#diplome-titre',
        restoreFocus: true,
      })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((diplome) => {
        if (!diplome) return;
        this.notifications.succes(
          donnees.diplome ? 'Diplôme enregistré.' : donnees.fichier ? 'Document enregistré.' : 'Diplôme ajouté.',
        );
        this.charger();
      });
  }

  protected supprimer(diplome: Diplome): void {
    const pieces = diplome.pieces.length;
    this.confirmation
      .confirmer({
        titre: `Supprimer « ${diplome.titre} » ?`,
        message:
          pieces > 0
            ? `Le diplôme et ${pieces === 1 ? 'sa pièce jointe' : `ses ${pieces} pièces jointes`} seront supprimés.`
            : 'Le diplôme sera retiré de votre profil.',
        libelleConfirmer: 'Supprimer',
        danger: true,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((ok) => {
        if (!ok) return;
        this.service
          .supprimer(diplome.id)
          .pipe(takeUntilDestroyed(this.destroyRef))
          .subscribe(() => {
            this.notifications.succes('Diplôme supprimé.');
            this.charger();
          });
      });
  }

  // --- Pièces -------------------------------------------------------------------------------------------------

  protected choisirPiece(diplome: Diplome): void {
    this.diplomePourPiece = diplome;
    this.selecteurPiece()?.nativeElement.click();
  }

  protected pieceChoisie(evenement: Event): void {
    const champ = evenement.target as HTMLInputElement;
    const fichier = champ.files?.[0];
    champ.value = '';
    const diplome = this.diplomePourPiece;
    this.diplomePourPiece = null;
    if (!fichier || !diplome) return;

    const refus = verifierFichier(fichier);
    if (refus) {
      this.notifications.erreur(refus);
      return;
    }

    const type = this.typePour(diplome);
    this.occupe.set(diplome.id);
    this.service
      .ajouterPiece(diplome.id, type, fichier, { silencieux: true })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.occupe.set(null);
          this.typeChoisi.update(({ [diplome.id]: _, ...reste }) => reste);
          this.notifications.succes(`Document ajouté au dossier : ${this.libellesPiece[type].toLowerCase()}.`);
          this.charger();
        },
        error: (e: unknown) => {
          this.occupe.set(null);
          this.notifications.erreur(e instanceof HttpErrorResponse ? messageErreur(e) : 'Le fichier n’a pas pu être envoyé.');
        },
      });
  }

  protected ouvrirPiece(diplome: Diplome, piece: PieceDiplome): void {
    if (this.occupe()) return;
    this.occupe.set(piece.id);
    this.service
      .telechargerPiece(diplome.id, piece.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (blob) => {
          this.occupe.set(null);
          telecharger(blob, piece.nomFichier);
        },
        error: () => this.occupe.set(null),
      });
  }

  protected supprimerPiece(diplome: Diplome, piece: PieceDiplome): void {
    this.confirmation
      .confirmer({
        titre: 'Retirer ce document ?',
        message: `« ${piece.nomFichier} » sera retiré du dossier « ${diplome.titre} ».`,
        libelleConfirmer: 'Retirer',
        danger: true,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((ok) => {
        if (!ok) return;
        this.service
          .supprimerPiece(diplome.id, piece.id)
          .pipe(takeUntilDestroyed(this.destroyRef))
          .subscribe(() => {
            this.notifications.succes('Document retiré.');
            this.charger();
          });
      });
  }
}
