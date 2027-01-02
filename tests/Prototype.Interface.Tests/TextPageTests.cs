// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Input;
using Hecate.Testing;

namespace Prototype.Interface.Tests;

public sealed class TextPageTests : IDisposable {
  private readonly TestRun<InterfaceGame> _run = Showcase.Start(Page.Text);

  private TextPage Text => _run.Game.Stage.Text;

  public void Dispose()
    => _run.Dispose();

  [Fact]
  public void WritesANoteAndClearsTheField() {
    _run.Press(Key.Right);
    Assert.True(_run.Game.Stage.IsEditing);
    _run.Type("  Olá  ");
    Assert.Equal("  Olá  ", Text.Draft);
    _run.Press(Key.Enter);
    Assert.Equal(["Olá"], Text.Notes.Select(note => note.Text), StringComparer.Ordinal);
    Assert.Empty(Text.Draft);
  }

  [Fact]
  public void IgnoresAnEmptyNote() {
    _run.Press(Key.Right);
    _run.Type("   ");
    _run.Press(Key.Enter);
    Assert.Empty(Text.Notes);
    Assert.Equal("   ", Text.Draft);
  }

  [Fact]
  public void LimitsTheLength() {
    _run.Press(Key.Right);
    _run.Type(new string('a', TextPage.MAXIMUM + 5));
    Assert.Equal(TextPage.MAXIMUM, Text.Draft.Length);
  }

  [Fact]
  public void TheNewestNoteComesFirstAndAPressRemovesIt() {
    _run.Press(Key.Right);
    foreach (var text in (string[])["one", "same", "same"]) {
      _run.Type(text);
      _run.Press(Key.Enter);
    }

    Assert.Equal(["same", "same", "one"], Text.Notes.Select(note => note.Text), StringComparer.Ordinal);
    var newest = Text.Notes[0];
    _run.Press(Key.Down, Key.Enter);
    Assert.DoesNotContain(newest, Text.Notes);
    Assert.Equal(["same", "one"], Text.Notes.Select(note => note.Text), StringComparer.Ordinal);
  }

  [Fact]
  public void WritesWithTheController() {
    _run.Change(state => state.SetGamepad(true));
    _run.Advance();
    var before = _run.GetQuads().Length;
    _run.Press(GamepadButton.DpadRight);
    Assert.True(_run.GetQuads().Length > before + 40);
    _run.Press(GamepadButton.South, GamepadButton.North, GamepadButton.South, GamepadButton.Start);
    Assert.Equal(["1 1"], Text.Notes.Select(note => note.Text), StringComparer.Ordinal);
  }

  [Fact]
  public void TheSpeechAppearsLittleByLittle() {
    _run.Game.Stage.IsAnimated = true;
    _run.Advance(100);
    var speech = Text.Speech;
    _run.Press(Key.Right, Key.Up, Key.Enter);
    Assert.NotEqual(speech, Text.Speech, StringComparer.Ordinal);
    var before = _run.GetQuads().Length;
    _run.Advance(5);
    var during = _run.GetQuads().Length;
    Assert.True(during > before);
    _run.Advance(100);
    Assert.True(_run.GetQuads().Length > during);
  }
}
