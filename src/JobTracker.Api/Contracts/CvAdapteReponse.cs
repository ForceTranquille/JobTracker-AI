namespace JobTracker.Api.Contracts;

/// <summary>
/// CV adapté généré (et enregistré sur la candidature), au format texte structuré :
/// « # » nom, « ## » sections, « - » puces.
/// </summary>
/// <param name="Cv">Texte du CV.</param>
public sealed record CvAdapteReponse(string Cv);
