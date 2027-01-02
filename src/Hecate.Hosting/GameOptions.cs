// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Hecate.Hosting;

/// <summary>
///   What the host needs to know about a game before it exists. Programs that belong to the same game can start from the
///   same value, and change a part of it with <c>with</c>.
/// </summary>
/// <param name="Title">Text of the bar of the window.</param>
public sealed record GameOptions(string Title) {
  /// <summary>
  ///   Most time that a frame can advance, in seconds. What passes it is lost, so a game that stops for a moment goes on
  ///   from where it was.
  /// </summary>
  public const float LONGEST_FRAME_SECONDS = 0.1f;

  /// <summary>Width of the area to draw on.</summary>
  public int Width { get; init; } = 1280;

  /// <summary>Height of the area to draw on.</summary>
  public int Height { get; init; } = 720;

  /// <summary>What the window shows while the game loads, or null for a window without anything.</summary>
  public ILoadingScreen? LoadingScreen { get; init; }

  /// <summary>How many times <see cref="Game.FixedUpdate" /> runs in a second, or null to never run it.</summary>
  public int? FixedStepsPerSecond { get; init; }
}
