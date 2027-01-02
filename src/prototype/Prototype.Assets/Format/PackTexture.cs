// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;

namespace Prototype.Assets.Format;

/// <summary>A texture of a scene, whose versions are other assets with its name.</summary>
/// <param name="Name">Name of the assets.</param>
/// <param name="Filter">How it is stretched.</param>
internal sealed record PackTexture(string Name, ImageFilter Filter);
