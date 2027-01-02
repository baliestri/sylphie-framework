// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Hosting;

namespace Hecate.Tests.Hosting;

public sealed class LoadingProgressTests {
  private const float FRAME = 1f / 60;

  [Fact]
  public void AddsTheDeviceTheRendererAndTheSteps() {
    var progress = new LoadingProgress { Steps = 2 };
    Assert.Equal(0, progress.Loaded);
    progress.SetDevice();
    Assert.Equal(0.25f, progress.Loaded, 4);
    progress.SetRenderer(0.5f);
    Assert.Equal(0.4f, progress.Loaded, 4);
    progress.SetRenderer(1);
    progress.Step();
    Assert.Equal(0.775f, progress.Loaded, 4);
    progress.Step();
    Assert.Equal(1, progress.Loaded, 4);
  }

  [Fact]
  public void WithoutStepsTheRendererIsTheEnd() {
    var progress = new LoadingProgress { Steps = 0 };
    Assert.Equal(0, progress.Loaded);
    progress.SetDevice();
    progress.SetRenderer(1);
    Assert.Equal(1, progress.Loaded, 4);
  }

  [Fact]
  public void StepsThatWereNotExpectedDoNotGoPastTheEnd() {
    var progress = CreateReady(1);
    progress.Step();
    progress.Step();
    Assert.Equal(1, progress.Loaded, 4);
  }

  [Fact]
  public void GoesIntoTheDeviceButNeverReachesItsEnd() {
    var progress = new LoadingProgress { Steps = 2 };
    Assert.InRange(Wait(progress, 6000), 0.1f, 0.24f);
  }

  [Fact]
  public void GoesIntoTheNextStepButNeverReachesItsEnd() {
    var progress = CreateReady(2);
    Assert.InRange(Wait(progress, 6000), progress.Loaded + 0.1f, 0.77f);
  }

  [Fact]
  public void ShowsOnlyWhatExistsOfTheRenderer() {
    var progress = new LoadingProgress { Steps = 2 };
    progress.SetDevice();
    progress.SetRenderer(0.5f);
    Assert.Equal(progress.Loaded, Wait(progress, 600));
  }

  [Fact]
  public void DoesNotGoBackWhenAStepEnds() {
    var progress = CreateReady(3);
    for (var step = 0; step < 3; step++) {
      Wait(progress, 120);
      progress.Step();
    }

    Wait(progress, 120);
  }

  [Fact]
  public void ReachesTheEndInHalfASecond() {
    var progress = new LoadingProgress { Steps = 3 };
    progress.Finish();
    Assert.Equal(1, Wait(progress, 30));
  }

  private static LoadingProgress CreateReady(int steps) {
    var progress = new LoadingProgress { Steps = steps };
    progress.SetDevice();
    progress.SetRenderer(1);
    return progress;
  }

  /// <summary>Returns what is shown after some frames, none of which goes back.</summary>
  private static float Wait(LoadingProgress progress, int frames) {
    for (var frame = 0; frame < frames; frame++) {
      var before = progress.Shown;
      progress.Update(FRAME);
      Assert.InRange(progress.Shown, before, 1);
    }

    return progress.Shown;
  }
}
