// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Graphics;

namespace Hecate.Hosting;

/// <summary>A game that <see cref="GameHost" /> runs. Everything in it is called in the thread of the window.</summary>
/// <remarks>
///   The constructor runs before there is a graphics card, so it is the place to start reading files, with
///   <see cref="GameLoading.Begin{T}" />. In each frame, the host calls <see cref="Update" /> once,
///   <see cref="FixedUpdate" /> as many times as needed, and <see cref="Draw" />.
/// </remarks>
public abstract class Game {
  /// <summary>
  ///   Sends to the graphics card what the game needs to start. <see cref="GameContext.Loading" /> keeps the window alive
  ///   in the meantime.
  /// </summary>
  public virtual void Load() { }

  /// <summary>
  ///   Advances the game, once in each frame. What the player pressed has to be read here: it is the only place where it
  ///   is seen exactly once.
  /// </summary>
  /// <param name="time">Time of the frame.</param>
  public virtual void Update(in GameTime time) { }

  /// <summary>
  ///   Advances what needs steps that are always equal. It runs after <see cref="Update" />, which may have been called
  ///   more times or fewer, so <see cref="GameContext.Input" /> cannot be used here.
  /// </summary>
  /// <param name="seconds">Duration of a step.</param>
  public virtual void FixedUpdate(float seconds) { }

  /// <summary>Fills a frame. It does not run while the window is minimized.</summary>
  /// <param name="frame">Frame to fill, which is already clear. The host draws it.</param>
  /// <param name="view">Where it will be seen.</param>
  public abstract void Draw(RenderFrame frame, in FrameView view);

  /// <summary>
  ///   Releases what the game has, before the renderer and the window. It runs once, also when loading or a frame fails,
  ///   so a part of the game may not exist yet.
  /// </summary>
  public virtual void Close() { }
}
