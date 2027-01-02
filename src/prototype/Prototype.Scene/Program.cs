// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Hosting;
using Prototype.Loading;
using Prototype.Scene;

SceneOptions options;
try { options = SceneOptions.Parse(args); }
catch (FormatException error) {
  Console.Error.WriteLine(error.Message);
  return 1;
}

var isPlayed = options is { Capture: null, BenchmarkSeconds: null, Reloads: null };
return GameHost.Run(new GameOptions("Hecate - Scene") {
  Width = options.Width, Height = options.Height, LoadingScreen = isPlayed ? new LogoScreen() : null
}, context => new SceneGame(context, options));
