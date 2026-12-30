using System.Security.Cryptography;
using System.Text;
using Amiki.Desktop.Encryption;

namespace Amiki.Tests.Desktop;

public sealed class LockedFileTests : IDisposable
{
    private const int Piece = LockedFileFormat.PieceSize;

    private readonly string _path = Path.Combine(Path.GetTempPath(), $"amiki-{Guid.NewGuid():N}.amylock");
    private readonly VaultKey _key = VaultKey.New();

    public void Dispose()
    {
        File.Delete(_path);
        _key.Dispose();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(Piece - 1)]
    [InlineData(Piece)]
    [InlineData(Piece + 1)]
    [InlineData(3 * Piece + 12345)]
    public async Task What_goes_in_comes_out(int size)
    {
        var plain = RandomNumberGenerator.GetBytes(size);
        var info = await WriteAsync(plain, "Trip/beach.jpg", [1, 2, 3]);

        using var file = new LockedFileStream(_path, _key);
        var read = new MemoryStream();
        await file.CopyToAsync(read);

        Assert.Equal(info, file.Info);
        Assert.Equal([1, 2, 3], file.Thumbnail());
        Assert.True(plain.AsSpan().SequenceEqual(read.ToArray()));
    }

    [Fact]
    public async Task Any_part_can_be_read_by_jumping_to_it()
    {
        var plain = RandomNumberGenerator.GetBytes(3 * Piece + 500);
        await WriteAsync(plain);
        using var file = new LockedFileStream(_path, _key);

        foreach (var at in new[] { 2 * Piece - 10, 5, 3 * Piece + 400, Piece })
        {
            var part = new byte[100];
            file.Position = at;
            file.ReadExactly(part);
            Assert.Equal(plain.AsSpan(at, 100).ToArray(), part);
        }
    }

    [Fact]
    public async Task Neither_the_name_nor_the_contents_can_be_seen()
    {
        await WriteAsync("the secret words"u8.ToArray(), "Trip/very-private-name.txt");

        var onDisk = Encoding.Latin1.GetString(await File.ReadAllBytesAsync(_path));

        Assert.DoesNotContain("secret words", onDisk);
        Assert.DoesNotContain("private-name", onDisk);
    }

    [Fact]
    public async Task Another_key_doesnt_open_it()
    {
        await WriteAsync([1, 2, 3]);
        using var other = VaultKey.New();
        Assert.Throws<InvalidDataException>(() => new LockedFileStream(_path, other));
    }

    [Fact]
    public async Task Changing_any_part_of_it_is_noticed()
    {
        await WriteAsync(new byte[300], thumbnail: [1, 2, 3]);
        var good = await File.ReadAllBytesAsync(_path);
        for (var i = 0; i < good.Length; i++)
        {
            var bad = good.ToArray();
            bad[i] ^= 1;
            await File.WriteAllBytesAsync(_path, bad);
            Assert.Throws<InvalidDataException>(ReadAll);
        }
    }

    [Fact]
    public async Task Cutting_it_short_or_swapping_pieces_is_noticed()
    {
        await WriteAsync(RandomNumberGenerator.GetBytes(3 * Piece));
        var good = await File.ReadAllBytesAsync(_path);
        const int step = Piece + PieceCipher.TagSize;
        var first = good.Length - 3 * step;

        await File.WriteAllBytesAsync(_path, good.Take(good.Length - step).ToArray());
        Assert.Throws<InvalidDataException>(ReadAll);

        var swapped = good.Take(first)
            .Concat(good.Skip(first + step).Take(step))
            .Concat(good.Skip(first).Take(step))
            .Concat(good.Skip(first + 2 * step));
        await File.WriteAllBytesAsync(_path, swapped.ToArray());
        Assert.Throws<InvalidDataException>(ReadAll);
    }

    [Fact]
    public async Task The_same_file_never_looks_the_same_twice()
    {
        await WriteAsync(new byte[5000]);
        var first = await File.ReadAllBytesAsync(_path);
        await WriteAsync(new byte[5000]);
        Assert.NotEqual(first.TakeLast(100), (await File.ReadAllBytesAsync(_path)).TakeLast(100));
    }

    [Fact]
    public void A_wiped_key_refuses_to_encrypt()
    {
        var key = VaultKey.New();
        key.Dispose();
        Assert.Throws<ObjectDisposedException>(() => key.ForFile([1]));
    }

    private void ReadAll()
    {
        using var file = new LockedFileStream(_path, _key);
        file.Thumbnail();
        file.CopyTo(Stream.Null);
    }

    private async Task<LockedFileInfo> WriteAsync(byte[] plain, string name = "a.txt", byte[]? thumbnail = null)
    {
        var info = new LockedFileInfo(name, plain.Length, new DateTime(2026, 12, 30, 1, 2, 3, DateTimeKind.Utc));
        await using var file = File.Create(_path);
        await LockedFileWriter.WriteAsync(new MemoryStream(plain), file, info, thumbnail, _key, null, CancellationToken.None);
        return info;
    }
}
