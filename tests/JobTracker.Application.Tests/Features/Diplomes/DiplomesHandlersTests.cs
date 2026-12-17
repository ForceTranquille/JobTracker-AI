using JobTracker.Application.Abstractions.Ia;
using JobTracker.Application.Common.Exceptions;
using JobTracker.Application.Features.Diplomes.AjouterPieceDiplome;
using JobTracker.Application.Features.Diplomes.EnregistrerDiplome;
using JobTracker.Application.Features.Diplomes.LireDocumentDiplome;
using JobTracker.Application.Features.Diplomes.ListerDiplomes;
using JobTracker.Application.Features.Diplomes.SupprimerDiplome;
using JobTracker.Application.Features.Diplomes.SupprimerPieceDiplome;
using JobTracker.Application.Tests.Fakes;
using JobTracker.Domain.Common;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;

namespace JobTracker.Application.Tests.Features.Diplomes;

public class DiplomesHandlersTests
{
    private static readonly byte[] Pdf = "%PDF-1.7\n"u8.ToArray();

    private readonly FakeDiplomeRepository _repository = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeServiceIa _ia = new();

    private Diplome Ajouter(string titre, string pays, int? annee, NiveauScolaire niveau, NiveauScolaire? equivalence = null)
    {
        var diplome = Diplome.Creer(titre, "Établissement " + titre, pays, annee, niveau, null, equivalence);
        _repository.Diplomes.Add(diplome);
        return diplome;
    }

    [Fact]
    public async Task Lister_trie_du_plus_recent_au_plus_ancien_et_donne_le_plus_haut_niveau_reconnu()
    {
        Ajouter("Bac marocain", "Maroc", 2004, NiveauScolaire.Secondaire, NiveauScolaire.Dec);
        Ajouter("AEC Analyste-programmeur", "Canada", 2020, NiveauScolaire.Aec);
        Ajouter("AEC IA", "Canada", null, NiveauScolaire.Aec);

        var dossier = await new ListerDiplomesQueryHandler(_repository).Handle(new ListerDiplomesQuery(), CancellationToken.None);

        Assert.Equal(["AEC IA", "AEC Analyste-programmeur", "Bac marocain"], dossier.Diplomes.Select(d => d.Titre));
        Assert.Equal(NiveauScolaire.Dec, dossier.NiveauLePlusEleve);
        Assert.Equal(3, dossier.DossiersIncomplets);
    }

    [Fact]
    public async Task Lister_sans_diplome_ne_donne_aucun_niveau()
    {
        var dossier = await new ListerDiplomesQueryHandler(_repository).Handle(new ListerDiplomesQuery(), CancellationToken.None);

        Assert.Empty(dossier.Diplomes);
        Assert.Null(dossier.NiveauLePlusEleve);
        Assert.Equal(0, dossier.DossiersIncomplets);
    }

    [Fact]
    public async Task Enregistrer_sans_identifiant_cree_le_diplome()
    {
        var handler = new EnregistrerDiplomeCommandHandler(_repository, _unitOfWork);

        var dto = await handler.Handle(
            new EnregistrerDiplomeCommand(null, "AEC", "Bdeb", "Canada", 2020, NiveauScolaire.Aec, "Informatique", null),
            CancellationToken.None);

        Assert.Single(_repository.Diplomes);
        Assert.Equal(NiveauScolaire.Aec, dto.NiveauReconnu);
        Assert.Equal([ManqueDossierDiplome.PieceDiplome, ManqueDossierDiplome.ReleveNotes], dto.Manques);
        Assert.Equal(1, _unitOfWork.NombreSauvegardes);
    }

    [Fact]
    public async Task Enregistrer_avec_identifiant_modifie_le_diplome()
    {
        var existant = Ajouter("Bac", "Maroc", 2004, NiveauScolaire.Secondaire);
        var handler = new EnregistrerDiplomeCommandHandler(_repository, _unitOfWork);

        var dto = await handler.Handle(
            new EnregistrerDiplomeCommand(existant.Id, "Bac technologique", "Lycée", "Maroc", 2004, NiveauScolaire.Secondaire, null, NiveauScolaire.Dec),
            CancellationToken.None);

        Assert.Single(_repository.Diplomes);
        Assert.Equal("Bac technologique", dto.Titre);
        Assert.Equal(NiveauScolaire.Dec, dto.NiveauReconnu);
    }

