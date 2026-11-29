using System.Text.Json;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace JobTracker.Infrastructure.Persistence.Configurations;

/// <summary>
/// Conversion d'une liste de chaînes en texte JSON (une seule colonne), indépendante du fournisseur de base.
/// </summary>
internal static class ConversionListeTexteJson
{
    /// <summary>Convertit la liste en tableau JSON et inversement.</summary>
    public static readonly ValueConverter<IReadOnlyList<string>, string> Convertisseur = new(
        liste => Serialiser(liste),
        json => Deserialiser(json));

    /// <summary>Compare les listes par contenu (et non par référence) pour la détection des modifications.</summary>
    public static readonly ValueComparer<IReadOnlyList<string>> Comparateur = new(
        (a, b) => SontEgales(a, b),
        liste => CalculerHachage(liste),
        liste => Copier(liste));

    private static string Serialiser(IReadOnlyList<string> liste) =>
        JsonSerializer.Serialize(liste, (JsonSerializerOptions?)null);

    private static IReadOnlyList<string> Deserialiser(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Array.Empty<string>();
        }

        var liste = JsonSerializer.Deserialize<List<string>>(json, (JsonSerializerOptions?)null);
        return liste is null ? Array.Empty<string>() : liste.AsReadOnly();
    }

    private static bool SontEgales(IReadOnlyList<string>? a, IReadOnlyList<string>? b) =>
        ReferenceEquals(a, b) || (a is not null && b is not null && a.SequenceEqual(b));

    private static int CalculerHachage(IReadOnlyList<string> liste)
    {
        var hachage = new HashCode();
        foreach (var element in liste)
        {
            hachage.Add(element, StringComparer.Ordinal);
        }

        return hachage.ToHashCode();
    }

    private static IReadOnlyList<string> Copier(IReadOnlyList<string> liste) => liste.ToList().AsReadOnly();
}
