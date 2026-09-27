namespace Cadran.Services;

public interface IPersistenceService
{
    PersistedStore Charger();
    void Sauvegarder(PersistedStore store);
}
