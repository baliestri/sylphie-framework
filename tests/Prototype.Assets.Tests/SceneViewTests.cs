// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Prototype.Assets.Scenes;

namespace Prototype.Assets.Tests;

public sealed class SceneViewTests {
  [Fact]
  public void HasNoStageFromTheMomentInWhichAnotherSceneIsAskedFor() {
    var source = new FakeSource();
    using var switcher = new SceneSwitcher(source, formats => formats[0], new FakeGpu());
    var view = new SceneView(switcher);
    Assert.Null(view.Stage);
    Load("mill", 0);
    var stage = view.Stage;
    Assert.NotNull(stage);
    stage.Camera.Turn(1);
    Assert.Same(stage, view.Stage); // The camera stays where the player left it.
    switcher.Request("village");
    Assert.Null(view.Stage);
    Load("village", 1);
    Assert.NotNull(view.Stage);
    Assert.NotSame(stage, view.Stage);

    void Load(string scene, int place) {
      switcher.Request(scene);
      source.Gates[place].SetResult();
      Assert.True(SpinWait.SpinUntil(() =>
      {
        switcher.Advance();
        return switcher.Current is not null;
      }, TimeSpan.FromSeconds(10)));
    }
  }
}
