using System.Buffers.Binary;
using System.Text.Json;
using static Amiki.Desktop.Encryption.LockedFileFormat;

namespace Amiki.Desktop.Encryption;

/// <summary>
/// Reads an encrypted file as if it were the original. It can jump anywhere (a video player does),
/// and only ever has one decrypted piece in memory. Nothing readable touches the disk.
/// </summary>
public sealed class LockedFileStream : Stream
{
    private readonly FileStream _file;
    private readonly PieceCipher _cipher;
    private readonly Action? _used;
    private readonly long _thumbnailAt;
    private readonly int _thumbnailSize;
    private readonly long _contentAt;

    private byte[]? _piece;
    private byte[]? _sealedPiece;
    private long _loaded = -1;
    private long _position;

    /// <param name="used">Told whenever something is read, so a long video counts as using the folder.</param>
    /// <exception cref="InvalidDataException">It's damaged, or was encrypted with another key.</exception>
    public LockedFileStream(string path, VaultKey key, Action? used = null)
    {
        // Sharing "delete" lets a file be taken out while something is still showing it.
        _file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
        _used = used;
        try
        {
            var start = ReadPart(0, StartSize);
            var infoSize = BinaryPrimitives.ReadInt32LittleEndian(start.AsSpan(InfoSizeAt));
            _thumbnailSize = BinaryPrimitives.ReadInt32LittleEndian(start.AsSpan(ThumbnailSizeAt));
            if (!start.AsSpan().StartsWith(Magic) || infoSize is < 0 or > MaxDetailSize || _thumbnailSize is < 0 or > MaxDetailSize)
                throw new InvalidDataException("This isn't one of Amy's encrypted files, or it's damaged.");

            _cipher = new PieceCipher(key, start.AsSpan(SaltAt, SaltSize), start);
            Info = JsonSerializer.Deserialize<LockedFileInfo>(Open(PieceKind.Info, StartSize, infoSize))!;
            _thumbnailAt = StartSize + infoSize + PieceCipher.TagSize;
            _contentAt = _thumbnailAt + _thumbnailSize + PieceCipher.TagSize;
            if (_file.Length != _contentAt + Info.Bytes + Pieces(Info.Bytes) * PieceCipher.TagSize)
                throw new InvalidDataException("This encrypted file isn't complete.");
        }
        catch
        {
            _cipher?.Dispose();
            _file.Dispose();
            throw;
        }
    }

    public LockedFileInfo Info { get; }

    /// <summary>The JPEG made when the file was encrypted, or null when there wasn't one.</summary>
    public byte[]? Thumbnail() => _thumbnailSize == 0 ? null : Open(PieceKind.Thumbnail, _thumbnailAt, _thumbnailSize);

    public override int Read(Span<byte> buffer)
    {
        if (buffer.Length == 0 || _position >= Length) return 0;
        _used?.Invoke();
        Load(_position / PieceSize);
        var from = (int)(_position % PieceSize);
        var count = (int)Math.Min(Math.Min(buffer.Length, PieceSize - from), Length - _position);
        _piece.AsSpan(from, count).CopyTo(buffer);
        _position += count;
        return count;
    }

    public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

    /// <summary>An empty file has nothing to read, but its one piece must still be right.</summary>
    public void CheckEmpty()
    {
        if (Length == 0) Load(0);
    }

    private void Load(long index)
    {
        if (_loaded == index) return;
        _loaded = -1;
        _piece ??= new byte[PieceSize];
        _sealedPiece ??= new byte[PieceSize + PieceCipher.TagSize];
        var sealedPiece = _sealedPiece.AsSpan(0, (int)Math.Min(PieceSize, Length - index * PieceSize) + PieceCipher.TagSize);
        _file.Position = _contentAt + index * (PieceSize + PieceCipher.TagSize);
        _file.ReadExactly(sealedPiece);
        _cipher.Open(KindOf(index, Pieces(Length)), index, sealedPiece, _piece);
        _loaded = index;
    }

    private byte[] Open(PieceKind kind, long at, int size)
    {
        var plain = new byte[size];
        _cipher.Open(kind, 0, ReadPart(at, size + PieceCipher.TagSize), plain);
        return plain;
    }

    private byte[] ReadPart(long at, int size)
    {
        if (_file.Length < at + size) throw new InvalidDataException("This encrypted file isn't complete.");
        var part = new byte[size];
        _file.Position = at;
        _file.ReadExactly(part);
        return part;
    }

    public override bool CanRead => true;
    public override bool CanSeek => true;
    public override bool CanWrite => false;
    public override long Length => Info.Bytes;

    public override long Position
    {
        get => _position;
        set => _position = value >= 0 ? value : throw new ArgumentOutOfRangeException(nameof(value));
    }

    public override long Seek(long offset, SeekOrigin origin) => Position = origin switch
    {
        SeekOrigin.Current => _position + offset,
        SeekOrigin.End => Length + offset,
        _ => offset,
    };

    public override void Flush() { }
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _cipher.Dispose();
            _file.Dispose();
            if (_piece is not null) Array.Clear(_piece);
        }
        base.Dispose(disposing);
    }
}
