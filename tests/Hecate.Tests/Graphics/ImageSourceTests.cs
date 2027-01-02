// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;
using Hecate.Graphics;

namespace Hecate.Tests.Graphics;

public sealed class ImageSourceTests {
  private const int PITCH = ImageUploadPlan.ROW_ALIGNMENT;

  [Theory]
  [InlineData(0, 1, 0)]
  [InlineData(1, 0, 0)]
  [InlineData(-1, -1, 4)]
  [InlineData(ImageSource.GREATEST_SIDE + 1, 1, (ImageSource.GREATEST_SIDE + 1) * 4)]
  [InlineData(1, ImageSource.GREATEST_SIDE + 1, (ImageSource.GREATEST_SIDE + 1) * 4)]
  [InlineData(2, 2, 15)]
  [InlineData(2, 2, 17)]
  [InlineData(65536, 65536, 0)] // The bytes would be 0 in 32 bits.
  public void RefusesASizeThatIsNotValid(int width, int height, int bytes) {
    var pixels = new byte[bytes];
    Assert.Throws<ArgumentOutOfRangeException>("image",
      () => ImageSource.Create(new ImageData(width, height, pixels), ImageFilter.Linear, "image"));
    Assert.Throws<ArgumentOutOfRangeException>("images",
      () => ImageSource.Create(new ModelImage(width, height, pixels, ImageFilter.Linear), "images"));
  }

  [Fact]
  public void RefusesAFilterThatDoesNotExist() {
    const ImageFilter UNKNOWN = (ImageFilter)7;
    Assert.Throws<ArgumentOutOfRangeException>("image",
      () => ImageSource.Create(new ImageData(1, 1, new byte[4]), UNKNOWN, "image"));
    Assert.Throws<ArgumentOutOfRangeException>("image",
      () => ImageSource.Create(new ModelImage(1, 1, new byte[4], UNKNOWN), "image"));
  }

  [Fact]
  public void RefusesWhatIsNull() {
    Assert.Throws<ArgumentNullException>("image",
      () => ImageSource.Create(null!, ImageFilter.Linear, "image"));
    Assert.Throws<ArgumentNullException>("image", () => ImageSource.Create(null!, "image"));
    Assert.Throws<ArgumentNullException>("image",
      () => ImageSource.Create(new ImageData(1, 1, null!), ImageFilter.Linear, "image"));
    Assert.Throws<ArgumentNullException>("image",
      () => ImageSource.Create(new ModelImage(1, 1, null!, ImageFilter.Linear), "image"));
  }

  [Fact]
  public void TheWidestImageHasARowInTheLeastStep() {
    var image = ImageSource.Create(
      new ImageData(ImageSource.GREATEST_SIDE, 1, new byte[ImageSource.GREATEST_SIDE * 4]), ImageFilter.Linear,
      "image");
    Assert.Equal(ImageUpload.LEAST_BYTES_PER_FRAME, image.Rows.RowSize);
  }

  /// <summary>What a plan divides, put together again, is the whole image, and nothing else changes.</summary>
  /// <param name="width">Width of the image, which does not complete a row.</param>
  /// <param name="isMultiplied">Whether the colors are multiplied by the alpha.</param>
  [Theory]
  [InlineData(1, true)]
  [InlineData(61, true)]
  [InlineData(61, false)]
  public void WritesEachRowInItsPlace(int width, bool isMultiplied) {
    const int HEIGHT = 7;
    const byte UNTOUCHED = 171;
    var pixels = new byte[width * HEIGHT * 4];
    for (var index = 0; index < pixels.Length; index++) pixels[index] = (byte)(index * 31);

    var image = isMultiplied
      ? ImageSource.Create(new ImageData(width, HEIGHT, pixels), ImageFilter.Linear, "image")
      : ImageSource.Create(new ModelImage(width, HEIGHT, pixels, ImageFilter.Linear), "image");
    var target = new byte[PITCH * HEIGHT];
    Array.Fill(target, UNTOUCHED);
    image.Write(0, 2, target, PITCH);
    image.Write(2, 4, target.AsSpan(2 * PITCH), PITCH);
    image.Write(6, 1, target.AsSpan(6 * PITCH), PITCH);
    var expected = new byte[pixels.Length];
    SceneImage.Encode(pixels, expected, isMultiplied);
    for (var row = 0; row < HEIGHT; row++) {
      var written = target.AsSpan(row * PITCH, PITCH);
      Assert.Equal(expected.AsSpan(row * width * 4, width * 4), written[..(width * 4)]);
      Assert.Equal(-1, written[(width * 4)..].IndexOfAnyExcept(UNTOUCHED));
    }
  }

  [Fact]
  public void WritingAllocatesNothing() {
    var image = ImageSource.Create(new ImageData(256, 64, new byte[256 * 64 * 4]), ImageFilter.Linear, "image");
    var target = new byte[1024 * 64];
    Assert.Equal(0, Garbage.Measure(() => image.Write(0, 64, target, 1024)));
  }

  [Theory]
  [InlineData(TextureFormat.Rgba8Srgb, 0, 4, 0, "from 1 to 16384")]
  [InlineData(TextureFormat.Rgba8Srgb, 16385, 1, 16385 * 4, "from 1 to 16384")]
  [InlineData(TextureFormat.Rgba8Srgb, 3, 5, 59, "has 60 bytes, and not 59")]
  [InlineData(TextureFormat.Bc7Srgb, 4, 0, 0, "from 1 to 16384")]
  [InlineData(TextureFormat.Bc7Srgb, 4, 16388, 16388 * 4, "from 1 to 16384")]
  [InlineData(TextureFormat.Bc7Srgb, 6, 8, 64, "multiples of 4")]
  [InlineData(TextureFormat.Bc7Srgb, 8, 6, 64, "multiples of 4")]
  [InlineData(TextureFormat.Bc7Srgb, 8, 8, 63, "has 64 bytes, and not 63")]
  [InlineData(TextureFormat.Bc7Srgb, 8, 8, 256, "has 64 bytes, and not 256")] // As if it were not compressed.
  public void RefusesAPreparedTextureThatIsNotValid(TextureFormat format, int width, int height, int bytes,
    string reason) {
    var error = Assert.Throws<ArgumentOutOfRangeException>("texture",
      () => Prepare(new TextureData(width, height, format, new byte[bytes])));
    Assert.Contains(reason, error.Message, StringComparison.Ordinal);
  }

