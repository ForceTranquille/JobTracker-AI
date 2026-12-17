using JobTracker.Domain.Common;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;

namespace JobTracker.Domain.Tests;

public class PieceDiplomeTests
{
    internal static readonly byte[] Pdf = "%PDF-1.7\n1 0 obj\n"u8.ToArray();
    internal static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10];
    internal static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00];
    internal static readonly byte[] Webp = [.. "RIFF"u8, 0x24, 0x00, 0x00, 0x00, .. "WEBPVP8 "u8];

    [Fact]
    public void Le_type_est_lu_dans_le_contenu()
    {
        Assert.Equal("application/pdf", FichierJustificatif.DetecterType(Pdf));
        Assert.Equal("image/jpeg", FichierJustificatif.DetecterType(Jpeg));
        Assert.Equal("image/png", FichierJustificatif.DetecterType(Png));
        Assert.Equal("image/webp", FichierJustificatif.DetecterType(Webp));
    }

    [Fact]
    public void Un_fichier_renomme_en_pdf_est_refuse()
    {
        var texte = "Bonjour, je ne suis pas un PDF."u8.ToArray();

        var erreur = Assert.Throws<DomainException>(() =>
            PieceDiplome.Creer(Guid.NewGuid(), TypePieceDiplome.Diplome, "diplome.pdf", texte));

        Assert.Equal(FichierJustificatif.MessageFormat, erreur.Message);
    }

    [Fact]
    public void Un_document_word_est_refuse()
    {
        byte[] docx = [0x50, 0x4B, 0x03, 0x04, 0x14, 0x00];

        Assert.Throws<DomainException>(() =>
            PieceDiplome.Creer(Guid.NewGuid(), TypePieceDiplome.Diplome, "diplome.docx", docx));
    }

    [Fact]
    public void Un_fichier_vide_ou_trop_gros_est_refuse()
    {
        Assert.Throws<DomainException>(() =>
            PieceDiplome.Creer(Guid.NewGuid(), TypePieceDiplome.Diplome, "vide.pdf", []));

        var tropGros = new byte[FichierJustificatif.TailleMaxOctets + 1];
        Pdf.CopyTo(tropGros, 0);
        Assert.Throws<DomainException>(() =>
            PieceDiplome.Creer(Guid.NewGuid(), TypePieceDiplome.Diplome, "gros.pdf", tropGros));
    }

    [Fact]
    public void Le_nom_garde_seulement_le_fichier_sans_dossier()
    {
        var piece = PieceDiplome.Creer(Guid.NewGuid(), TypePieceDiplome.ReleveNotes, @"C:\Users\rabi\Relevé.pdf", Pdf);

        Assert.Equal("Relevé.pdf", piece.NomFichier);
        Assert.Equal("application/pdf", piece.TypeContenu);
        Assert.Equal(Pdf.Length, piece.TailleOctets);
    }

    [Fact]
    public void Une_photo_d_iphone_est_acceptee()
    {
        var piece = PieceDiplome.Creer(Guid.NewGuid(), TypePieceDiplome.Diplome, "IMG_0042.JPG", Jpeg);

        Assert.Equal("image/jpeg", piece.TypeContenu);
    }

    [Fact]
    public void Le_contenu_est_copie()
    {
        var contenu = Pdf.ToArray();
        var piece = PieceDiplome.Creer(Guid.NewGuid(), TypePieceDiplome.Diplome, "d.pdf", contenu);

        contenu[0] = 0;

        Assert.Equal((byte)'%', piece.Contenu[0]);
    }

    [Fact]
    public void Un_diplome_et_un_type_valides_sont_exiges()
    {
        Assert.Throws<DomainException>(() => PieceDiplome.Creer(Guid.Empty, TypePieceDiplome.Diplome, "d.pdf", Pdf));
        Assert.Throws<DomainException>(() => PieceDiplome.Creer(Guid.NewGuid(), (TypePieceDiplome)42, "d.pdf", Pdf));
    }

    [Fact]
    public void Reclasser_change_le_type()
    {
        var piece = PieceDiplome.Creer(Guid.NewGuid(), TypePieceDiplome.Diplome, "d.pdf", Pdf);

        piece.Reclasser(TypePieceDiplome.ReleveNotes);

        Assert.Equal(TypePieceDiplome.ReleveNotes, piece.Type);
        Assert.NotNull(piece.UpdatedAtUtc);
    }
}
