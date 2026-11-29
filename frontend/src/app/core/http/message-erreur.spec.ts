import { HttpErrorResponse } from '@angular/common/http';

import { messageErreur } from './message-erreur';

function erreur(status: number, error: unknown): HttpErrorResponse {
  return new HttpErrorResponse({ status, error });
}

describe('messageErreur', () => {
  it('liste les erreurs de validation d’une réponse 400', () => {
    const message = messageErreur(
      erreur(400, {
        title: 'Une ou plusieurs erreurs de validation sont survenues.',
        errors: { Nom: ["Le nom de l'entreprise est obligatoire."], Url: ['URL invalide.'] },
      }),
    );
    expect(message).toBe(
      "Une ou plusieurs erreurs de validation sont survenues.\n• Le nom de l'entreprise est obligatoire.\n• URL invalide.",
    );
  });

  it('préfixe les erreurs 503 par « Le service d’IA est indisponible »', () => {
    expect(messageErreur(erreur(503, { title: "Service d'IA indisponible", detail: 'Clé absente.' }))).toBe(
      "Le service d'IA est indisponible : Clé absente.",
    );
  });

  it('combine titre et détail d’une règle métier (422)', () => {
    expect(
      messageErreur(erreur(422, { title: 'Règle métier non respectée.', detail: 'Transition interdite.' })),
    ).toBe('Règle métier non respectée. Transition interdite.');
  });

  it('signale une API injoignable (statut 0)', () => {
    expect(messageErreur(erreur(0, null))).toContain("Impossible de joindre l'API");
  });
});
