// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Hecate.Input;

namespace Hecate.Hosting;

/// <summary>The members are the ones of <see cref="Platform.SdlWindow" />.</summary>
internal interface IGameWindow : IDisposable {
  bool IsMinimized { get; }
  Vector2 Size { get; }

  void Show();

  void ShowPicture(ReadOnlySpan<byte> pixels, int width, int height);

  bool PumpEvents(InputState input);

  void SetTextInput(bool isEnabled);

  void Rumble(float strong, float weak, float seconds);

  string GetLabel(ButtonBinding binding, GamepadFamily family);

  IGameSound OpenSound(Action<Span<float>> read);

  IGameDeviceSetup BeginDevice();
}
