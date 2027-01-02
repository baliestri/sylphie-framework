// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics;
using System.Globalization;
using System.Text;
using Prototype.Assets.Interface;
using Prototype.Assets.Scenes;

namespace Prototype.Assets;

/// <summary>Loads each scene many times, one after the other, and keeps what each time took.</summary>
/// <param name="switcher">What loads them.</param>
/// <param name="count">Times that each scene is loaded.</param>
internal sealed class LoadMeasurements(SceneSwitcher switcher, int count) {
  private const int MEMORY_LINES = 5;

  private readonly List<long> _memory = [];
  private readonly List<Sample> _samples = [];
  private long _allocated;
  private TimeSpan _longest;

  /// <summary>Looks at the last frame, and asks for the next scene when one is ready. Returns false at the end.</summary>
  /// <param name="frame">Time of the last frame.</param>
  public bool Advance(TimeSpan frame) {
    if (_samples.Count > 0 ||
        switcher.Requested is not null) { _longest = TimeSpan.FromTicks(Math.Max(_longest.Ticks, frame.Ticks)); }

    if (switcher.Current is not { } scene) {
      if (switcher.Requested is null) { Start(); }

      return true;
    }

    _samples.Add(new Sample(scene.Name, scene.Times, _longest, GC.GetTotalAllocatedBytes() - _allocated));
    if (_samples.Count % SceneDetails.All.Length == 0) { _memory.Add(ReadMemory().Resident); }

    if (_samples.Count == count * SceneDetails.All.Length) { return false; }

    Start();
    return true;
  }

  /// <summary>Returns the middle value of each scene, and the memory.</summary>
  public override string ToString() {
    var text = new StringBuilder();
    foreach (var group in _samples.GroupBy(sample => sample.Scene, StringComparer.Ordinal)) {
      var first = group.First();
      text.AppendLine(CultureInfo.InvariantCulture,
        $"{group.Key}: the first time, {Texts.GetTime(first.Times.Read)} to read, {Texts.GetTime(first.Times.Total)} in all");
      text.AppendLine(CultureInfo.InvariantCulture,
        $"  middle of {group.Count()}: {GetMiddle(group, sample => sample.Times.Read):0.0} ms to read and decompress, " +
        $"{GetMiddle(group, sample => sample.Times.Upload):0.0} ms to send, " +
        $"{GetMiddle(group, sample => sample.Times.Total):0.0} ms until ready, " +
        $"longest frame {GetMiddle(group, sample => sample.Longest):0.0} ms, " +
        $"{Texts.GetSize((long)group.Select(sample => (double)sample.Allocated).Order().ElementAt(group.Count() / 2))} allocated");
    }

    // Parts of the list, to see whether it grows.
    for (var line = 0; line < MEMORY_LINES; line++) {
      var index = (_memory.Count - 1) * line / (MEMORY_LINES - 1);
      text.AppendLine(CultureInfo.InvariantCulture,
        $"resident after {(index + 1) * SceneDetails.All.Length} loads: {Texts.GetSize(_memory[index])}");
    }

    text.Append(CultureInfo.InvariantCulture, $"peak: {Texts.GetSize(ReadMemory().Peak)}");
    return text.ToString();
  }

  private void Start() {
    (_longest, _allocated) = (TimeSpan.Zero, GC.GetTotalAllocatedBytes());
    switcher.Request(SceneDetails.All[_samples.Count % SceneDetails.All.Length].Name);
  }

  private static double GetMiddle(IEnumerable<Sample> samples, Func<Sample, TimeSpan> read) {
    var sorted = samples.Select(sample => read(sample).TotalMilliseconds).Order().ToArray();
    return sorted[sorted.Length / 2];
  }

  private static (long Resident, long Peak) ReadMemory() {
    using var process = Process.GetCurrentProcess();
    return (process.WorkingSet64, process.PeakWorkingSet64);
  }

  private sealed record Sample(string Scene, LoadTimes Times, TimeSpan Longest, long Allocated);
}
