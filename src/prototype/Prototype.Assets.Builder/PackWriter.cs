// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.IO.Compression;
using System.Security.Cryptography;
using Prototype.Assets.Format;

namespace Prototype.Assets.Builder;

/// <summary>Gathers assets and writes them as one file, which is the same every time for the same assets.</summary>
internal sealed class PackWriter {
  /// <summary>The 11 makes the file a tenth smaller, and takes more than ten times as long.</summary>
  private const int QUALITY = 9;

  /// <summary>What does not become at least this much smaller is not worth the time to decompress.</summary>
  private const double LEAST_GAIN = 0.05;

  private readonly List<(PackEntry Entry, byte[] Stored)> _assets = [];

  /// <summary>Adds an asset as it has to be in memory.</summary>
  /// <exception cref="InvalidDataException">The format cannot have it.</exception>
  internal void Add(string name, PackKind kind, int first, int second, byte[] content) {
    if (_assets.Exists(asset => asset.Entry.Kind == kind &&
                                string.Equals(asset.Entry.Name, name, StringComparison.Ordinal))) {
      throw new InvalidDataException($"'{name}' is there twice.");
    }

    if (content.Length is 0 or > PackFormat.MOST_ASSET_BYTES ||
        (PackFormat.GetSize(kind, first, second) ?? content.Length) != content.Length) {
      throw new InvalidDataException($"'{name}' cannot have {content.Length} bytes.");
    }

    var compressed = Compress(content);
    var isCompressed = compressed.Length <= content.Length * (1 - LEAST_GAIN);
    var stored = isCompressed ? compressed : content;
    _assets.Add((new PackEntry(name, kind, first, second, content.Length, isCompressed, 0, stored.Length,
      SHA256.HashData(stored)), stored));
  }

  /// <summary>Writes the file. Another one in its place stays as it was until the new one is complete.</summary>
  /// <exception cref="InvalidDataException">The program would refuse it.</exception>
  internal void Save(string path) {
    var sample = PackFormat.CreateSample();
    // The places do not change the size of the index, which comes before all of them.
    var size = PackIndex.Write([.. _assets.Select(asset => asset.Entry)]).Length;
    long offset = PackFormat.HEADER_SIZE + sample.Length + size;
    var entries = new List<PackEntry>();
    foreach (var (entry, stored) in _assets) {
      entries.Add(entry with { Offset = offset });
      offset += stored.Length;
    }

    var index = PackIndex.Write(entries);
    if (index.Length > PackFormat.MOST_INDEX_BYTES) {
      throw new InvalidDataException(
        $"The index has {index.Length} bytes, and the most is {PackFormat.MOST_INDEX_BYTES}.");
    }

    // What the program would refuse never replaces a pack that works.
    _ = PackIndex.Read(index, PackFormat.HEADER_SIZE + sample.Length + size, offset);
    byte[] known = [.. sample, .. index];
    Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
    var temporary = $"{path}.{Guid.NewGuid():N}.tmp"; // Another build can be writing its own.
    try {
      using (var writer = new BinaryWriter(File.Create(temporary))) {
        writer.Write(PackFormat.Magic);
        writer.Write(PackFormat.VERSION);
        writer.Write(PackFormat.VertexSize);
        writer.Write(size);
        writer.Write(SHA256.HashData(known));
        writer.Write(known);
        foreach (var (_, stored) in _assets) writer.Write(stored);
      }

      File.Move(temporary, path, true);
    }
    finally { File.Delete(temporary); }
  }

  private static byte[] Compress(byte[] content) {
    using var target = new MemoryStream();
    using (var compressor = new BrotliStream(target, new BrotliCompressionOptions { Quality = QUALITY }, true)) {
      compressor.Write(content);
    }

    return target.ToArray();
  }
}
