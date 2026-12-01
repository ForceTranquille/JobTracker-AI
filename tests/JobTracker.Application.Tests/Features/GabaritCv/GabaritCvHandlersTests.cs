using System.IO.Compression;
using System.Text;
using JobTracker.Application.Features.GabaritCv.DefinirGabaritCv;
using JobTracker.Application.Features.GabaritCv.ObtenirFichierGabaritCv;
using JobTracker.Application.Features.GabaritCv.ObtenirGabaritCv;
using JobTracker.Application.Features.GabaritCv.SupprimerGabaritCv;
using JobTracker.Application.Tests.Fakes;
using JobTracker.Domain.Common;
using Gabarit = JobTracker.Domain.Entities.GabaritCv;

namespace JobTracker.Application.Tests.Features.GabaritCv;

public class GabaritCvHandlersTests
{
    private readonly FakeGabaritCvRepository _repository = new();
    private readonly FakeUnitOfWork _unitOfWork = new();

    private static byte[] Docx(string texte)
    {
        using var flux = new MemoryStream();
        using (var archive = new ZipArchive(flux, ZipArchiveMode.Create, leaveOpen: true))
        {
            using var ecriture = new StreamWriter(archive.CreateEntry("word/document.xml").Open(), Encoding.UTF8);
            ecriture.Write($"<w:document>{texte}</w:document>");
        }

        return flux.ToArray();
    }

    [Fact]
    public async Task Definir_cree_le_gabarit_quand_il_n_existe_pas()
    {
        var handler = new DefinirGabaritCvCommandHandler(_repository, _unitOfWork);
        var contenu = Docx("{nom}");

        var dto = await handler.Handle(new DefinirGabaritCvCommand("CV Rabi.docx", contenu), CancellationToken.None);

        Assert.NotNull(_repository.Gabarit);
        Assert.Equal("CV Rabi.docx", dto.NomFichier);
        Assert.Equal(contenu.Length, dto.TailleOctets);
        Assert.Equal(1, _unitOfWork.NombreSauvegardes);
    }

    [Fact]
    public async Task Definir_remplace_le_gabarit_existant_sans_en_creer_un_second()
    {
        var existant = Gabarit.Creer("Ancien.docx", Docx("ancien"));
        _repository.Gabarit = existant;
        var handler = new DefinirGabaritCvCommandHandler(_repository, _unitOfWork);

        var dto = await handler.Handle(new DefinirGabaritCvCommand("Nouveau.docx", Docx("nouveau")), CancellationToken.None);

        Assert.Same(existant, _repository.Gabarit);
        Assert.Equal("Nouveau.docx", existant.NomFichier);
        Assert.Equal("Nouveau.docx", dto.NomFichier);
        Assert.Equal(existant.UpdatedAtUtc, dto.ModifieLeUtc);
    }

    [Fact]
    public async Task Definir_avec_un_fichier_invalide_ne_sauvegarde_rien()
    {
        var handler = new DefinirGabaritCvCommandHandler(_repository, _unitOfWork);

        await Assert.ThrowsAsync<DomainException>(
            () => handler.Handle(new DefinirGabaritCvCommand("CV.docx", [1, 2, 3]), CancellationToken.None));

        Assert.Null(_repository.Gabarit);
        Assert.Equal(0, _unitOfWork.NombreSauvegardes);
    }

    [Theory]
    [InlineData("CV.pdf")]
    [InlineData("")]
    public void Le_validateur_refuse_un_nom_qui_n_est_pas_un_docx(string nom)
    {
        var resultat = new DefinirGabaritCvCommandValidator().Validate(new DefinirGabaritCvCommand(nom, Docx("x")));

        Assert.Contains(resultat.Errors, e => e.PropertyName == nameof(DefinirGabaritCvCommand.NomFichier));
    }

    [Fact]
    public void Le_validateur_refuse_un_fichier_vide_ou_trop_gros()
    {
        var validateur = new DefinirGabaritCvCommandValidator();

        Assert.False(validateur.Validate(new DefinirGabaritCvCommand("CV.docx", [])).IsValid);
        Assert.False(validateur.Validate(new DefinirGabaritCvCommand("CV.docx", new byte[Gabarit.TailleMaxOctets + 1])).IsValid);
        Assert.True(validateur.Validate(new DefinirGabaritCvCommand("CV.docx", Docx("x"))).IsValid);
    }

    [Fact]
    public async Task Obtenir_retourne_null_sans_gabarit_puis_ses_informations()
    {
        var handler = new ObtenirGabaritCvQueryHandler(_repository);

        Assert.Null(await handler.Handle(new ObtenirGabaritCvQuery(), CancellationToken.None));

        _repository.Gabarit = Gabarit.Creer("CV.docx", Docx("x"));
        var dto = await handler.Handle(new ObtenirGabaritCvQuery(), CancellationToken.None);

        Assert.NotNull(dto);
        Assert.Equal("CV.docx", dto.NomFichier);
    }

    [Fact]
    public async Task Obtenir_le_fichier_retourne_le_contenu()
    {
        var contenu = Docx("x");
        _repository.Gabarit = Gabarit.Creer("CV.docx", contenu);

        var fichier = await new ObtenirFichierGabaritCvQueryHandler(_repository)
            .Handle(new ObtenirFichierGabaritCvQuery(), CancellationToken.None);

        Assert.NotNull(fichier);
        Assert.Equal(contenu, fichier.Contenu);
    }

    [Fact]
    public async Task Supprimer_retire_le_gabarit_et_ne_fait_rien_s_il_est_absent()
    {
        var handler = new SupprimerGabaritCvCommandHandler(_repository, _unitOfWork);

        await handler.Handle(new SupprimerGabaritCvCommand(), CancellationToken.None);
        Assert.Equal(0, _unitOfWork.NombreSauvegardes);

        _repository.Gabarit = Gabarit.Creer("CV.docx", Docx("x"));
        await handler.Handle(new SupprimerGabaritCvCommand(), CancellationToken.None);

        Assert.Null(_repository.Gabarit);
        Assert.Equal(1, _unitOfWork.NombreSauvegardes);
    }
}
