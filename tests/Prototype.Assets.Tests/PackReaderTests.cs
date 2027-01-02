// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Hecate.Assets;
using Prototype.Assets.Format;
using Prototype.Assets.Packs;

namespace Prototype.Assets.Tests;

public sealed class PackReaderTests {
  private static CancellationToken Stop => TestContext.Current.CancellationToken;

  [Fact]
  public async Task ReadsOnlyTheBytesOfTheAssetThatWasAskedFor() {
    var content = new MemoryContent(Packs.Build(builder => builder.AddModel("scene", Packs.CreateModel())));
    var reader = await PackReader.OpenAsync(content, Stop);
    var entry = reader.Find("scene/meshes/1", PackKind.Mesh);
    content.Reads.Clear();
    var mesh = await reader.LoadMeshAsync(entry.Name, Stop);
    Assert.Equal([(entry.Offset, entry.StoredSize)], content.Reads);
    Assert.True(entry.IsCompressed);
    Assert.Equal(Packs.CreateModel().Meshes[1].Vertices, mesh.Vertices);
  }

  [Fact]
  public async Task ReadsWhatWasNotWorthCompressing() {
    var noise = new byte[64 * 4];
    new Random(5).NextBytes(noise);
    var reader = await Packs.OpenAsync(Packs.WriteOne("noise", PackKind.Picture, 8, 8, noise));
    var image = await reader.LoadPictureAsync("noise", Stop);
    Assert.Equal((8, 8), (image.Width, image.Height));
    Assert.Equal(noise, image.Pixels);
  }

  [Fact]
  public async Task AMissingAssetSaysItsNameAndKind() {
    var reader = await Packs.OpenAsync(Packs.WriteOne("a", PackKind.Font, 0, 0, [1]));
    var error = Assert.Throws<AssetException>(() => reader.Find("b", PackKind.Font));
    Assert.Equal("The pack has no 'b' of the kind Font.", error.Message);
    Assert.Throws<AssetException>(() => reader.Find("a", PackKind.Mesh));
  }

  [Theory]
  [InlineData(0, "not a pack")]
  [InlineData(4, "has the version")]
  [InlineData(8, "vertices are not the ones")]
  [InlineData(14, "size of the index")]
  [InlineData(20, "index is damaged")]
  [InlineData(PackFormat.HEADER_SIZE + 2, "index is damaged")]
  [InlineData(PackFormat.HEADER_SIZE + 60, "index is damaged")]
  public async Task RefusesADamagedStart(int place, string reason) {
    var pack = Packs.WriteOne("a", PackKind.Font, 0, 0, [1, 2, 3]);
    pack[place] ^= 0x55;
    await Refuse(pack, reason);
  }

  /// <summary>As when a field of the vertex changes its place, and the size stays the same.</summary>
  [Fact]
  public async Task RefusesVerticesWithAnotherOrder() {
    var pack = Packs.WriteOne("a", PackKind.Font, 0, 0, [1, 2, 3]);
    var sample = pack.AsSpan(PackFormat.HEADER_SIZE, PackFormat.VertexSize);
    var (normal, color) = (sample[12..16].ToArray(), sample[24..28].ToArray());
    color.CopyTo(sample[12..]);
    normal.CopyTo(sample[24..]);
    var size = BitConverter.ToInt32(pack, 12);
    SHA256.HashData(pack.AsSpan(PackFormat.HEADER_SIZE, PackFormat.VertexSize + size)).CopyTo(pack, 16);
    await Refuse(pack, "vertices are not the ones");
  }

  [Theory]
  [InlineData(0)]
  [InlineData(20)]
  [InlineData(PackFormat.HEADER_SIZE)]
  [InlineData(PackFormat.HEADER_SIZE + 70)]
  public async Task RefusesAFileThatEndsInTheIndex(int length)
    => await Refuse(Packs.WriteOne("a", PackKind.Font, 0, 0, [1, 2, 3])[..length], "");

