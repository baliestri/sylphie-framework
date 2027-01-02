// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Images;

/// <summary>What the showcase has in the scene.</summary>
public enum ImagePreset {
  /// <summary>Someone who walks around a wall, which hides a part of them.</summary>
  Walk,

  /// <summary>Each way of facing: plants that stand, a sign and a drawing that are fixed, and a glow.</summary>
  Facing,

  /// <summary>Plants that cross each other, blended on one side and with a mask on the other.</summary>
  Mask,

  /// <summary>Someone, a plant, and a box that vanish together.</summary>
  Fade,

  /// <summary>The same images with each filter, and small parts of an image side by side.</summary>
  Filter,

  /// <summary>People in the shadow of a wall, at its limit, and outside it, and a lamp that moves.</summary>
  Light,

  /// <summary>A chest that opens once, and another that never stops.</summary>
  Clips,

  /// <summary>Images among fire, smoke, and glass.</summary>
  Together,

  /// <summary>Many plants, to be measured.</summary>
  Many,

  /// <summary>Models with images: a floor, and a house and a fence with each filter.</summary>
  Textures,

  /// <summary>The same images from a PNG, prepared without compression, and in BC7.</summary>
  Prepared
}
