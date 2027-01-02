// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Hosting;
using Prototype.Hd2d;
using Prototype.Loading;

VillageOptions options;
try { options = VillageOptions.Parse(args); }
catch (FormatException error) {
  Console.Error.WriteLine(error.Message);
  return 1;
}

var isPlayed = options is { Capture: null, BenchmarkSeconds: null };
return GameHost.Run(new GameOptions("Hecate - The Lantern Village") {
  Width = options.Width, Height = options.Height, LoadingScreen = isPlayed ? new LogoScreen() : null
}, context => new VillageGame(context, options));
