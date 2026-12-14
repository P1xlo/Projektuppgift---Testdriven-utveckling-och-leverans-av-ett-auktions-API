// Används för ISession
using Microsoft.AspNetCore.Http;
namespace auctionApi.UnitTests;
// En fejkad session för testerna.
// Sparar värden i en vanlig Dictionary i stället för i en riktig session,
// så att vi kan låtsas vara inloggade utan att starta API:et.
public class FakeSession : ISession
{
    // Här sparas sessionens värden, t.ex. "UserId"
    private readonly Dictionary<string, byte[]> values = new();

    // Sessionen är alltid redo att användas
    public bool IsAvailable => true;
    // Ett påhittat id, behövs bara för att uppfylla ISession
    public string Id => "test-session";
    // Alla nycklar som finns sparade
    public IEnumerable<string> Keys => values.Keys;

    // Tömmer sessionen (som vid utloggning)
    public void Clear() => values.Clear();
    // Behövs inte i testerna, gör ingenting
    public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    // Behövs inte i testerna, gör ingenting
    public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    // Tar bort ett värde
    public void Remove(string key) => values.Remove(key);
    // Sparar ett värde, används av SetInt32("UserId", ...)
    public void Set(string key, byte[] value) => values[key] = value;
    // Hämtar ett värde, används av GetInt32("UserId") i endpointen
    public bool TryGetValue(string key, out byte[] value) => values.TryGetValue(key, out value!);
}
