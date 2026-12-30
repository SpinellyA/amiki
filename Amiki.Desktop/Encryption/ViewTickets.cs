using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace Amiki.Desktop.Encryption;

/// <summary>
/// A video or picture on a page can't send Amy's private code, so it gets a ticket instead: a random
/// address that shows one file, and stops working when the folder locks.
/// </summary>
public sealed class ViewTickets
{
    private readonly ConcurrentDictionary<string, string> _paths = new();

    public string For(string path)
    {
        var ticket = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        _paths[ticket] = path;
        return ticket;
    }

    public string? PathOf(string ticket) => _paths.GetValueOrDefault(ticket);

    public void Clear() => _paths.Clear();
}
