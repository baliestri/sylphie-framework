// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Prototype.Assets.Scenes;

/// <summary>A mesh of a scene, where it is, and its tone.</summary>
/// <param name="Mesh">Place of the mesh in the scene.</param>
/// <param name="World">Where it is.</param>
/// <param name="Tone">What multiplies its colors.</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct PlacedMesh(int Mesh, Matrix4x4 World, float Tone);
