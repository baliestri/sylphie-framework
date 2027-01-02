// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;
using Hecate.Graphics;

namespace Prototype.Images;

/// <summary>What <see cref="ImagePreset.Prepared" /> shows once for each way of having its images.</summary>
/// <param name="Fern">Image of a leaf with smooth borders.</param>
/// <param name="Plants">Image of the plants.</param>
/// <param name="Fence">Mesh of a fence, with its image.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct PreparedImages(ImageId Fern, ImageId Plants, MeshId Fence);
