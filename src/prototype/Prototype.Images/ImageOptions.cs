// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using System.Runtime.InteropServices;
using Hecate.Assets;

namespace Prototype.Images;

/// <summary>What was asked for on the command line.</summary>
/// <param name="Width">Width of the window or of the capture, in pixels.</param>
/// <param name="Height">Height of the window or of the capture, in pixels.</param>
/// <param name="Preset">What the showcase starts with.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct ImageOptions(int Width, int Height, ImagePreset Preset) {
  /// <summary>Where the light of the sky starts.</summary>
  public Sunlight Sun { get; private init; } = new(335, 42);

  /// <summary>Opacity of the images that have a mask and of the models, from 0 to 1.</summary>
  public float Opacity { get; private init; } = 1;

  /// <summary>What the plants of <see cref="ImagePreset.Many" /> have.</summary>
  public ImageCost Cost { get; private init; } = ImageCost.Shadow;

  /// <summary>
  ///   Format of the last images of <see cref="ImagePreset.Prepared" />, when the graphics card reads it. Otherwise, they
  ///   have no compression.
  /// </summary>
  public TextureFormat Texture { get; private init; } = TextureFormat.Bc7Srgb;

  /// <summary>Whether it starts with the camera with perspective.</summary>
  public bool HasPerspective { get; private init; }

  /// <summary>Quarter turns that the camera starts with.</summary>
  public int Turns { get; private init; }

  /// <summary>How much the camera starts zoomed in, or out when it is negative.</summary>
  public int Zoom { get; private init; }

  /// <summary>File to save a frame to instead of opening the window, or null.</summary>
  public string? Capture { get; private init; }

  /// <summary>Moment that the capture shows.</summary>
  public int CaptureMilliseconds { get; private init; } = 3000;

  /// <summary>Seconds to measure before closing, or null to stay open.</summary>
  public int? BenchmarkSeconds { get; private init; }

  /// <summary>Reads the arguments, which are names followed by values.</summary>
  /// <exception cref="FormatException">An option is unknown or its value is not valid.</exception>
  public static ImageOptions Parse(ReadOnlySpan<string> arguments) {
    var options = new ImageOptions(1600, 900, ImagePreset.Walk);
    for (var index = 0; index < arguments.Length; index += 2) {
      var name = arguments[index];
      if (index + 1 == arguments.Length) { throw Invalid(name, "a known option followed by a value"); }

      var value = arguments[index + 1];
      options = name switch {
        "--size" => ParseSize(options, value),
        "--preset" => options with { Preset = ParseName<ImagePreset>(name, value) },
        "--cost" => options with { Cost = ParseName<ImageCost>(name, value) },
        "--light" => options with { Sun = options.Sun with { IsNight = ParseLight(value) } },
        "--sun" => ParseSun(options, value),
        "--opacity" => options with { Opacity = ParseOpacity(value) },
        "--texture" => options with { Texture = ParseTexture(value) },
        "--camera" => options with { HasPerspective = ParseCamera(value) },
        "--turns" => options with { Turns = ParseNumber(name, value, 0) },
        "--zoom" => options with { Zoom = ParseNumber(name, value, -100) },
        "--capture" => options with { Capture = value },
        "--time" => options with { CaptureMilliseconds = ParseNumber(name, value, 0) },
        "--benchmark" => options with { BenchmarkSeconds = ParseNumber(name, value, 1) },
        var _ => throw Invalid(name, "a known option")
      };
    }

    return options;
  }

  private static bool ParseCamera(string value)
    => value switch {
      "orbit" => false,
      "perspective" => true,
      var _ => throw Invalid("--camera", "orbit or perspective")
    };

  private static TextureFormat ParseTexture(string value)
    => value switch {
      "rgba8" => TextureFormat.Rgba8Srgb,
      "bc7" => TextureFormat.Bc7Srgb,
      var _ => throw Invalid("--texture", "rgba8 or bc7")
    };

  private static ImageOptions ParseSize(ImageOptions options, string value) {
    var parts = value.Split('x');
    if (parts.Length != 2) { throw Invalid("--size", "WIDTHxHEIGHT"); }

    return options with { Width = ParseNumber("--size", parts[0], 1), Height = ParseNumber("--size", parts[1], 1) };
  }

  private static ImageOptions ParseSun(ImageOptions options, string value) {
    var parts = value.Split('x');
    if (parts.Length != 2) { throw Invalid("--sun", "DIRECTIONxHEIGHT, in degrees"); }

    var (direction, height) = (ParseNumber("--sun", parts[0], 0), ParseNumber("--sun", parts[1], 0));
    if (height is < (int)Sunlight.MINIMUM_HEIGHT or > 90) {
      throw Invalid("--sun", $"a height from {Sunlight.MINIMUM_HEIGHT} to 90");
    }

    return options with { Sun = options.Sun with { Direction = direction % 360, Height = height } };
  }

  /// <summary>Accepts the names of an enumeration in lower case.</summary>
  private static T ParseName<T>(string option, string value) where T : struct, Enum {
    foreach (var known in Enum.GetValues<T>())
      if (string.Equals(value, known.ToString().ToLowerInvariant(), StringComparison.Ordinal)) { return known; }

    throw Invalid(option, string.Join(", ", Enum.GetNames<T>()).ToLowerInvariant());
  }

  private static bool ParseLight(string value)
    => value switch {
      "day" => false,
      "night" => true,
      var _ => throw Invalid("--light", "day or night")
    };

  private static float ParseOpacity(string value)
    => float.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number) &&
       number is >= 0 and <= 1
      ? number
      : throw Invalid("--opacity", "a number from 0 to 1");

  private static int ParseNumber(string name, string value, int minimum)
    => int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number) &&
       number >= minimum
      ? number
      : throw Invalid(name, $"an integer of at least {minimum}");

  private static FormatException Invalid(string name, string expected)
    => new($"{name}: expected {expected}.");
}