    [Fact]
    public async Task Enregistrer_un_diplome_inconnu_leve_introuvable()
    {
        var handler = new EnregistrerDiplomeCommandHandler(_repository, _unitOfWork);

        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(
            new EnregistrerDiplomeCommand(Guid.NewGuid(), "AEC", "Bdeb", "Canada", null, NiveauScolaire.Aec, null, null),
            CancellationToken.None));
    }

    [Fact]
    public void Le_validateur_refuse_une_fiche_vide()
    {
        var resultat = new EnregistrerDiplomeCommandValidator().Validate(
            new EnregistrerDiplomeCommand(null, "", "", "", 1800, (NiveauScolaire)99, null, null));

        Assert.Equal(5, resultat.Errors.Select(e => e.PropertyName).Distinct().Count());
    }

    [Fact]
    public async Task Ajouter_une_piece_la_retire_des_manques()
    {
        var diplome = Ajouter("AEC", "Canada", 2020, NiveauScolaire.Aec);
        var handler = new AjouterPieceDiplomeCommandHandler(_repository, _unitOfWork);

        var piece = await handler.Handle(
            new AjouterPieceDiplomeCommand(diplome.Id, TypePieceDiplome.Diplome, "AEC.pdf", Pdf),
            CancellationToken.None);
        var dossier = await new ListerDiplomesQueryHandler(_repository).Handle(new ListerDiplomesQuery(), CancellationToken.None);

        Assert.Equal("application/pdf", piece.TypeContenu);
        Assert.Equal([ManqueDossierDiplome.ReleveNotes], dossier.Diplomes[0].Manques);
    }

    [Fact]
    public async Task Ajouter_une_piece_a_un_diplome_inconnu_leve_introuvable()
    {
        var handler = new AjouterPieceDiplomeCommandHandler(_repository, _unitOfWork);

        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(
            new AjouterPieceDiplomeCommand(Guid.NewGuid(), TypePieceDiplome.Diplome, "AEC.pdf", Pdf),
            CancellationToken.None));
    }

    [Fact]
    public async Task Une_onzieme_piece_est_refusee()
    {
        var diplome = Ajouter("AEC", "Canada", 2020, NiveauScolaire.Aec);
        for (var i = 0; i < PieceDiplome.NombreMaxParDiplome; i++)
        {
            _repository.Pieces.Add(PieceDiplome.Creer(diplome.Id, TypePieceDiplome.Autre, $"p{i}.pdf", Pdf));
        }

        var handler = new AjouterPieceDiplomeCommandHandler(_repository, _unitOfWork);

        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(
            new AjouterPieceDiplomeCommand(diplome.Id, TypePieceDiplome.Diplome, "AEC.pdf", Pdf),
            CancellationToken.None));
        Assert.Equal(0, _unitOfWork.NombreSauvegardes);
    }

    [Fact]
    public async Task Supprimer_un_diplome_retire_aussi_ses_pieces()
    {
        var diplome = Ajouter("AEC", "Canada", 2020, NiveauScolaire.Aec);
        _repository.Pieces.Add(PieceDiplome.Creer(diplome.Id, TypePieceDiplome.Diplome, "AEC.pdf", Pdf));

        await new SupprimerDiplomeCommandHandler(_repository, _unitOfWork)
            .Handle(new SupprimerDiplomeCommand(diplome.Id), CancellationToken.None);

        Assert.Empty(_repository.Diplomes);
        Assert.Empty(_repository.Pieces);
    }

    [Fact]
    public async Task Supprimer_la_piece_d_un_autre_diplome_leve_introuvable()
    {
        var premier = Ajouter("AEC", "Canada", 2020, NiveauScolaire.Aec);
        var second = Ajouter("DEC", "Canada", 2010, NiveauScolaire.Dec);
        var piece = PieceDiplome.Creer(premier.Id, TypePieceDiplome.Diplome, "AEC.pdf", Pdf);
        _repository.Pieces.Add(piece);

        await Assert.ThrowsAsync<NotFoundException>(() => new SupprimerPieceDiplomeCommandHandler(_repository, _unitOfWork)
            .Handle(new SupprimerPieceDiplomeCommand(second.Id, piece.Id), CancellationToken.None));
        Assert.Single(_repository.Pieces);
    }

    [Fact]
    public async Task Lire_un_document_transmet_le_type_reel_et_nettoie_la_lecture()
    {
        _ia.DocumentLu = new DocumentDiplomeLu(
            TypePieceDiplome.Diplome, "  AEC Analyste-programmeur ", "Bdeb", "Canada", 1500, NiveauScolaire.Aec, null, null);
        var handler = new LireDocumentDiplomeCommandHandler(_ia, _repository);

        var lecture = await handler.Handle(new LireDocumentDiplomeCommand("photo.jpg", Pdf), CancellationToken.None);

        Assert.Equal("application/pdf", _ia.DernierTypeDocument);
        Assert.Equal("AEC Analyste-programmeur", lecture.Titre);
        Assert.Null(lecture.AnneeObtention);
        Assert.Null(lecture.DiplomeCorrespondantId);
    }

    [Fact]
    public async Task Lire_une_equivalence_la_rattache_au_diplome_etranger_correspondant()
    {
        var bac = Ajouter("Baccalauréat technologique", "Maroc", 2004, NiveauScolaire.Secondaire);
        Ajouter("AEC Analyste-programmeur", "Canada", 2020, NiveauScolaire.Aec);
        _ia.DocumentLu = new DocumentDiplomeLu(
            TypePieceDiplome.Equivalence, "baccalaureat technologique", null, "Maroc", 2004, null, null, NiveauScolaire.Dec);

        var lecture = await new LireDocumentDiplomeCommandHandler(_ia, _repository)
            .Handle(new LireDocumentDiplomeCommand("evaluation.pdf", Pdf), CancellationToken.None);

        Assert.Equal(bac.Id, lecture.DiplomeCorrespondantId);
        Assert.Equal(NiveauScolaire.Dec, lecture.NiveauEquivalence);
    }

    [Fact]
    public async Task Lire_un_fichier_qui_n_est_ni_un_pdf_ni_une_photo_est_refuse_sans_appeler_l_ia()
    {
        var handler = new LireDocumentDiplomeCommandHandler(_ia, _repository);

        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(
            new LireDocumentDiplomeCommand("diplome.pdf", "pas un pdf"u8.ToArray()),
            CancellationToken.None));
        Assert.Null(_ia.DernierTypeDocument);
    }

    [Fact]
    public async Task Lire_quand_l_ia_est_en_panne_propage_l_indisponibilite()
    {
        _ia.Echouer = true;
        var handler = new LireDocumentDiplomeCommandHandler(_ia, _repository);

        await Assert.ThrowsAsync<ServiceIaIndisponibleException>(() =>
            handler.Handle(new LireDocumentDiplomeCommand("d.pdf", Pdf), CancellationToken.None));
    }
}
