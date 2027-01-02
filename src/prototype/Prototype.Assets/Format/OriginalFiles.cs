// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Assets.Format;

/// <summary>
///   The files that the pack is made of, from the <c>src</c> directory of the repository. They belong to other showcases
///   and
///   to the framework, and nothing copies them.
/// </summary>
internal static class OriginalFiles {
  internal const string FONT = "prototype/Fonts/VarelaRound-Regular.ttf";
  internal const string LOADING = "prototype/Loading/loading.png";

  /// <summary>Directory whose images are in <c>Symbols</c>.</summary>
  internal const string SYMBOLS = "Hecate.UI";

  /// <summary>Names in the pack.</summary>
  internal const string FONT_NAME = "interface/font";

  internal const string LOADING_NAME = "interface/loading";

  /// <summary>Each scene, and its model.</summary>
  internal static IReadOnlyList<(string Scene, string File)> Scenes { get; } = [
    ("mill", "prototype/Prototype.Watermill/Assets/watermill.glb"),
    ("village", "prototype/Prototype.Hd2d/Assets/Models/village.glb")
  ];

  /// <summary>Returns the name in the pack of a symbol, from the path that the interface asks for.</summary>
  internal static string GetSymbolName(string path)
    => $"interface/{Path.ChangeExtension(path, null)}";
}
