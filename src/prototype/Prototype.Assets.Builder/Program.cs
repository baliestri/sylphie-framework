// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using Hecate.Assets;
using Prototype.Assets.Builder;

if (args.Length != 2) {
  Console.Error.WriteLine("Usage: Prototype.Assets.Builder SOURCES OUTPUT");
  return 1;
}

try {
  PackBuilder.Build(args[0], args[1]);
  Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
    $"Wrote {args[1]}, with {new FileInfo(args[1]).Length / 1048576.0:0.0} MB."));
  return 0;
}
catch (Exception error) when (error is AssetException or IOException or UnauthorizedAccessException) {
  Console.Error.WriteLine($"error: {error.Message}"); // With this word, the build shows it as an error.
  return 1;
}
