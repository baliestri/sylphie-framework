// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;
using Hecate.Assets;

namespace Prototype.Assets.Format;

/// <summary>A model that does not move, without the large parts of it.</summary>
/// <param name="Textures">Textures, in the order that the meshes use.</param>
/// <param name="Meshes">Meshes, in the order that the nodes use.</param>
/// <param name="Nodes">Every node, as the model has it.</param>
internal sealed record PackScene(
  IReadOnlyList<PackTexture> Textures,
  IReadOnlyList<PackMesh> Meshes,
  IReadOnlyList<ModelNode> Nodes
) {
  // The numbers belong to the format.
  private const byte LINEAR = 1;
  private const byte NEAREST = 2;
  private const int NONE = -1;

  /// <summary>Returns the name of the asset with the vertices of a mesh.</summary>
  internal static string GetMeshName(string scene, int mesh)
    => FormattableString.Invariant($"{scene}/meshes/{mesh}");

  internal byte[] Write() {
    using var stream = new MemoryStream();
    using var writer = new BinaryWriter(stream);
    writer.Write(Textures.Count);
    foreach (var (name, filter) in Textures) {
      writer.Write(name);
      writer.Write(filter switch {
        ImageFilter.Linear => LINEAR,
        ImageFilter.Nearest => NEAREST,
        var _ => throw new InvalidDataException($"The filter {filter} has no number in the pack.")
      });
    }

    writer.Write(Meshes.Count);
    foreach (var mesh in Meshes) {
      writer.Write(mesh.Name);
      writer.Write(mesh.Image ?? NONE);
      writer.Write(mesh.AlphaCutoff is not null);
      writer.Write(mesh.AlphaCutoff ?? 0);
    }

    writer.Write(Nodes.Count);
    foreach (var node in Nodes) {
      writer.Write(node.Name);
      writer.Write(node.Parent ?? NONE);
      writer.Write(node.Mesh ?? NONE);
      WriteMatrix(writer, node.Local);
      WriteMatrix(writer, node.World);
    }

    writer.Flush();
    return stream.ToArray();
  }

  /// <exception cref="InvalidDataException">It ends too early, or refers to something that does not exist.</exception>
  internal static PackScene Read(byte[] content) {
    using var reader = new BinaryReader(new MemoryStream(content));
    try {
      var textures = new PackTexture[ReadCount(reader)];
      for (var index = 0; index < textures.Length; index++)
        textures[index] = new PackTexture(reader.ReadString(), ReadFilter(reader));

      var meshes = new PackMesh[ReadCount(reader)];
      for (var index = 0; index < meshes.Length; index++) {
        var (name, image) = (reader.ReadString(), ReadPlace(reader, textures.Length));
        var (hasCutoff, cutoff) = (reader.ReadBoolean(), reader.ReadSingle());
        meshes[index] = new PackMesh(name, image, hasCutoff ? cutoff : null);
      }

      var nodes = new ModelNode[ReadCount(reader)];
      for (var index = 0; index < nodes.Length; index++) {
        var (name, parent) = (reader.ReadString(), ReadPlace(reader, nodes.Length));
        var mesh = ReadPlace(reader, meshes.Length);
        nodes[index] = new ModelNode(name, parent, ReadMatrix(reader), ReadMatrix(reader), mesh);
      }

      if (reader.BaseStream.Position != content.Length) {
        throw new InvalidDataException("The scene has more than its nodes.");
      }

      VerifyParents(nodes);
      return new PackScene(textures, meshes, nodes);
    }
    catch (Exception error) when (error is EndOfStreamException or FormatException) {
      throw new InvalidDataException("The scene ends too early.", error);
    }
  }

  /// <summary>Reads how many things follow. Each one has more than a byte, so the content limits them.</summary>
  private static int ReadCount(BinaryReader reader) {
    var count = reader.ReadInt32();
    return count >= 0 && count <= reader.BaseStream.Length - reader.BaseStream.Position
      ? count
      : throw new InvalidDataException($"The scene cannot have {count} of something.");
  }

  private static ImageFilter ReadFilter(BinaryReader reader)
    => reader.ReadByte() switch {
      LINEAR => ImageFilter.Linear,
      NEAREST => ImageFilter.Nearest,
      var filter => throw new InvalidDataException($"There is no filter {filter}.")
    };

  /// <summary>Reads a place in a list, or null.</summary>
  private static int? ReadPlace(BinaryReader reader, int count) {
    var place = reader.ReadInt32();
    return place == NONE ? null :
      place >= 0 && place < count ? place :
      throw new InvalidDataException($"The scene refers to the number {place} of {count}.");
  }

  /// <summary>Refuses a node that is above itself, which a walk through the parents would never leave.</summary>
  private static void VerifyParents(ModelNode[] nodes) {
    var walks = new int[nodes.Length]; // The last walk that went through each node, or 0.
    for (var index = 0; index < nodes.Length; index++)
      for (int? place = index; place is { } node; place = nodes[node].Parent) {
        if (walks[node] == index + 1) {
          throw new InvalidDataException($"The node '{nodes[node].Name}' is above itself.");
        }

        if (walks[node] != 0) { break; } // Another walk already went up from here.

        walks[node] = index + 1;
      }
  }

  private static void WriteMatrix(BinaryWriter writer, in Matrix4x4 matrix)
    => writer.Write(MemoryMarshal.AsBytes(new ReadOnlySpan<Matrix4x4>(in matrix)));

  private static Matrix4x4 ReadMatrix(BinaryReader reader) {
    var matrix = default(Matrix4x4);
    reader.BaseStream.ReadExactly(MemoryMarshal.AsBytes(new Span<Matrix4x4>(ref matrix)));
    return matrix;
  }
}
