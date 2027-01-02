// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Buffers;
using System.Buffers.Binary;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Hecate.Assets;
using Prototype.Assets.Format;

namespace Prototype.Assets.Packs;

/// <summary>
///   Reads each asset of a pack by itself. It gives the data that the framework uses, and knows neither the renderer nor
///   what the graphics card reads: who asks for a texture already chose its version.
/// </summary>
internal sealed class PackReader {
  private readonly IPackContent _content;
  private readonly Dictionary<(string Name, PackKind Kind), PackEntry> _entries;

  private PackReader(IPackContent content, IReadOnlyList<PackEntry> entries)
    => (_content, _entries) = (content, entries.ToDictionary(entry => (entry.Name, entry.Kind)));

  /// <summary>Everything that the pack has.</summary>
  internal IReadOnlyCollection<PackEntry> Entries => _entries.Values;

  /// <summary>Reads the index of a pack, and nothing else.</summary>
  /// <exception cref="AssetException">It is not a pack, is damaged, or was made for another version.</exception>
  internal static async Task<PackReader> OpenAsync(IPackContent content, CancellationToken cancellation = default) {
    try {
      var header = new byte[PackFormat.HEADER_SIZE];
      if (content.Length < header.Length) { throw new InvalidDataException("It is not a pack of this showcase."); }

      await content.ReadAsync(0, header, cancellation).ConfigureAwait(false);
      var (sampleSize, indexSize) = ReadHeader(header);
      var start = (long)header.Length + sampleSize + indexSize;
      if (start > content.Length) { throw new InvalidDataException("The index is not complete."); }

      var known = new byte[sampleSize + indexSize];
      await content.ReadAsync(header.Length, known, cancellation).ConfigureAwait(false);
      if (!SHA256.HashData(known).AsSpan().SequenceEqual(header.AsSpan(16))) {
        throw new InvalidDataException("The index is damaged.");
      }

      if (!known.AsSpan(0, sampleSize).SequenceEqual(PackFormat.CreateSample())) { throw CreateVertexError(); }

      return new PackReader(content, PackIndex.Read(known[sampleSize..], start, content.Length));
    }
    catch (Exception error) when (IsFailure(error)) {
      throw new AssetException($"Cannot open the pack: {error.Message}", error);
    }
  }

  internal bool Has(string name, PackKind kind)
    => _entries.ContainsKey((name, kind));

  /// <exception cref="AssetException">The pack does not have it.</exception>
  internal PackEntry Find(string name, PackKind kind)
    => _entries.TryGetValue((name, kind), out var entry)
      ? entry
      : throw new AssetException($"The pack has no '{name}' of the kind {kind}.");

  /// <summary>Reads how the parts of a scene are put together.</summary>
  /// <exception cref="AssetException">It is missing or damaged.</exception>
  internal ValueTask<PackScene> LoadSceneAsync(string name, CancellationToken cancellation)
    => LoadAsync(Find(name, PackKind.Scene), (entry, stored) =>
    {
      var content = new byte[entry.Size];
      Unpack(entry, stored, content, []);
      return PackScene.Read(content);
    }, cancellation);

  /// <summary>Reads a mesh straight into its arrays. The scene knows its name and its image.</summary>
  /// <inheritdoc cref="LoadSceneAsync" />
  internal ValueTask<MeshData> LoadMeshAsync(string name, CancellationToken cancellation)
    => LoadAsync(Find(name, PackKind.Mesh), (entry, stored) =>
    {
      var mesh = new MeshData(name, new MeshVertex[entry.First], new uint[entry.Second]);
      Unpack(entry, stored, MemoryMarshal.AsBytes(mesh.Vertices.AsSpan()),
        MemoryMarshal.AsBytes(mesh.Indices.AsSpan()));
      foreach (var index in mesh.Indices)
        if (index >= mesh.Vertices.Length) {
          throw new InvalidDataException($"It uses the vertex {index}, and has {mesh.Vertices.Length}.");
        }

      return mesh;
    }, cancellation);

  /// <summary>Reads one version of a texture.</summary>
  /// <inheritdoc cref="LoadSceneAsync" />
  internal ValueTask<TextureData> LoadTextureAsync(string name, TextureFormat format, CancellationToken cancellation)
    => LoadAsync(Find(name, GetKind(format)), (entry, stored) =>
    {
      var content = new byte[entry.Size];
      Unpack(entry, stored, content, []);
      return new TextureData(entry.First, entry.Second, format, content);
    }, cancellation);

  /// <summary>Reads the file of a font.</summary>
  /// <inheritdoc cref="LoadSceneAsync" />
  internal ValueTask<byte[]> LoadFontAsync(string name, CancellationToken cancellation)
    => LoadAsync(Find(name, PackKind.Font), (entry, stored) =>
    {
      var content = new byte[entry.Size];
      Unpack(entry, stored, content, []);
      return content;
    }, cancellation);

