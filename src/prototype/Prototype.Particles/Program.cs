// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Hosting;
using Prototype.Loading;
using Prototype.Particles;

ParticleOptions options;
try { options = ParticleOptions.Parse(args); }
catch (FormatException error) {
  Console.Error.WriteLine(error.Message);
  return 1;
}

var isPlayed = options is { Capture: null, BenchmarkSeconds: null };
return GameHost.Run(new GameOptions("Hecate - Particles") {
  Width = options.Width, Height = options.Height, LoadingScreen = isPlayed ? new LogoScreen() : null
}, context => new ParticlesGame(context, options));
