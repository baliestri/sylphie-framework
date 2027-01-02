// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;

namespace Hecate.Graphics;

/// <summary>An image that is valid for the scene, whatever it came from.</summary>
internal sealed class ImageSource {
  /// <summary>Most pixels of each side, which Direct3D 12 accepts.</summary>
  internal const int GREATEST_SIDE = 16384;

  private readonly byte[] _content;
  private readonly bool? _isMultiplied;

  /// <param name="width">Width in pixels.</param>
  /// <param name="height">Height in pixels.</param>
  /// <param name="content">The pixels, or the blocks.</param>
  /// <param name="layout">How the content is, and how the GPU has it.</param>
  /// <param name="filter">How the image is stretched.</param>
  /// <param name="isMultiplied">Whether the colors are multiplied by the alpha, or null when nothing is converted.</param>
  /// <param name="parameter">Name of the parameter, for the errors.</param>
  private ImageSource(int width, int height, byte[] content, TextureLayout layout, ImageFilter filter,
    bool? isMultiplied, string parameter) {
    if (filter is not (ImageFilter.Linear or ImageFilter.Nearest)) {
      throw new ArgumentOutOfRangeException(parameter, filter, "There is no such filter.");
    }

    if (width is < 1 or > GREATEST_SIDE ||
        height is < 1 or > GREATEST_SIDE) {
      throw new ArgumentOutOfRangeException(parameter,
        $"The image has {width} x {height} pixels, and each side must have from 1 to {GREATEST_SIDE}.");
    }

    var side = layout.BlockSide;
    if (width % side != 0 ||
        height % side != 0) {
      throw new ArgumentOutOfRangeException(parameter,
        $"The texture has {width} x {height} pixels, and this format needs sides that are multiples of {side}.");
    }

    var size = layout.GetRows(width, height).Size;
    if (content.Length != size) {
      throw new ArgumentOutOfRangeException(parameter,
        $"An image of {width} x {height} pixels has {size} bytes, and not {content.Length}.");
    }

    (Width, Height, Layout, Filter) = (width, height, layout, filter);
    (_content, _isMultiplied) = (content, isMultiplied);
  }

  internal int Width { get; }
  internal int Height { get; }
  internal TextureLayout Layout { get; }
  internal ImageFilter Filter { get; }

  /// <summary>The rows of pixels, or of blocks.</summary>
  internal ImageRows Rows => Layout.GetRows(Width, Height);

  /// <exception cref="ArgumentOutOfRangeException">The size, the number of pixels, or the filter is not valid.</exception>
  internal static ImageSource Create(ImageData image, ImageFilter filter, string parameter) {
    ArgumentNullException.ThrowIfNull(image, parameter);
    ArgumentNullException.ThrowIfNull(image.Pixels, parameter);
    return new ImageSource(image.Width, image.Height, image.Pixels, TextureLayout.Rgba8, filter, true, parameter);
  }

  /// <inheritdoc cref="Create(ImageData, ImageFilter, string)" />
  internal static ImageSource Create(ModelImage image, string parameter) {
    ArgumentNullException.ThrowIfNull(image, parameter);
    ArgumentNullException.ThrowIfNull(image.Pixels, parameter);
    return new ImageSource(image.Width, image.Height, image.Pixels, TextureLayout.Rgba8, image.Filter, false,
      parameter);
  }

  /// <summary>Takes a texture that is ready for the GPU.</summary>
  /// <param name="texture">Texture to send.</param>
  /// <param name="filter">How it is stretched.</param>
  /// <param name="isSupported">Whether the graphics card reads a format.</param>
  /// <param name="parameter">Name of the parameter, for the errors.</param>
  /// <exception cref="ArgumentOutOfRangeException">
  ///   The size, the number of bytes, the format, or the filter is not valid.
  /// </exception>
  /// <exception cref="NotSupportedException">The graphics card does not read the format.</exception>
  internal static ImageSource Create(TextureData texture, ImageFilter filter, Predicate<TextureFormat> isSupported,
    string parameter) {
    ArgumentNullException.ThrowIfNull(texture, parameter);
    ArgumentNullException.ThrowIfNull(texture.Content, parameter);
    var layout = TextureLayout.Get(texture.Format, parameter);
    var source = new ImageSource(texture.Width, texture.Height, texture.Content, layout, filter, null, parameter);
    return isSupported(texture.Format)
      ? source
      : throw new NotSupportedException(
        $"The graphics card does not read {texture.Format}. Ask GpuDevice.Supports, and load another version.");
  }

  /// <summary>Writes rows as the GPU reads them, each one at a multiple of the pitch.</summary>
  /// <param name="row">First row, of pixels or of blocks.</param>
  /// <param name="rows">Number of rows.</param>
  /// <param name="target">Where they go. What completes each row does not change.</param>
  /// <param name="pitch">Bytes from the start of a row to the start of the next one.</param>
  internal void Write(int row, int rows, Span<byte> target, int pitch) {
    var size = Rows.RowSize;
    for (var index = 0; index < rows; index++) {
      var from = _content.AsSpan((row + index) * size, size);
      var to = target.Slice(index * pitch, size);
      if (_isMultiplied is { } isMultiplied) { SceneImage.Encode(from, to, isMultiplied); }
      else { from.CopyTo(to); }
    }
  }
}