  /// <summary>Reads an image of the interface.</summary>
  /// <inheritdoc cref="LoadSceneAsync" />
  internal ValueTask<ImageData> LoadPictureAsync(string name, CancellationToken cancellation)
    => LoadAsync(Find(name, PackKind.Picture), (entry, stored) =>
    {
      var content = new byte[entry.Size];
      Unpack(entry, stored, content, []);
      return new ImageData(entry.First, entry.Second, content);
    }, cancellation);

  /// <summary>Returns the number that the pack has for a format of the framework.</summary>
  internal static PackKind GetKind(TextureFormat format)
    => format switch {
      TextureFormat.Rgba8Srgb => PackKind.TextureRgba8,
      TextureFormat.Bc7Srgb => PackKind.TextureBc7,
      var _ => throw new ArgumentOutOfRangeException(nameof(format), format, "The pack has no such format.")
    };

  private static (int SampleSize, int IndexSize) ReadHeader(ReadOnlySpan<byte> header) {
    if (!header.StartsWith(PackFormat.Magic)) { throw new InvalidDataException("It is not a pack of this showcase."); }

    if (BinaryPrimitives.ReadInt32LittleEndian(header[4..]) is var version and not PackFormat.VERSION) {
      throw new InvalidDataException(
        $"It has the version {version}, and this program reads the {PackFormat.VERSION}. Build it again.");
    }

    if (BinaryPrimitives.ReadInt32LittleEndian(header[8..]) != PackFormat.VertexSize) { throw CreateVertexError(); }

    return BinaryPrimitives.ReadInt32LittleEndian(header[12..]) is var size and > 0 and <= PackFormat.MOST_INDEX_BYTES
      ? (PackFormat.VertexSize, size)
      : throw new InvalidDataException("The size of the index is not valid.");
  }

  private static InvalidDataException CreateVertexError()
    => new("Its vertices are not the ones of this version of the framework. Build it again.");

  /// <summary>Reads only the bytes of an asset, into a buffer that is used again, and checks them.</summary>
  private async ValueTask<T> LoadAsync<T>(PackEntry entry, Func<PackEntry, ReadOnlyMemory<byte>, T> unpack,
    CancellationToken cancellation) {
    var buffer = ArrayPool<byte>.Shared.Rent(entry.StoredSize);
    try {
      var stored = buffer.AsMemory(0, entry.StoredSize);
      await _content.ReadAsync(entry.Offset, stored, cancellation).ConfigureAwait(false);
      cancellation.ThrowIfCancellationRequested();
      if (!SHA256.HashData(stored.Span).AsSpan().SequenceEqual(entry.Hash)) {
        throw new InvalidDataException("It is damaged.");
      }

      return unpack(entry, stored);
    }
    catch (Exception error) when (IsFailure(error)) {
      throw new AssetException($"Cannot read '{entry.Name}' from the pack: {error.Message}", error);
    }
    finally { ArrayPool<byte>.Shared.Return(buffer); }
  }

  /// <summary>Fills two places, one after the other, with an asset as it is in memory.</summary>
  private static void Unpack(PackEntry entry, ReadOnlyMemory<byte> stored, Span<byte> first, Span<byte> second) {
    var source = stored.Span;
    if (!entry.IsCompressed) {
      source[..first.Length].CopyTo(first);
      source[first.Length..].CopyTo(second);
      return;
    }

    var decoder = new BrotliDecoder();
    try {
      Decompress(ref decoder, ref source, first);
      Decompress(ref decoder, ref source, second);
      // Both places are full, so nothing else can come out, and nothing can be left.
      var status = decoder.Decompress(source, [], out var consumed, out var _);
      if (status != OperationStatus.Done ||
          consumed != source.Length) { throw new InvalidDataException("It has more than it says."); }
    }
    finally { decoder.Dispose(); }
  }

  /// <summary>Fills one place, and leaves the source where it stopped.</summary>
  private static void Decompress(ref BrotliDecoder decoder, ref ReadOnlySpan<byte> source, Span<byte> target) {
    while (target.Length > 0) {
      var status = decoder.Decompress(source, target, out var consumed, out var written);
      source = source[consumed..];
      target = target[written..];
      if (target.Length > 0 &&
          status != OperationStatus.DestinationTooSmall) {
        throw new InvalidDataException("It has less than it says, or cannot be decompressed.");
      }
    }
  }

  private static bool IsFailure(Exception error)
    => error is InvalidDataException or IOException or UnauthorizedAccessException or ObjectDisposedException;
}
