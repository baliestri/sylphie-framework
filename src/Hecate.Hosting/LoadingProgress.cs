// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics.CodeAnalysis;

namespace Hecate.Hosting;

/// <summary>How much of a game is loaded, and how much of it the screen shows, which never jumps.</summary>
internal sealed class LoadingProgress {
  private const float DEVICE = 0.25f; // Part of the progress that belongs to it, as the next one.
  private const float RENDERER = 0.3f;
  private const float RATE = 8; // Part of what is left that appears in each second.
  private const float LEAST_SPEED = 0.8f; // Of the whole in each second, so that it does reach the end.

  private const float LEAD = 0.8f; // Part of the next step that appears before its end, if it takes forever.
  private const float LEAD_RATE = 2; // As the other rate.

  private int _done;
  private bool _hasDevice;
  private float _renderer;
  private float _waited;

  /// <summary>How many steps come after the device and the renderer.</summary>
  public int Steps { get; set; }

  /// <summary>What the screen shows, from 0 to 1.</summary>
  public float Shown { get; private set; }

  /// <summary>What is loaded, from 0 to 1.</summary>
  [SuppressMessage("ReSharper", "MemberCanBePrivate.Global", Justification = "The tests check it.")]
  public float Loaded => (_hasDevice ? DEVICE : 0) + _renderer * RENDERER + GetPart(_done) * (1 - DEVICE - RENDERER);

  /// <summary>
  ///   Where the screen goes to. Nobody knows how much of a step is done, so what is shown goes into it, slower each time,
  ///   and never reaches its end.
  /// </summary>
  private float Target => Loaded + Next * LEAD * (1 - MathF.Exp(-LEAD_RATE * _waited));

  /// <summary>How much the step that is being done has. The renderer tells its own progress, so it has none.</summary>
  private float Next
    => !_hasDevice ? DEVICE : _renderer < 1 ? 0 : (GetPart(_done + 1) - GetPart(_done)) * (1 - DEVICE - RENDERER);

  /// <summary>Counts the device.</summary>
  public void SetDevice()
    => (_hasDevice, _waited) = (true, 0);

  /// <summary>Changes how much of the renderer exists, from 0 to 1.</summary>
  public void SetRenderer(float progress)
    => (_renderer, _waited) = (progress, 0);

  /// <summary>Counts one more step.</summary>
  public void Step()
    => (_done, _waited) = (_done + 1, 0);

  /// <summary>Counts every step, even the ones that did not come.</summary>
  public void Finish()
    => (_hasDevice, _renderer, _done) = (true, 1, Steps);

  /// <summary>Brings what is shown closer to what is loaded.</summary>
  public void Update(float seconds) {
    _waited += seconds;
    var left = Target - Shown;
    if (left <= 0) { return; }

    var change = MathF.Max(left * (1 - MathF.Exp(-RATE * seconds)), LEAST_SPEED * seconds);
    // Exactly the same at the end, whatever the rounding.
    Shown = change >= left ? Target : Shown + change;
  }

  private float GetPart(int done)
    => _renderer < 1 ? 0 : Steps == 0 ? 1 : Math.Min((float)done / Steps, 1);
}