  [Fact]
  public void RefusesAPreparedTextureWithoutWhatItNeeds() {
    Assert.Throws<ArgumentNullException>("texture", () => Prepare(null!));
    Assert.Throws<ArgumentNullException>("texture",
      () => Prepare(new TextureData(4, 4, TextureFormat.Bc7Srgb, null!)));
    Assert.Throws<ArgumentOutOfRangeException>("texture",
      () => Prepare(new TextureData(4, 4, (TextureFormat)7, new byte[16])));
    Assert.Throws<ArgumentOutOfRangeException>("texture",
      () => ImageSource.Create(new TextureData(1, 1, TextureFormat.Rgba8Srgb, new byte[4]), (ImageFilter)7,
        _ => true, "texture"));
  }

  [Fact]
  public void RefusesAFormatThatTheGraphicsCardDoesNotRead() {
    var texture = new TextureData(4, 4, TextureFormat.Bc7Srgb, new byte[16]);
    var error = Assert.Throws<NotSupportedException>(() => ImageSource.Create(texture, ImageFilter.Linear,
      format => format != TextureFormat.Bc7Srgb, "texture"));
    Assert.Contains("Bc7Srgb", error.Message, StringComparison.Ordinal);
    Assert.Contains("GpuDevice.Supports", error.Message, StringComparison.Ordinal);
  }

  /// <summary>The bytes of a prepared texture are never changed or expanded, whatever they are.</summary>
  /// <param name="format">How the texture has its pixels.</param>
  /// <param name="rowSize">Bytes of each row of pixels or of blocks.</param>
  /// <param name="rows">How many rows there are.</param>
  [Theory]
  [InlineData(TextureFormat.Rgba8Srgb, 48, 20)]
  [InlineData(TextureFormat.Bc7Srgb, 48, 5)]
  public void SendsThePreparedBytesAsTheyAre(TextureFormat format, int rowSize, int rows) {
    var content = new byte[rowSize * rows];
    for (var index = 0; index < content.Length; index++) content[index] = (byte)(index * 31 + 7);

    var source = Prepare(new TextureData(12, 20, format, content));
    Assert.Equal((new ImageRows(rowSize, rows), 12, 20), (source.Rows, source.Width, source.Height));
    var plan = new ImageUploadPlan([source.Rows], ImageUploadPlan.LEAST_LIMIT);
    List<byte> sent = [];
    while (!plan.IsComplete)
      foreach (var part in plan.Next()) {
        var target = new byte[PITCH * part.Rows];
        source.Write(part.Row, part.Rows, target, PITCH);
        for (var row = 0; row < part.Rows; row++) sent.AddRange(target.AsSpan(row * PITCH, rowSize));
      }

    Assert.Equal(content, sent);
  }

  /// <summary>A step has whole rows of blocks, even the least one with the widest texture.</summary>
  [Fact]
  public void TheWidestCompressedTextureHasARowInTheLeastStep() {
    const int SIDE = ImageSource.GREATEST_SIDE;
    var source = Prepare(new TextureData(SIDE, 8, TextureFormat.Bc7Srgb, new byte[SIDE * 8]));
    Assert.Equal(new ImageRows(ImageUpload.LEAST_BYTES_PER_FRAME, 2), source.Rows);
  }

  /// <summary>What a texture without conversion gives is what an image gives after its own.</summary>
  /// <param name="isMultiplied">Whether the colors of the image are multiplied by the alpha.</param>
  [Theory]
  [InlineData(true)]
  [InlineData(false)]
  public void ATextureThatFollowsTheContractIsTheSameAsItsImage(bool isMultiplied) {
    // Every color with every alpha.
    var pixels = new byte[256 * 256 * 4];
    for (var index = 0; index < 256 * 256; index++) {
      var (alpha, color) = Math.DivRem(index, 256);
      var value = (byte)(isMultiplied ? (color * alpha + 127) / 255 : color);
      pixels.AsSpan(index * 4, 3).Fill(value);
      pixels[index * 4 + 3] = (byte)alpha;
    }

    var image = isMultiplied
      ? ImageSource.Create(new ImageData(256, 256, pixels), ImageFilter.Linear, "image")
      : ImageSource.Create(new ModelImage(256, 256, pixels, ImageFilter.Linear), "image");
    var expected = new byte[pixels.Length];
    image.Write(0, 256, expected, 1024);
    var found = new byte[pixels.Length];
    Prepare(new TextureData(256, 256, TextureFormat.Rgba8Srgb, expected)).Write(0, 256, found, 1024);
    Assert.Equal(expected, found);
  }

  [Fact]
  public void WritingAPreparedTextureAllocatesNothing() {
    var source = Prepare(new TextureData(256, 64, TextureFormat.Bc7Srgb, new byte[256 * 64]));
    var target = new byte[1024 * 16];
    Assert.Equal(0, Garbage.Measure(() => source.Write(0, 16, target, 1024)));
  }

  private static ImageSource Prepare(TextureData texture)
    => ImageSource.Create(texture, ImageFilter.Linear, _ => true, "texture");
}