  [Fact]
  public async Task RefusesAFileWithoutTheEndOfItsAssets()
    => await Refuse(Packs.WriteOne("a", PackKind.Font, 0, 0, [1, 2, 3])[..^1], "'a' is not valid");

  [Fact]
  public async Task RefusesAnAssetWithAnyBitChanged() {
    var pack = Packs.WriteOne("some/font", PackKind.Font, 0, 0, [1, 2, 3]);
    pack[^2] ^= 1;
    var reader = await Packs.OpenAsync(pack);
    var error = await Assert.ThrowsAsync<AssetException>(() => reader.LoadFontAsync("some/font", Stop).AsTask());
    Assert.Equal("Cannot read 'some/font' from the pack: It is damaged.", error.Message);
  }

  [Theory]
  [InlineData(99, "has less than it says")]
  [InlineData(101, "has more than it says")]
  public async Task RefusesAnotherSizeThanTheOneOfTheIndex(int real, string reason) {
    var reader = await Packs.OpenAsync(Packs.WriteOne("a", PackKind.Font, 0, 0, Compress(new byte[real]), 100));
    await Refuse(() => reader.LoadFontAsync("a", Stop).AsTask(), reason);
  }

  [Fact]
  public async Task RefusesBytesAfterTheCompressedOnes() {
    var reader =
      await Packs.OpenAsync(Packs.WriteOne("a", PackKind.Font, 0, 0, [.. Compress(new byte[100]), 7], 100));
    await Refuse(() => reader.LoadFontAsync("a", Stop).AsTask(), "has more than it says");
  }

  [Fact]
  public async Task RefusesWhatCannotBeDecompressed() {
    var noise = new byte[50];
    new Random(3).NextBytes(noise);
    var reader = await Packs.OpenAsync(Packs.WriteOne("a", PackKind.Font, 0, 0, noise, 100));
    await Refuse(() => reader.LoadFontAsync("a", Stop).AsTask(), "Cannot read 'a'");
  }

  [Fact]
  public async Task RefusesAnIndexOfAVertexThatDoesNotExist() {
    var mesh = Packs.CreateMesh("a", 3);
    byte[] content = [.. MemoryMarshal.AsBytes(mesh.Vertices), .. MemoryMarshal.AsBytes<uint>([0, 1, 3])];
    var reader = await Packs.OpenAsync(Packs.WriteOne("a", PackKind.Mesh, 3, 3, content));
    await Refuse(() => reader.LoadMeshAsync("a", Stop).AsTask(), "It uses the vertex 3, and has 3.");
  }

  [Fact]
  public async Task StopsWhenItIsCancelled() {
    var reader = await Packs.OpenAsync(Packs.WriteOne("a", PackKind.Font, 0, 0, [1]));
    await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
      reader.LoadFontAsync("a", new CancellationToken(true)).AsTask());
  }

  [Fact]
  public async Task ReadsFromTheDisk() {
    var path = Path.GetTempFileName();
    try {
      await File.WriteAllBytesAsync(path, Packs.WriteOne("a", PackKind.Font, 0, 0, [4, 5, 6]), Stop);
      using var file = new PackFile(path);
      var reader = await PackReader.OpenAsync(file, Stop);
      Assert.Equal([4, 5, 6], await reader.LoadFontAsync("a", Stop));
      await Assert.ThrowsAsync<EndOfStreamException>(() => file.ReadAsync(file.Length - 1, new byte[2], Stop).AsTask());
    }
    finally { File.Delete(path); }
  }

  private static byte[] Compress(byte[] content) {
    using var target = new MemoryStream();
    using (var compressor = new BrotliStream(target, CompressionLevel.Optimal, true)) {
      compressor.Write(content);
    }

    return target.ToArray();
  }

  private static Task Refuse(byte[] pack, string reason)
    => Refuse(() => Packs.OpenAsync(pack), reason);

  private static async Task Refuse(Func<Task> read, string reason) {
    var error = await Assert.ThrowsAsync<AssetException>(read).ConfigureAwait(true);
    Assert.Contains(reason, error.Message, StringComparison.Ordinal);
  }
}
