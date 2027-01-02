// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Assets;
using Hecate.Graphics;

namespace Hecate.Hosting;

/// <summary>Loads a game while its window stays alive.</summary>
/// <remarks>
///   Only the thread of the window can use the graphics card. What only needs the processor, such as reading a file, goes
///   to another thread with <see cref="Begin{T}" />, also from the constructor of the game. When the player closes the
///   window, <see cref="Cancellation" /> is cancelled, and <see cref="Wait(Task)" />, <see cref="Send{T}" />, and
///   <see cref="Step" /> throw <see cref="OperationCanceledException" />, which the host expects.
/// </remarks>
public sealed class GameLoading {
  private readonly LoadingView _view;
  private readonly List<Task> _work = [];
  private bool _isOver;

  internal GameLoading(LoadingView view)
    => _view = view;

  /// <summary>Cancelled when the game ends before its work, such as when the player closes the window.</summary>
  public CancellationToken Cancellation => _view.Cancellation;

  /// <summary>How many steps the progress has. Each <see cref="Wait(Task)" /> and <see cref="Step" /> is one.</summary>
  public int Steps {
    get => _view.Progress.Steps;
    set
    {
      ArgumentOutOfRangeException.ThrowIfNegative(value);
      _view.Progress.Steps = value;
    }
  }

  /// <summary>Whether a work still runs, which after <see cref="Stop" /> only happens when a test gave up waiting.</summary>
  internal bool IsBusy => _work.Exists(task => !task.IsCompleted);

  /// <summary>Starts a work in another thread. It must not use the graphics card.</summary>
  /// <remarks>The host waits for it to end before <see cref="Game.Close" />, even if nobody asked for the result.</remarks>
  public Task<T> Begin<T>(Func<T> work) {
    ArgumentNullException.ThrowIfNull(work);
    if (_isOver) { throw new InvalidOperationException("The loading is over."); }

    var task = Task.Run(work, Cancellation);
    _work.Add(task);
    return task;
  }

  /// <summary>Starts a work that can be cancelled, such as the one of an <see cref="AssetSet" />.</summary>
  /// <param name="work">Work, which receives <see cref="Cancellation" /> and must not use the graphics card.</param>
  /// <inheritdoc cref="Begin{T}" path="/remarks" />
  public Task Begin(Func<CancellationToken, Task> work) {
    ArgumentNullException.ThrowIfNull(work);
    if (_isOver) { throw new InvalidOperationException("The loading is over."); }

    var task = Task.Run(() => work(Cancellation), Cancellation);
    _work.Add(task);
    return task;
  }

  /// <summary>Waits for a work and returns its result, while the screen goes on. It counts one step.</summary>
  /// <exception cref="OperationCanceledException">The player closed the window.</exception>
  public T Wait<T>(Task<T> work) {
    Wait((Task)work);
    return work.GetAwaiter().GetResult();
  }

  /// <inheritdoc cref="Wait{T}" />
  public void Wait(Task work) {
    ArgumentNullException.ThrowIfNull(work);
    Verify();
    if (!_work.Contains(work)) { _work.Add(work); }

    _view.WaitFor(work);
    while (!work.IsCompleted) _view.Show(true);

    work.GetAwaiter().GetResult(); // Throws what went wrong, if something did.
    Step();
  }

  /// <summary>Sends something to the graphics card in parts, while the screen goes on. It does not count a step.</summary>
  /// <param name="upload">Upload that has just started. The game still disposes it.</param>
  /// <exception cref="OperationCanceledException">The player closed the window.</exception>
  public IReadOnlyList<T> Send<T>(IUpload<T> upload) {
    ArgumentNullException.ThrowIfNull(upload);
    Verify();
    while (upload.Advance()) _view.Show(false);

    return upload.Complete();
  }

  /// <summary>Counts a step that the game did by itself, such as one that uses the graphics card.</summary>
  /// <exception cref="OperationCanceledException">The player closed the window.</exception>
  public void Step() {
    Verify();
    _view.Progress.Step();
    _view.Show(false);
  }

  /// <summary>Forgets what is complete, so that its results do not stay in memory.</summary>
  internal void End() {
    _isOver = true;
    _work.RemoveAll(task => task.IsCompleted);
  }

  /// <summary>Cancels what still runs, and waits for it, so that nothing uses what the game releases next.</summary>
  /// <exception cref="TimeoutException">A test gave up waiting, so the work still uses what it uses.</exception>
  internal void Stop() {
    End();
    try { _view.Cancel(); }
    finally {
      // The game can fail when it is told to cancel, and its work is still waited for.
      var all = Task.WhenAll(_work);
      _view.WaitFor(all); // A test gives up here, instead of waiting forever.
      _ = all.Exception;
      foreach (var task in _work) {
        ((IAsyncResult)task).AsyncWaitHandle.WaitOne();
        _ = task.Exception; // The game is already ending, so nobody else looks at it.
      }

      _work.Clear();
    }
  }

  private void Verify() {
    if (_isOver ||
        !_view.IsReady) { throw new InvalidOperationException("It can only be used in Game.Load."); }
  }
}
