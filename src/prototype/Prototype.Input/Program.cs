// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Hosting;
using Prototype.Input;
using Prototype.Loading;

InputOptions options;
try { options = InputOptions.Parse(args); }
catch (FormatException error) {
  Console.Error.WriteLine(error.Message);
  return 1;
}

return GameHost.Run(new GameOptions("Hecate - Input") {
  Width = options.Width, Height = options.Height, LoadingScreen = options.Capture is null ? new LogoScreen() : null
}, context => new InputGame(context, options, new BindingsFile(BindingsFile.DefaultPath)));
