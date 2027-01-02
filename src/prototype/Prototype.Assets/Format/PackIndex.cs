// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Assets.Format;

/// <summary>Writes and reads the list of the assets. What is read was not checked by anybody before.</summary>
internal static class PackIndex {
  private const int LEAST_ENTRY_BYTES = 58; // With a name of one character.

  internal static byte[] Write(IReadOnlyCollection<PackEntry> entries) {
    using var stream = new MemoryStream();
    using var writer = new BinaryWriter(stream);
    writer.Write(entries.Count);
    foreach (var entry in entries) {
      writer.Write(entry.Name);
      writer.Write((byte)entry.Kind);
      writer.Write(entry.First);
      writer.Write(entry.Second);
      writer.Write(entry.Size);
      writer.Write(entry.IsCompressed);
      writer.Write(entry.Offset);
      writer.Write(entry.StoredSize);
      writer.Write(entry.Hash);
    }

    writer.Flush();
    return stream.ToArray();
  }

  /// <param name="content">The index, as it is in the file.</param>
  /// <param name="start">Where the assets start in the file.</param>
  /// <param name="length">Size of the file.</param>
  /// <exception cref="InvalidDataException">Something in it cannot be true.</exception>
  internal static IReadOnlyList<PackEntry> Read(byte[] content, long start, long length) {
    using var reader = new BinaryReader(new MemoryStream(content));
    try {
      var count = reader.ReadInt32();
      if (count < 0 ||
          count > content.Length / LEAST_ENTRY_BYTES) {
        throw new InvalidDataException($"The index cannot have {count} assets.");
      }

      var entries = new PackEntry[count];
      var names = new HashSet<(string, PackKind)>();
      for (var index = 0; index < count; index++) {
        var entry = ReadEntry(reader);
        Verify(entry, start, length);
        if (!names.Add((entry.Name, entry.Kind))) {
          throw new InvalidDataException($"'{entry.Name}' is there twice.");
        }

        entries[index] = entry;
      }

      if (reader.BaseStream.Position != content.Length) {
        throw new InvalidDataException("The index has more than its assets.");
      }

      VerifyApart(entries);
      return entries;
    }
    catch (Exception error) when (error is EndOfStreamException or FormatException) {
      throw new InvalidDataException("The index ends too early.", error);
    }
  }

  private static PackEntry ReadEntry(BinaryReader reader)
    => new(reader.ReadString(), (PackKind)reader.ReadByte(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(),
      reader.ReadBoolean(), reader.ReadInt64(), reader.ReadInt32(), reader.ReadBytes(PackFormat.HASH_SIZE));

  private static void Verify(PackEntry entry, long start, long length) {
    if (string.IsNullOrWhiteSpace(entry.Name)) { throw new InvalidDataException("An asset has no name."); }

    try {
      var size = PackFormat.GetSize(entry.Kind, entry.First, entry.Second);
      if (entry.Size <= 0 ||
          (size ?? entry.Size) != entry.Size) {
        throw new InvalidDataException($"It should have {size} bytes, and not {entry.Size}.");
      }

      if (entry.Size > PackFormat.MOST_ASSET_BYTES) {
        throw new InvalidDataException($"It has {entry.Size} bytes, and the most is {PackFormat.MOST_ASSET_BYTES}.");
      }

      // Nothing is stored compressed when that does not make it smaller, so this also limits what is read.
      if (entry.StoredSize <= 0 ||
          (entry.IsCompressed ? entry.StoredSize >= entry.Size : entry.StoredSize != entry.Size)) {
        throw new InvalidDataException($"It cannot take {entry.StoredSize} bytes of the file for {entry.Size}.");
      }

      // Written so that nothing overflows, whatever the numbers are.
      if (entry.Offset < start ||
          entry.Offset > length - entry.StoredSize) {
        throw new InvalidDataException("It is not inside the part of the file with the assets.");
      }
    }
    catch (InvalidDataException error) {
      throw new InvalidDataException($"'{entry.Name}' is not valid. {error.Message}", error);
    }
  }

  private static void VerifyApart(PackEntry[] entries) {
    var sorted = entries.OrderBy(entry => entry.Offset).ToArray();
    for (var index = 1; index < sorted.Length; index++)
      if (sorted[index].Offset < sorted[index - 1].Offset + sorted[index - 1].StoredSize) {
        throw new InvalidDataException($"'{sorted[index].Name}' is over '{sorted[index - 1].Name}'.");
      }
  }
}
