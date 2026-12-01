using System.IO.Compression;
using System.Text;
using JobTracker.Domain.Common;
using JobTracker.Domain.Entities;

namespace JobTracker.Domain.Tests;

public class GabaritCvTests
{
    /// <summary>Construit une archive ZIP en mémoire avec les fichiers donnés (chemin → contenu texte).</summary>
    internal static byte[] Archive(params (string Chemin, string Contenu)[] fichiers)
    {
        using var flux = new MemoryStream();
        using (var archive = new ZipArchive(flux, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (chemin, contenu) in fichiers)
            {
                var entree = archive.CreateEntry(chemin);
                using var ecriture = new StreamWriter(entree.Open(), Encoding.UTF8);
                ecriture.Write(contenu);
            }
        }

        return flux.ToArray();
    }

    /// <summary>Document Word minimal : assez pour la validation du domaine.</summary>
    internal static byte[] DocxMinimal() => Archive(
        ("[Content_Types].xml", "<Types/>"),
        ("word/document.xml", "<w:document><w:body><w:p><w:r><w:t>{nom}</w:t></w:r></w:p></w:body></w:document>"));

    [Fact]
    public void Creer_accepte_un_document_word()
    {
        var contenu = DocxMinimal();

        var gabarit = GabaritCv.Creer("  Mon CV.docx ", contenu);

        Assert.Equal("Mon CV.docx", gabarit.NomFichier);
        Assert.Equal(contenu.Length, gabarit.TailleOctets);
        Assert.Equal(contenu, gabarit.Contenu);
    }

    [Fact]
    public void Creer_garde_seulement_le_nom_du_fichier_sans_chemin()
    {
        var gabarit = GabaritCv.Creer("../../dossier/CV.docx", DocxMinimal());

        Assert.Equal("CV.docx", gabarit.NomFichier);
    }

    [Theory]
    [InlineData(@"C:\Users\rabi\Documents\CV.docx")]
    [InlineData("dossier/CV.docx")]
    [InlineData("C\u0007V.docx")]
    public void Creer_retire_les_dossiers_windows_et_les_caracteres_de_controle(string nom)
    {
        var gabarit = GabaritCv.Creer(nom, DocxMinimal());

        Assert.Equal("CV.docx", gabarit.NomFichier);
    }

    [Fact]
    public void Creer_copie_le_contenu_recu()
    {
        var contenu = DocxMinimal();
        var gabarit = GabaritCv.Creer("CV.docx", contenu);

        contenu[0] = 0;

        Assert.NotEqual(0, gabarit.Contenu[0]);
    }

    [Theory]
    [InlineData("CV.pdf")]
    [InlineData("CV.docm")]
    [InlineData("CV.doc")]
    [InlineData("   ")]
    public void Creer_refuse_un_nom_qui_n_est_pas_un_docx(string nom)
    {
        Assert.Throws<DomainException>(() => GabaritCv.Creer(nom, DocxMinimal()));
    }

    [Fact]
    public void Creer_refuse_un_fichier_vide()
    {
        var erreur = Assert.Throws<DomainException>(() => GabaritCv.Creer("CV.docx", []));

        Assert.Contains("vide", erreur.Message);
    }

    [Fact]
    public void Creer_refuse_un_fichier_trop_gros()
    {
        var erreur = Assert.Throws<DomainException>(
            () => GabaritCv.Creer("CV.docx", new byte[GabaritCv.TailleMaxOctets + 1]));

        Assert.Contains("5 Mo", erreur.Message);
    }

    [Fact]
    public void Creer_refuse_un_fichier_qui_n_est_pas_une_archive()
    {
        var erreur = Assert.Throws<DomainException>(
            () => GabaritCv.Creer("CV.docx", Encoding.UTF8.GetBytes("ceci n'est pas un document Word")));

        Assert.Contains("pas un document Word valide", erreur.Message);
    }

    [Fact]
    public void Creer_refuse_une_archive_sans_document_word()
    {
        var erreur = Assert.Throws<DomainException>(
            () => GabaritCv.Creer("CV.docx", Archive(("xl/workbook.xml", "<workbook/>"))));

        Assert.Contains("pas un document Word valide", erreur.Message);
    }

    [Fact]
    public void Creer_refuse_un_document_avec_macros()
    {
        var contenu = Archive(
            ("word/document.xml", "<w:document/>"),
            ("word/vbaProject.bin", "macro"));

        var erreur = Assert.Throws<DomainException>(() => GabaritCv.Creer("CV.docx", contenu));

        Assert.Contains("macros", erreur.Message);
    }

    [Fact]
    public void Creer_refuse_une_archive_trop_volumineuse_une_fois_decompressee()
    {
        // 60 Mo de zéros : quelques dizaines de Ko compressés, bien au-delà de la limite une fois décompressés.
        using var flux = new MemoryStream();
        using (var archive = new ZipArchive(flux, ZipArchiveMode.Create, leaveOpen: true))
        {
            archive.CreateEntry("word/document.xml").Open().Dispose();
            var entree = archive.CreateEntry("word/media/gros.bin", CompressionLevel.SmallestSize);
            using var ecriture = entree.Open();
            var bloc = new byte[1024 * 1024];
            for (var i = 0; i < 60; i++)
            {
                ecriture.Write(bloc);
            }
        }

        var erreur = Assert.Throws<DomainException>(() => GabaritCv.Creer("CV.docx", flux.ToArray()));

        Assert.Contains("trop volumineux", erreur.Message);
    }

    [Fact]
    public void Remplacer_change_le_fichier_et_marque_la_modification()
    {
        var gabarit = GabaritCv.Creer("Ancien.docx", DocxMinimal());
        var nouveau = Archive(("word/document.xml", "<w:document>nouveau</w:document>"));

        gabarit.Remplacer("Nouveau.docx", nouveau);

        Assert.Equal("Nouveau.docx", gabarit.NomFichier);
        Assert.Equal(nouveau, gabarit.Contenu);
        Assert.NotNull(gabarit.UpdatedAtUtc);
    }

    [Fact]
    public void Remplacer_par_un_fichier_invalide_laisse_le_gabarit_inchange()
    {
        var contenu = DocxMinimal();
        var gabarit = GabaritCv.Creer("CV.docx", contenu);

        Assert.Throws<DomainException>(() => gabarit.Remplacer("Autre.docx", [1, 2, 3]));

        Assert.Equal("CV.docx", gabarit.NomFichier);
        Assert.Equal(contenu, gabarit.Contenu);
        Assert.Null(gabarit.UpdatedAtUtc);
    }
}
