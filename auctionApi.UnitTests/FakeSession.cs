// Används för ISession
using Microsoft.AspNetCore.Http;
namespace auctionApi.UnitTests;
// En fejkad session för testerna.
// Sparar värden i en vanlig Dictionary i stället för i en riktig session,
// så att vi kan låtsas vara inloggade utan att starta API:et.
public class FakeSession : ISession
{
    private readonly Dictionary<string, byte[]> values = new();

    public bool IsAvailable => true;
    public string Id => "test-session";
    public IEnumerable<string> Keys => values.Keys;

    public void Clear() => values.Clear();
    public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    public void Remove(string key) => values.Remove(key);
    public void Set(string key, byte[] value) => values[key] = value;
    public bool TryGetValue(string key, out byte[] value) => values.TryGetValue(key, out value!);
}
