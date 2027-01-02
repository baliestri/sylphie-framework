// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Assets.Builder;

/// <summary>Puts numbers of several sizes one after the other, from the lowest bit of a block.</summary>
internal sealed class BitWriter {
  private int _place;

  internal UInt128 Value { get; private set; }

  internal void Write(int number, int bits) {
    Value |= (UInt128)(uint)number << _place;
    _place += bits;
  }

  /// <summary>Writes the step of each pixel. The first one has a bit less, which is always 0.</summary>
  internal void WriteSteps(int[] steps, int bits) {
    for (var index = 0; index < steps.Length; index++) Write(steps[index], index == 0 ? bits - 1 : bits);
  }
}
