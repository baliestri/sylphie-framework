// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using Hecate.Assets;
using Prototype.Assets.Scenes;

namespace Prototype.Assets;

/// <summary>What the command line asks for.</summary>
internal sealed record Options {
  /// <summary>Name of the first scene.</summary>
  public string Scene { get; private init; } = SceneDetails.All[0].Name;

  /// <summary>Directory with the original files, or null to use the pack.</summary>
  public string? Originals { get; private init; }

  /// <summary>Format of the textures that have it, or null to let the showcase choose.</summary>
  public TextureFormat? Texture { get; private init; }

  /// <summary>File to write an image to, without showing the window, or null.</summary>
  public string? Capture { get; private init; }

  /// <summary>Whether the captured image has the panel, whose times are different in each one.</summary>
  public bool HasPanel { get; private init; }

  public int Width { get; private init; } = 1920;
  public int Height { get; private init; } = 1080;

  /// <summary>How many times to load each scene to measure it, or null to play.</summary>
  public int? Measure { get; private init; }

  private bool UsesOriginals { get; init; }

  /// <exception cref="FormatException">An option is unknown, or its value is not valid, or two do not go together.</exception>
  public static Options Parse(ReadOnlySpan<string> arguments) {
    if (arguments.Length % 2 != 0) { throw new FormatException($"{arguments[^1]}: it needs a value."); }

    var options = new Options();
    for (var index = 0; index < arguments.Length; index += 2)
      options = options.With(arguments[index], arguments[index + 1]);

    return options switch {
      { UsesOriginals: true, Originals: null } => throw new FormatException(
        "--source files: it also needs --originals, with the src directory of the repository."),
      { UsesOriginals: false, Originals: not null } => throw new FormatException(
        "--originals: only --source files uses it."),
      { UsesOriginals: true, Texture: TextureFormat.Bc7Srgb } => throw new FormatException(
        "--texture bc7: the original files have no such textures. Use the pack."),
      { Capture: not null, Measure: not null } =>
        throw new FormatException("--measure: it does not go with --capture."),
      { Capture: null, HasPanel: true } => throw new FormatException("--panel: only --capture uses it."),
      var _ => options
    };
  }

  private Options With(string name, string value)
    => name switch {
      "--scene" when SceneDetails.All.Any(scene => string.Equals(scene.Name, value, StringComparison.Ordinal)) =>
        this with { Scene = value },
      "--scene" => throw new FormatException(
        $"{name}: '{value}' should be {string.Join(" or ", SceneDetails.All.Select(scene => scene.Name))}."),
      "--source" => this with { UsesOriginals = ReadChoice(name, value, "files", "pack") },
      "--originals" => this with { Originals = value },
      "--texture" => this with {
        Texture = ReadChoice(name, value, "bc7", "rgba8") ? TextureFormat.Bc7Srgb : TextureFormat.Rgba8Srgb
      },
      "--capture" => this with { Capture = value },
      "--panel" => this with { HasPanel = ReadChoice(name, value, "on", "off") },
      "--size" when value.Split('x') is [var width, var height] =>
        this with { Width = ReadCount(name, width), Height = ReadCount(name, height) },
      "--size" => throw new FormatException($"{name}: '{value}' is not a size, such as 1920x1080."),
      "--measure" => this with { Measure = ReadCount(name, value) },
      var _ => throw new FormatException($"{name}: unknown option.")
    };

  private static int ReadCount(string name, string value)
    => int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var count) && count > 0
      ? count
      : throw new FormatException($"{name}: '{value}' is not a number above 0.");

  private static bool ReadChoice(string name, string value, string yes, string no)
    => string.Equals(value, yes, StringComparison.Ordinal) || (string.Equals(value, no, StringComparison.Ordinal)
      ? false
      : throw new FormatException($"{name}: '{value}' should be {yes} or {no}."));
}
