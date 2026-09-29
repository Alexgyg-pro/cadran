using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Cadran.Services;

public class JsonPersistenceService : IPersistenceService
{
    private const string NomFichier = "cadran-data.json";

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string _cheminFichier;

    public JsonPersistenceService()
    {
        // %LOCALAPPDATA%\Cadran, jamais à côté de l'exécutable : un utilisateur standard
        // n'a pas le droit d'écrire dans Program Files (Windows bloque ou virtualise
        // l'écriture), là où l'application peut être installée.
        var dossier = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Cadran");
        Directory.CreateDirectory(dossier);
        _cheminFichier = Path.Combine(dossier, NomFichier);
    }

    public PersistedStore Charger()
    {
        if (!File.Exists(_cheminFichier))
        {
            return new PersistedStore();
        }

        var json = File.ReadAllText(_cheminFichier);
        if (string.IsNullOrWhiteSpace(json))
        {
            return new PersistedStore();
        }

        return JsonSerializer.Deserialize<PersistedStore>(json, Options) ?? new PersistedStore();
    }

    public void Sauvegarder(PersistedStore store)
    {
        var json = JsonSerializer.Serialize(store, Options);
        File.WriteAllText(_cheminFichier, json);
    }
}
