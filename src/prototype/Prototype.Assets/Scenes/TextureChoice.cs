// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;

namespace Prototype.Assets.Scenes;

/// <summary>Chooses which version of each texture to read, before any of them is read.</summary>
internal static class TextureChoice {
  /// <summary>Returns what chooses a format among the ones that a pack has.</summary>
  /// <param name="asked">Format that the player asked for, or null to take the smallest one that can be used.</param>
  /// <param name="isSupported">Whether the graphics card reads a format.</param>
  /// <exception cref="NotSupportedException">The player asked for a format that the graphics card does not read.</exception>
  internal static Func<IReadOnlyList<TextureFormat>, TextureFormat> Create(TextureFormat? asked,
    Predicate<TextureFormat> isSupported) {
    if (asked is { } format &&
        !isSupported(format)) {
      throw new NotSupportedException(
        $"This graphics card does not read {format}. Without --texture, the showcase chooses a format that it reads.");
    }

    var wanted = asked ?? (isSupported(TextureFormat.Bc7Srgb) ? TextureFormat.Bc7Srgb : TextureFormat.Rgba8Srgb);
    // Small textures only have the version that every graphics card reads.
    return available => available.Contains(wanted) ? wanted : TextureFormat.Rgba8Srgb;
  }
}
