// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Buffers.Binary;
using System.Numerics;

namespace Prototype.Assets.Builder;

/// <summary>
///   Compresses pixels in BC7. It is only an example, which uses two of the eight modes of the format. A game would use a
///   tool made for this, which gives better colors.
/// </summary>
public static class BlockCompressor {
  private const int SIDE = 4;
  private const int PIXELS = SIDE * SIDE;
  private const int BLOCK_SIZE = 16;
  private const int TURNS = 12; // To find where the colors change the most.

  // How much of the second color each step has, of 64.
  private readonly static int[] _four = [0, 21, 43, 64];
  private readonly static int[] _sixteen = [0, 4, 9, 13, 17, 21, 26, 30, 34, 38, 43, 47, 51, 55, 60, 64];

  /// <param name="pixels">Red, green, blue, and alpha of each pixel, already prepared.</param>
  /// <param name="width">Width, which is a multiple of 4.</param>
  /// <param name="height">Height, which is a multiple of 4.</param>
  public static byte[] Compress(byte[] pixels, int width, int height) {
    var blocks = new byte[width * height];
    // Each row has its own place, so the result does not depend on how many run at the same time.
    Parallel.For(0, height / SIDE, row =>
    {
      var block = new Vector4[PIXELS];
      for (var column = 0; column < width / SIDE; column++) {
        for (var index = 0; index < PIXELS; index++) {
          var place = ((row * SIDE + index / SIDE) * width + column * SIDE + index % SIDE) * 4;
          block[index] = new Vector4(pixels[place], pixels[place + 1], pixels[place + 2], pixels[place + 3]);
        }

        var target = blocks.AsSpan((row * (width / SIDE) + column) * BLOCK_SIZE, BLOCK_SIZE);
        BinaryPrimitives.WriteUInt128LittleEndian(target, CompressBlock(block));
      }
    });
    return blocks;
  }

  /// <summary>What is opaque stays opaque, and what is empty stays empty, so a mask keeps its shape.</summary>
  private static UInt128 CompressBlock(Vector4[] block) {
    var isOpaque = Array.TrueForAll(block, pixel => pixel.W is 255);
    var isMask = !isOpaque && Array.TrueForAll(block, pixel => pixel.W is 0 or 255) &&
                 Array.Exists(block, pixel => pixel.W is 255);
    return isMask ? CompressApart(block) : CompressTogether(block, isOpaque);
  }

  /// <summary>Mode 6: a line of 16 steps between two colors with their alphas, each one with a last bit for all of it.</summary>
  private static UInt128 CompressTogether(Vector4[] block, bool isOpaque) {
    var (start, end) = FindEnds(block);
    var least = float.PositiveInfinity;
    UInt128 best = 0;
    for (var bits = isOpaque ? 3 : 0; bits < 4; bits++) {
      var (low, high) = (bits & 1, bits >> 1);
      var (first, second) = (Quantize(start, low), Quantize(end, high));
      if (isOpaque) { first[3] = second[3] = 127; }

      var (steps, error) = FindSteps(block, _sixteen, first.Select(part => part * 2 + low).ToArray(),
        second.Select(part => part * 2 + high).ToArray());
      if (error >= least) { continue; }

      least = error;
      // The first bit of the first pixel is not written, and has to be 0.
      if (steps[0] > 7) {
        (first, second, low, high) = (second, first, high, low);
        steps = [.. steps.Select(step => 15 - step)];
      }

      var bitsOfBlock = new BitWriter();
      bitsOfBlock.Write(1 << 6, 7);
      for (var part = 0; part < 4; part++) {
        bitsOfBlock.Write(first[part], 7);
        bitsOfBlock.Write(second[part], 7);
      }

      bitsOfBlock.Write(low, 1);
      bitsOfBlock.Write(high, 1);
      bitsOfBlock.WriteSteps(steps, 4);
      best = bitsOfBlock.Value;
    }

    return best;
  }

  /// <summary>Mode 5: four steps of color, and the alpha apart. One end is black, which is what empty pixels have.</summary>
  private static UInt128 CompressApart(Vector4[] block) {
    var light = block.MaxBy(pixel => pixel.X + pixel.Y + pixel.Z) with { W = 0 };
    var (first, second) = (new int[4], Quantize(light * (127f / 255) * 2, 0));
    var (steps, _) = FindSteps([.. block.Select(pixel => pixel with { W = 0 })], _four, first,
      [.. second.Select(part => part << 1 | part >> 6)]);
    var covered = block.Select(pixel => pixel.W > 0 ? 3 : 0).ToArray();
    var (empty, full) = (0, 255);
    if (steps[0] > 1) {
      (first, second) = (second, first);
      steps = [.. steps.Select(step => 3 - step)];
    }

    if (covered[0] > 1) {
      (empty, full) = (full, empty);
      covered = [.. covered.Select(step => 3 - step)];
    }

    var bits = new BitWriter();
    bits.Write(1 << 5, 6);
    bits.Write(0, 2); // No channel changes places with the alpha.
    for (var part = 0; part < 3; part++) {
      bits.Write(first[part], 7);
      bits.Write(second[part], 7);
    }

    bits.Write(empty, 8);
    bits.Write(full, 8);
    bits.WriteSteps(steps, 2);
    bits.WriteSteps(covered, 2);
    return bits.Value;
  }

  /// <summary>Returns the ends of the line that goes through the middle of the pixels, along where they change the most.</summary>
  private static (Vector4 Start, Vector4 End) FindEnds(Vector4[] block) {
    var middle = block.Aggregate(Vector4.Zero, (sum, pixel) => sum + pixel) / PIXELS;
    var axis = new Vector4(1, 1.1f, 0.9f, 1.3f);
    for (var turn = 0; turn < TURNS; turn++) {
      var turned = block.Aggregate(Vector4.Zero,
        (sum, pixel) => sum + Vector4.Dot(pixel - middle, axis) * (pixel - middle));
      if (turned.LengthSquared() < 1e-6f) { return (middle, middle); }

      axis = Vector4.Normalize(turned);
    }

    return (middle + axis * block.Min(pixel => Vector4.Dot(pixel - middle, axis)),
      middle + axis * block.Max(pixel => Vector4.Dot(pixel - middle, axis)));
  }

  /// <summary>Returns the closest value of 7 bits for each channel, when the bit after them is already chosen.</summary>
  private static int[] Quantize(Vector4 color, int last)
    => [.. Enumerable.Range(0, 4).Select(part => Math.Clamp((int)MathF.Round((color[part] - last) / 2), 0, 127))];

  /// <summary>Returns the closest step of each pixel, and how far all of them are.</summary>
  private static (int[] Steps, float Error) FindSteps(Vector4[] block, int[] weights, int[] first, int[] second) {
    var colors = weights.Select(weight =>
    {
      float Mix(int part) {
        return (64 - weight) * first[part] + weight * second[part] + 32 >> 6;
      }

      return new Vector4(Mix(0), Mix(1), Mix(2), Mix(3));
    }).ToArray();
    var (steps, total) = (new int[PIXELS], 0f);
    for (var index = 0; index < PIXELS; index++) {
      var least = float.PositiveInfinity;
      for (var step = 0; step < colors.Length; step++) {
        var error = Vector4.DistanceSquared(block[index], colors[step]);
        if (error < least) { (least, steps[index]) = (error, step); }
      }

      total += least;
    }

    return (steps, total);
  }
}
