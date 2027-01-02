// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Security.Cryptography;
using Hecate.Assets;
using Prototype.Assets.Builder;
using Prototype.Assets.Format;
using Prototype.Assets.Packs;

namespace Prototype.Assets.Tests;

/// <summary>Makes packs for the tests, with the builder or by hand.</summary>
internal static class Packs {
  /// <summary>The <c>src</c> directory of the repository.</summary>
  public static string Sources { get; } = FindSources();

  /// <summary>Returns a model with everything that one can have, and without anything that moves.</summary>
  public static ModelData CreateModel() {
    var turned = Matrix4x4.CreateRotationY(0.3f) * Matrix4x4.CreateTranslation(1, 2, 3);
    return new ModelData([
      new ModelNode("Root", null, turned, turned, null),
      new ModelNode("Leaf", 0, Matrix4x4.CreateScale(2), Matrix4x4.CreateScale(2) * turned, 1),
      new ModelNode("Copy", 1, turned, turned * turned, 0)
    ], [
      CreateMesh("Plain", 3) with { Image = null },
      CreateMesh("Leaves", 300) with { Image = 1, AlphaCutoff = 0.25f },
      CreateMesh("Ground", 30) with { Image = 0 }
    ], []) {
      Images = [CreateImage(256, 256, ImageFilter.Linear), CreateImage(6, 5, ImageFilter.Nearest)]
    };
  }

  public static MeshData CreateMesh(string name, int count)
    => new(name, [
      .. Enumerable.Range(0, count).Select(index => new MeshVertex(new Vector3(index, 1, 2), new Vector3(0, index, 0),
        new Vector4(1, 0.5f, index, 1)) { TextureCoordinate = new Vector2(index, 0.5f) })
    ], [.. Enumerable.Range(0, count).Select(index => (uint)index)]);

  /// <summary>Returns an image with many colors and every alpha.</summary>
  private static ModelImage CreateImage(int width, int height, ImageFilter filter) {
    var pixels = new byte[width * height * 4];
    for (var index = 0; index < pixels.Length; index++) pixels[index] = (byte)(index * 31 / 7);

    return new ModelImage(width, height, pixels, filter);
  }

  /// <summary>Writes a pack with the builder, and returns its bytes.</summary>
  public static byte[] Build(Action<PackBuilder> add) {
    var path = Path.Combine(Directory.CreateTempSubdirectory("hecate-pack-").FullName, "test.hpak");
    try {
      var builder = new PackBuilder();
      add(builder);
      builder.Save(path);
      return File.ReadAllBytes(path);
    }
    finally { Directory.Delete(Path.GetDirectoryName(path)!, true); }
  }

  /// <summary>Writes a pack with any index, even one that the builder would never make.</summary>
  public static byte[] Write(IReadOnlyCollection<PackEntry> entries, byte[] assets)
    => Write(PackIndex.Write(entries), assets);

  public static byte[] Write(byte[] index, byte[] assets) {
    byte[] known = [.. PackFormat.CreateSample(), .. index];
    return [
      .. PackFormat.Magic, .. BitConverter.GetBytes(PackFormat.VERSION),
      .. BitConverter.GetBytes(PackFormat.VertexSize),
      .. BitConverter.GetBytes(index.Length), .. SHA256.HashData(known), .. known, .. assets
    ];
  }

  /// <summary>Returns where the assets start, in a pack with these entries.</summary>
  public static long GetStart(params PackEntry[] entries)
    => PackFormat.HEADER_SIZE + PackFormat.VertexSize + PackIndex.Write(entries).Length;

  /// <summary>Returns a pack with one asset, which is always valid by itself.</summary>
  public static byte[] WriteOne(string name, PackKind kind, int first, int second, byte[] stored, int? size = null) {
    var entry = new PackEntry(name, kind, first, second, size ?? stored.Length, size is not null, 0, stored.Length,
      SHA256.HashData(stored));
    return Write([entry with { Offset = GetStart(entry) }], stored);
  }

  public static Task<PackReader> OpenAsync(byte[] content)
    => PackReader.OpenAsync(new MemoryContent(content), TestContext.Current.CancellationToken);

  private static string FindSources() {
    var directory = new DirectoryInfo(AppContext.BaseDirectory);
    while (directory is not null &&
           !File.Exists(Path.Combine(directory.FullName, "Hecate.slnx"))) directory = directory.Parent;

    return Path.Combine(directory?.FullName ?? throw new InvalidOperationException("Run inside the repository."),
      "src");
  }
}
