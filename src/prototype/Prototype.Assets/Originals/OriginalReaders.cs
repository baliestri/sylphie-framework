// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics.CodeAnalysis;

namespace Prototype.Assets.Originals;

/// <summary>
///   Whether the program can use the original files. The project turns this off for Native AOT, and the compiler then
///   leaves
///   out everything that only runs when it is on, such as the reader of GLB.
/// </summary>
internal static class OriginalReaders {
  private const string SWITCH = "Prototype.Assets.HasOriginals";

  [FeatureSwitchDefinition(SWITCH)]
  internal static bool AreIncluded => !AppContext.TryGetSwitch(SWITCH, out var isOn) || isOn;
}
