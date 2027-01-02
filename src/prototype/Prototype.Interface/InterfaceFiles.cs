// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;
using Hecate.UI;

namespace Prototype.Interface;

/// <summary>The font, the pictures, and the symbols of the showcase, which are read while the window opens.</summary>
public sealed class InterfaceFiles {
  private readonly Dictionary<string, Asset<byte[]>> _fonts;
  private readonly Dictionary<string, Asset<ImageData>> _images;
  private readonly AssetSet _set = new(ReadAsync);

  /// <summary>Chooses the files, each one once.</summary>
  public InterfaceFiles() {
    // The characters are only drawn by the atlas, because their size follows the window.
    _fonts = ShowcaseTheme.Fonts.Select(font => font.Path).Distinct(StringComparer.Ordinal)
      .ToDictionary(path => path, path => _set.Add(path, (content, _) => content), StringComparer.Ordinal);
    _images = ShowcaseTheme.Images.Select(image => image.Path).Distinct(StringComparer.Ordinal)
      .ToDictionary(path => path, path => _set.Add(path, ImageLoader.Read), StringComparer.Ordinal);
  }

  /// <summary>Reads the files and decodes the images, outside the thread that calls it.</summary>
  /// <param name="stop">Cancels what was not read yet.</param>
  public Task LoadAsync(CancellationToken stop = default)
    => _set.LoadAsync(stop);

  /// <summary>Creates the atlas, after the files are loaded.</summary>
  public Atlas CreateAtlas()
    => new(ShowcaseTheme.Fonts, ShowcaseTheme.Images,
      (face, size) => FontLoader.Read(_fonts[face.Path].Value, face.Path, size), image => _images[image.Path].Value);

  /// <summary>Reads a file that is beside the program. A game could look for the same name in a pack.</summary>
  private static async ValueTask<byte[]> ReadAsync(string path, CancellationToken stop)
    => await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, path), stop).ConfigureAwait(false);
}
