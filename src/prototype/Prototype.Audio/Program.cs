// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;
using Hecate.Hosting;
using Prototype.Audio;
using Prototype.Loading;

AudioOptions options;
try {
  options = AudioOptions.Parse(args);
  if (options is { IsRecording: true, Capture: { } file }) {
    Recording.Save(file, Recording.Play(new SoundBoard()));
    return 0;
  }
}
catch (Exception error) when (error is FormatException or AssetException) {
  Console.Error.WriteLine(error.Message);
  return 1;
}

return GameHost.Run(new GameOptions("Hecate - Audio") {
  Width = options.Width, Height = options.Height, LoadingScreen = options.Capture is null ? new LogoScreen() : null
}, context => new AudioGame(context, options));
