// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Hecate.Core;
using Hecate.Input;
using Hecate.UI;

namespace Prototype.Interface;

/// <summary>What the window shows: a menu and the page that it chose.</summary>
public sealed class InterfaceStage {
  private const float MENU_WIDTH = 260;
  private const float SPACE = 24;
  private const int SEED = 5;
  private readonly Atlas _atlas;
  private readonly Signal<bool> _isAnimated = new(true);
  private readonly Signal<Page> _page;
  private readonly PlayerInput _player;
  private readonly ScreenStack _screens;

  /// <summary>Opens the menu and a page.</summary>
  /// <param name="atlas">Fonts and pictures of the showcase.</param>
  /// <param name="player">Input of the player.</param>
  /// <param name="getLabel">Names a key or a button, such as <c>GameContext.GetLabel</c>.</param>
  /// <param name="page">First page.</param>
  public InterfaceStage(Atlas atlas, PlayerInput player, Func<ButtonBinding, GamepadFamily, string> getLabel,
    Page page) {
    (_atlas, _player, _page, _screens) = (atlas, player, new Signal<Page>(page),
      new ScreenStack(atlas) { Keyboard = ShowcaseKeyboard.Create(), Prompts = ShowcaseTheme.CreatePrompts(getLabel) });
    Buttons = new ButtonsPage(_screens);
    Drag = new DragPage(_screens);
    Layout = new LayoutPage(new Random(SEED));
    // There is no game behind this screen, so it always has the focus.
    _screens.Open(new Screen(ComposeScreen) { IsModal = true, OnBack = AskToQuit });
  }

  /// <summary>Whether things move little by little.</summary>
  public bool IsAnimated { get => _isAnimated.Value; set => _screens.IsAnimated = _isAnimated.Value = value; }

  /// <summary>Page that is open.</summary>
  public Page Page => _page.Value;

  /// <summary>State of the page with the buttons.</summary>
  public ButtonsPage Buttons { get; }

  /// <summary>State of the page with the controls that have a value.</summary>
  public ValuesPage Values { get; } = new();

  /// <summary>State of the page with the options.</summary>
  public SettingsPage Settings { get; } = new();

  /// <summary>State of the page with the list.</summary>
  public LayoutPage Layout { get; }

  /// <summary>State of the page with the notes.</summary>
  public TextPage Text { get; } = new();

  /// <summary>State of the page with the corners, gradients, and shadows.</summary>
  public SurfacesPage Surfaces { get; } = new();

  /// <summary>State of the page with the shelves.</summary>
  public DragPage Drag { get; }

  /// <summary>State of the page with the health and the points.</summary>
  public HudPage Hud { get; } = new();

  /// <summary>Whether the player is writing, which is when the window has to send typed text.</summary>
  public bool IsEditing => _screens.IsEditing;

  /// <summary>Whether the player asked to close the program.</summary>
  public bool IsQuitting { get; private set; }

  /// <summary>Advances a frame. Call after the update of the player.</summary>
  /// <param name="size">Size of the window, in pixels.</param>
  /// <param name="seconds">Time since the previous frame.</param>
  public void Update(Vector2 size, float seconds) {
    if (Page == Page.Hud) {
      var margin = SPACE * _atlas.Scale;
      var left = margin * 2 + MENU_WIDTH * _atlas.Scale;
      Hud.Update(new RectangleF(left, margin, size.X - left - margin, size.Y - margin * 2), _atlas.Scale, seconds);
    }

    _screens.Update(_player, size, seconds);
  }

  /// <summary>Draws the last frame.</summary>
  public void Draw(Canvas canvas) {
    if (Page == Page.Hud) { Hud.Draw(canvas); }

    _screens.Draw(canvas);
  }

  private Element ComposeScreen()
    => Compose.Row(SPACE, ComposeMenu(),
        Compose.Stack(ComposeWhen(Page.Buttons, Buttons.ComposePage), ComposeWhen(Page.Layout, Layout.ComposePage),
          ComposeWhen(Page.Values, Values.ComposePage), ComposeWhen(Page.Settings, Settings.ComposePage),
          ComposeWhen(Page.Text, Text.ComposePage), ComposeWhen(Page.Surfaces, Surfaces.ComposePage),
          ComposeWhen(Page.Drag, Drag.ComposePage),
          Compose.When(() => _page.Value == Page.Hud, Hud.ComposePage)).Grow())
      .Style(ShowcaseTheme.Margin);

  private Element ComposeMenu()
    => Compose.Column(10, [
      Compose.Text("Interface").Style(ShowcaseTheme.Title),
      .. ComposeGroup("Foundation", Page.Layout, Page.Text, Page.Surfaces),
      .. ComposeGroup("Controls", Page.Buttons, Page.Values, Page.Drag),
      .. ComposeGroup("Examples", Page.Settings, Page.Hud),
      Compose.Text("Options").Style(ShowcaseTheme.Caption),
      Compose.Button(Bind.OneWay(() => _isAnimated.Value ? "Motion: on" : "Motion: off"),
        () => IsAnimated = !IsAnimated).Style(ShowcaseTheme.Button)
    ]).Width(MENU_WIDTH).Style(ShowcaseTheme.Panel);

  private IEnumerable<Element> ComposeGroup(string name, params IEnumerable<Page> pages)
    => [Compose.Text(name).Style(ShowcaseTheme.Caption), .. pages.Select(ComposeOption)];

  private Element ComposeOption(Page page) {
    var option = Compose.Button(page == Page.Hud ? "HUD" : page.ToString(), () => _page.Value = page)
      .Style(ShowcaseTheme.Button)
      .Selected(Bind.OneWay(() => _page.Value == page));
    return page == _page.Value ? option.InitialFocus() : option;
  }

  private Element ComposeWhen(Page page, Func<Element> compose)
    => Compose.When(() => _page.Value == page,
      () => Compose.Stack(compose()).Style(ShowcaseTheme.Panel).Transition(ShowcaseTheme.Slide));

  private void AskToQuit()
    => ConfirmDialog.Open(_screens, "Close the showcase?", "Close", () => IsQuitting = true);
}
