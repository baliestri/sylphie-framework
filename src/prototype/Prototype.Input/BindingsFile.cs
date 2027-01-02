// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Input;

namespace Prototype.Input;

/// <summary>Keeps the keys and buttons that the player chose.</summary>
/// <param name="path">File to use, which may not exist yet.</param>
public sealed class BindingsFile(string path) {
  /// <summary>File of the current user of the computer.</summary>
  public static string DefaultPath
    => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Hecate", "Showcases",
      "input.json");

  /// <summary>How many times the choices were saved.</summary>
  public int Saves { get; private set; }

  /// <summary>Reads the choices, if there are any. Never changes the file.</summary>
  /// <returns>Why the player stays with the current bindings, or null.</returns>
  public string? Load(ActionBindings bindings) {
    ArgumentNullException.ThrowIfNull(bindings);
    if (!File.Exists(path)) { return null; }

    try {
      bindings.Load(File.ReadAllText(path));
      return null;
    }
    catch (Exception error) when (error is FormatException or IOException or UnauthorizedAccessException) {
      return $"Cannot load the bindings of '{path}': {error.Message}";
    }
  }

  /// <summary>Replaces the file at once, so that an interruption leaves either the old or the new content.</summary>
  /// <returns>Why the choices are lost when the program closes, or null.</returns>
  public string? Save(ActionBindings bindings) {
    ArgumentNullException.ThrowIfNull(bindings);
    var temporary = $"{path}.{Environment.ProcessId}.tmp";
    try {
      Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
      File.WriteAllText(temporary, bindings.Save());
      File.Move(temporary, path, true);
      Saves++;
      return null;
    }
    catch (Exception error) when (error is IOException or UnauthorizedAccessException) {
      return $"Cannot save the bindings to '{path}': {error.Message}";
    }
  }
}
