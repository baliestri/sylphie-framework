// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;
using Prototype.Assets.Format;

namespace Prototype.Assets.Tests;

/// <summary>What an index says is checked before anything is allocated or read because of it.</summary>
public sealed class PackIndexTests {
  private readonly static PackEntry _valid = new("first", PackKind.Font, 0, 0, 10, false, 0, 10, new byte[32]);

  [Fact]
  public async Task AcceptsAssetsThatTouchEachOther() {
    var start = Packs.GetStart(_valid, _valid);
    await Packs.OpenAsync(Packs.Write([
      _valid with { Offset = start + 10 }, _valid with { Name = "other", Offset = start }
    ], new byte[20]));
  }

  [Fact]
  public async Task RefusesAssetsThatAreOneOverTheOther() {
    var start = Packs.GetStart(_valid, _valid);
    await Refuse([_valid with { Offset = start + 9 }, _valid with { Name = "other", Offset = start }], new byte[20],
      "'first' is over 'other'");
  }

  [Fact]
  public async Task RefusesTwoAssetsWithTheSameNameAndKind() {
    var start = Packs.GetStart(_valid, _valid);
    await Refuse([_valid with { Offset = start }, _valid with { Offset = start + 10 }], new byte[20],
      "'first' is there twice");
  }

  [Theory]
  [InlineData(0)]
  [InlineData(PackFormat.HEADER_SIZE)]
  [InlineData(-1)]
  [InlineData(long.MinValue)]
  [InlineData(long.MaxValue)]
  [InlineData(long.MaxValue - 9)]
  public async Task RefusesAnAssetOutOfItsPart(long offset)
    => await Refuse([_valid with { Offset = offset }], new byte[10], "not inside the part");

  [Theory]
  [InlineData((byte)PackKind.Font, 1, 0, 10)] // A font has no measures.
  [InlineData((byte)PackKind.Scene, 0, 1, 10)]
  [InlineData((byte)PackKind.Mesh, 1, 3, 59)] // 48 of the vertex, and 12 of the indices.
  [InlineData((byte)PackKind.Mesh, 1, 2, 56)] // Not a triangle.
  [InlineData((byte)PackKind.Mesh, 0, 3, 12)]
  [InlineData((byte)PackKind.Mesh, -1, 3, 10)]
  [InlineData((byte)PackKind.Mesh, int.MaxValue, 3, 10)]
  [InlineData((byte)PackKind.TextureRgba8, 2, 2, 15)]
  [InlineData((byte)PackKind.TextureRgba8, 0, 2, 10)]
  [InlineData((byte)PackKind.TextureRgba8, 65536, 65536, 0)] // Its size is 0 in 32 bits.
  [InlineData((byte)PackKind.TextureBc7, 6, 4, 24)] // Not a whole block.
  [InlineData((byte)PackKind.TextureBc7, 4, 4, 64)]
  [InlineData((byte)PackKind.Picture, 16385, 1, 65540)]
  [InlineData(0, 0, 0, 10)]
  [InlineData(77, 0, 0, 10)]
  public async Task RefusesMeasuresThatAreNotOfTheKind(byte kind, int first, int second, int size) {
    var entry = _valid with { Kind = (PackKind)kind, First = first, Second = second, Size = size, StoredSize = size };
    await Refuse([entry with { Offset = Packs.GetStart(entry) }], new byte[size], "'first' is not valid");
  }

  /// <summary>A few bytes that say that they are many.</summary>
  [Fact]
  public async Task RefusesMoreThanTheLimitOfAnAsset() {
    var entry = _valid with { Size = PackFormat.MOST_ASSET_BYTES + 1, IsCompressed = true };
    await Refuse([entry with { Offset = Packs.GetStart(entry) }], new byte[10], "the most is");
  }

  [Theory]
  [InlineData(10, 0, false)]
  [InlineData(10, -1, false)]
  [InlineData(10, 9, false)] // What is not compressed has the same size.
  [InlineData(10, 10, true)] // And what is compressed is smaller.
  [InlineData(0, 0, false)]
  [InlineData(-5, -5, false)]
  public async Task RefusesSizesThatCannotBe(int size, int stored, bool isCompressed) {
    var entry = _valid with { Size = size, StoredSize = stored, IsCompressed = isCompressed };
    await Refuse([entry with { Offset = Packs.GetStart(entry) }], new byte[10], "'first' is not valid");
  }

  [Fact]
  public async Task RefusesAnAssetWithoutAName() {
    var entry = _valid with { Name = "" };
    await Refuse([entry with { Offset = Packs.GetStart(entry) }], new byte[10], "no name");
  }

  [Theory]
  [InlineData(-1)]
  [InlineData(2)]
  [InlineData(int.MaxValue)]
  public async Task RefusesACountThatTheIndexCannotHave(int count) {
    var index = PackIndex.Write([_valid]);
    BitConverter.GetBytes(count).CopyTo(index, 0);
    await Refuse(Packs.Write(index, new byte[10]), "");
  }

  [Fact]
  public async Task RefusesAnIndexWithSomethingAfterItsAssets() {
    var index = PackIndex.Write([_valid with { Offset = Packs.GetStart(_valid) + 1 }]);
    await Refuse(Packs.Write([.. index, 0], new byte[10]), "more than its assets");
  }

  private static Task Refuse(PackEntry[] entries, byte[] assets, string reason)
    => Refuse(Packs.Write(entries, assets), reason);

  private static async Task Refuse(byte[] pack, string reason) {
    var error = await Assert.ThrowsAsync<AssetException>(() => Packs.OpenAsync(pack)).ConfigureAwait(true);
    Assert.Contains(reason, error.Message, StringComparison.Ordinal);
  }
}
