// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;
using Hecate.Hosting;
using Prototype.Assets;
using Prototype.Assets.Interface;
using Prototype.Assets.Originals;
using Prototype.Assets.Packs;
using Prototype.Loading;

const string PACK = "assets.hpak";

try {
  var options = Options.Parse(args);
  var isPlayed = options.Capture is null && options.Measure is null;
  using var file = options.Originals is null ? OpenPack() : null;
  // The thread of the window waits here and below, because what follows an await could run in another one.
  var source = file is null
    ? CreateOriginals(options.Originals!)
    : new PackSource(PackReader.OpenAsync(file).GetAwaiter().GetResult());
  var origin = file is null ? "The original files" : $"{PACK}, {Texts.GetSize(file.Length)}";
  return GameHost.Run(new GameOptions("Hecate - Scenes from a pack") {
    Width = options.Width, Height = options.Height,
    LoadingScreen = isPlayed
      ? new LogoScreen(() => source.LoadPictureAsync(CancellationToken.None).AsTask().GetAwaiter().GetResult())
      : null
  }, context => new AssetsGame(context, options, source, origin));
}
catch (Exception error) when (error is FormatException or AssetException or NotSupportedException) {
  Console.Error.WriteLine(error.Message);
  return 1;
}

static PackFile OpenPack() {
  var path = Path.Combine(AppContext.BaseDirectory, PACK);
  try { return new PackFile(path); }
  catch (Exception error) when (error is IOException or UnauthorizedAccessException) {
    throw new AssetException($"Cannot open the pack: {error.Message}", error);
  }
}

static IAssetSource CreateOriginals(string directory) {
  if (OriginalReaders.AreIncluded) { return new OriginalSource(directory); }

  throw new NotSupportedException(
    "--source files: this program was built without what reads them, so it only has the pack.");
}
