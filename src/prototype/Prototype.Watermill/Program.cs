// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Hosting;
using Prototype.Loading;
using Prototype.Watermill;

try {
  var options = Options.Parse(args);
  return GameHost.Run(new GameOptions("Hecate - Watermill") {
    Width = options.Width, Height = options.Height, LoadingScreen = options.Capture is null ? new LogoScreen() : null
  }, context => new WatermillGame(context, options));
}
catch (Exception error) when (error is FormatException or IOException) {
  Console.Error.WriteLine(error.Message);
  return 1;
}
