// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics;
using Hecate.Assets;
using Prototype.Assets.Scenes;

namespace Prototype.Assets.Tests;

/// <summary>Whatever happens in the middle, nothing stays in the GPU that nobody has.</summary>
public sealed class SceneSwitcherTests : IDisposable {
  private const int PARTS = 9; // Two uploads of textures, one for each filter, and the one of the meshes.
  private readonly FakeGpu _gpu = new();
  private readonly FakeSource _source = new();
  private readonly SceneSwitcher _switcher;

  public SceneSwitcherTests()
    => _switcher = new SceneSwitcher(_source, formats => formats[0], _gpu);

  public void Dispose()
    => _switcher.Dispose();

  [Fact]
  public void ShowsASceneOnlyWhenAllOfItIsInTheGpu() {
    _switcher.Request("first");
    _switcher.Advance();
    Assert.Equal((0, null), (_gpu.Sent, _switcher.Current));
    Load(0);
    var scene = _switcher.Current!;
    Assert.Equal(("first", 2, 3, 0, 7L),
      (scene.Name, _gpu.Meshes.Count, _gpu.Images.Count, _gpu.OpenUploads, scene.ReadBytes));
    Assert.Equal(PARTS, _gpu.Sent);
    Assert.Equal(1, _switcher.Progress);
    // Each upload has one filter.
    Assert.Equal([["a", "c"], ["b"]], _gpu.Uploads.Select(upload => upload.Select(texture => texture.Name).ToArray()));
  }

  [Fact]
  public void SendsAPartInEachFrameAndOnlyGoesForward() {
    _switcher.Request("first");
    Open(0);
    var (sent, progress) = (0, 0f);
    while (_switcher.Current is null) {
      _switcher.Advance();
      Assert.InRange(_gpu.Sent - sent, 0, 1);
      Assert.InRange(_switcher.Progress, progress, 1);
      (sent, progress) = (_gpu.Sent, _switcher.Progress);
    }
  }

  [Fact]
  public void AnotherSceneReplacesTheOneThatIsReady() {
    _switcher.Request("first");
    Load(0);
    _switcher.Request("second");
    Assert.Null(_switcher.Current);
    Assert.True(_gpu.IsEmpty);
    Load(1);
    Assert.Equal(("second", 2, 3), (_switcher.Current!.Name, _gpu.Meshes.Count, _gpu.Images.Count));
  }

  [Fact]
  public void AnotherSceneCancelsTheReading() {
    _switcher.Request("first");
    Wait(() => _source.Tokens[0].CanBeCanceled);
    _switcher.Request("second");
    Assert.True(_source.Tokens[0].IsCancellationRequested);
    _source.Gates[0].TrySetResult(); // Too late.
    Load(1);
    Assert.Equal("second", _switcher.Current!.Name);
    Assert.Equal(PARTS, _gpu.Sent);
  }

  [Theory]
  [MemberData(nameof(EveryPart))]
  public void AnotherSceneDiscardsWhatWasSent(int parts) {
    _switcher.Request("first");
    Open(0);
    Send(parts);
    _switcher.Request("second");
    Assert.True(_gpu.IsEmpty);
    Load(1);
    Assert.Equal(("second", 2, 3, 0),
      (_switcher.Current!.Name, _gpu.Meshes.Count, _gpu.Images.Count, _gpu.OpenUploads));
  }

  [Theory]
  [MemberData(nameof(EveryPart))]
  public void ClosingTheWindowLeavesNothing(int parts) {
    _switcher.Request("first");
    Open(0);
    Send(parts);
    _switcher.Dispose();
    _switcher.Dispose();
    Assert.True(_gpu.IsEmpty);
  }

  [Theory]
  [MemberData(nameof(EveryPart))]
  public void AFailureOfTheGpuLeavesNothingAndCanBeTriedAgain(int parts) {
    _gpu.Failing = parts + 1;
    _switcher.Request("first");
    Open(0);
    Wait(() => Advance(_switcher).Error is not null);
    Assert.Equal("the GPU said no", _switcher.Error);
    Assert.True(_gpu.IsEmpty);
    _switcher.Advance(); // Nothing else happens.
    _switcher.Request("first");
    Assert.Null(_switcher.Error);
    Load(1);
    Assert.NotNull(_switcher.Current);
  }

  [Fact]
  public void AFailureToReadLeavesNothing() {
    _switcher.Request("first");
    _source.Gates[0].SetException(new AssetException("it is damaged"));
    Wait(() => Advance(_switcher).Error is not null);
    Assert.Contains("it is damaged", _switcher.Error, StringComparison.Ordinal);
    Assert.True(_gpu.IsEmpty);
  }

  [Fact]
  public void AskingForTheSameSceneDoesNotStartAgain() {
    _switcher.Request("first");
    _switcher.Request("first");
    Load(0);
    var scene = _switcher.Current;
    _switcher.Request("first");
    Assert.Same(scene, _switcher.Current);
    Assert.Single(_source.Gates);
  }

  [Fact]
  public void ManyChangesInARowLeaveOnlyTheLastScene() {
    for (var index = 0; index < 50; index++) {
      _switcher.Request($"scene {index}");
      Open(index);
      Send(index % (PARTS + 1));
    }

    _switcher.Request("last");
    Load(50);
    Assert.Equal(("last", 2, 3), (_switcher.Current!.Name, _gpu.Meshes.Count, _gpu.Images.Count));
  }

  public static TheoryData<int> EveryPart()
    => [.. Enumerable.Range(0, PARTS)];

  private static SceneSwitcher Advance(SceneSwitcher switcher) {
    switcher.Advance();
    return switcher;
  }

  /// <summary>Lets a scene be read.</summary>
  private void Open(int place)
    => _source.Gates[place].TrySetResult();

  private void Load(int place) {
    Open(place);
    Wait(() => Advance(_switcher).Current is not null);
  }

  private void Send(int parts) {
    var end = _gpu.Sent + parts;
    Wait(() =>
    {
      if (_gpu.Sent < end) { _switcher.Advance(); }

      return _gpu.Sent == end;
    });
  }

  private static void Wait(Func<bool> isDone) {
    var start = Stopwatch.GetTimestamp();
    while (!isDone()) {
      Assert.True(Stopwatch.GetElapsedTime(start) < TimeSpan.FromSeconds(10), "It took too long.");
      Thread.Sleep(1);
    }
  }
}
