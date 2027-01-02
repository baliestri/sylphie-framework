// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Assets.Format;

/// <summary>What a mesh has besides its vertices and indices, which are another asset.</summary>
/// <param name="Name">Name that the model gives to it.</param>
/// <param name="Image">Place of its texture in the scene, or null without one.</param>
/// <param name="AlphaCutoff">Least alpha that appears, or null without a mask.</param>
internal sealed record PackMesh(string Name, int? Image, float? AlphaCutoff);
