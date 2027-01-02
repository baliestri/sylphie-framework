// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;
using Hecate.Input;
using Hecate.UI;
using FontAtlas = Hecate.UI.Atlas;

namespace Prototype.Assets.Interface;

/// <summary>How the interface looks. Its font and its images come from memory, and not from files beside the program.</summary>
internal static class ShowcaseTheme {
  private const string FONT = "interface/font";
  private readonly static FontFace _body = new(FONT, 21);
  private readonly static FontFace _title = new(FONT, 28);
  private readonly static FontFace _small = new(FONT, 17);

  /// <summary>Space between the panel and the edges of the window.</summary>
  public static Style Margin { get; } = new() { Padding = 24 };

  /// <summary>Area behind the controls.</summary>
  public static Style Panel { get; } = new() {
    Background = Fill.Color(0x1B202C, 14), Padding = 20, TextColor = 0xF2F4F8, Font = _body
  };

  /// <summary>Name of the panel.</summary>
  public static Style Title { get; } = new() { Font = _title };

  /// <summary>Text that explains.</summary>
  public static Style Caption { get; } = new() { TextColor = 0x9AA3B8 };

  /// <summary>Small text that explains.</summary>
  public static Style Detail { get; } = new() { Font = _small, TextColor = 0x9AA3B8 };

  /// <summary>What went wrong.</summary>
  public static Style Error { get; } = new() { TextColor = 0xFF9C8A };

  /// <summary>Button, which stays marked while it is the current choice.</summary>
  public static Style Button { get; } = new() {
    Background = Fill.Color(0x38415A, 8), Padding = new Padding(12, 8), Motion = Motion.Smooth(0.1f),
    Selected = new StyleVariation { Background = Fill.Color(0x4F74D9, 8) },
    Hovered = new StyleVariation { Background = Fill.Color(0x5B688E, 8) },
    Focused = new StyleVariation { Outline = new Outline(0xF0C460, 3) },
    Pressed = new StyleVariation { Background = Fill.Color(0xD29A3C, 8), TextColor = 0x20242F }
  };

  /// <summary>How much of a scene is ready.</summary>
  public static ProgressStyle Progress { get; } = new() {
    Track = new Style { Background = Fill.Color(0x0C0F16, 4) },
    Fill = new Style { Background = Fill.Color(0x4F74D9, 4) },
    Thickness = 8
  };

  /// <summary>Paths of the images that the atlas asks for.</summary>
  public static IEnumerable<string> Pictures => PromptSymbols.Default.Images.Select(image => image.Path);

  /// <summary>Creates the atlas with what was loaded. It draws the font again for each height of the window.</summary>
  public static FontAtlas CreateAtlas(InterfaceFiles files)
    => new([_body, _title, _small], PromptSymbols.Default.Images,
      (face, size) => FontLoader.Read(files.Font, face.Path, size), image => files.Pictures[image.Path]);

  /// <summary>Returns how to show what to press.</summary>
  /// <param name="getLabel">Names the keys and the buttons.</param>
  public static InputPrompts CreatePrompts(Func<ButtonBinding, GamepadFamily, string> getLabel) {
    var cap = new Style { Background = Fill.Color(0x38415A, 6), Padding = new Padding(8, 3), TextColor = 0xF2F4F8 };
    return new InputPrompts(getLabel) { Key = cap, Button = cap };
  }
}
