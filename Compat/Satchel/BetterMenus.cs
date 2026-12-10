using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Satchel.BetterMenus {
/// <summary>
/// Shim for Satchel.BetterMenus, covering the surface Custom Knight's menus
/// use: Menu/MenuButton/HorizontalOption/MenuRow/TextPanel/Element, plus
/// Blueprints and MenuScreen. KeyBind remains part of the shim, though no
/// current menu builds one.
///
/// It builds a plain Unity UI list (same approach as the mod's own
/// NewUI\UIController) instead of the real framework's screen builder, because
/// Satchel is not part of this repository. Behaviour of the handlers (what each
/// button/option does) is identical; only the visual chrome differs.
/// </summary>
public class Element {
  public string Id;
  public string Name;
  public bool isVisible = true;

  internal GameObject go;
  internal Menu Owner;

  internal virtual void Build(Transform parent) {}

  /// <summary>Re-reads the current setting into the already built widgets.</summary>
  internal virtual void Refresh() {}

  /// <summary>Re-renders the owning menu (Mirror of Menu.Update for one element).</summary>
  public void Update() {
    Owner?.Update();
  }

  /// <summary>Applies a change and re-renders the owning menu.</summary>
  public Element updateAfter(Action<Element> change) {
    change?.Invoke(this);
    Owner?.Update();
    return this;
  }

  internal void ApplyVisibility() {
    if (go != null) {
      go.SetActive(isVisible);
    }
  }
}

/// <summary>
/// Screen handed back to the menu host. The game already defines MenuScreen (a
/// MonoBehaviour), so this derives from it and just tracks the built GameObject.
/// </summary>
public class BetterMenuScreen : MenuScreen {
  public GameObject Screen;

  /// <summary>The Menu that built this screen (for Esc/back navigation).</summary>
  internal Menu Owner;

  /// <summary>Screen to return to on Back/Esc; null closes the settings UI.</summary>
  internal MenuScreen ReturnScreen;

  private static bool _hideHooksInstalled;

  /// <summary>
  /// Installs the unpause/scene-change dismissal once. This lives here rather
  /// than in UIController because the settings screens are opened with F8 even
  /// when the pause-menu list is disabled, and must still hide.
  /// </summary>
  internal static void InstallHideHooks() {
    if (_hideHooksInstalled) {
      return;
    }

    _hideHooksInstalled = true;
    try {
      UnityEngine.SceneManagement.SceneManager.activeSceneChanged += (prev, next) => HideAll();
      var unpause = HarmonyLib.AccessTools.Method(typeof(HeroController), "UnPause");
      if (unpause != null) {
        _hideHarmony = new HarmonyLib.Harmony("local.hk.bepinex_customknight.menuhide");
        _hideHarmony.Patch(unpause,
                           prefix: new HarmonyLib.HarmonyMethod(HarmonyLib.AccessTools.Method(
                               typeof(BetterMenuScreen), nameof(OnUnpausePrefix))));
      }
    } catch (Exception e) {
      Modding.Logger.Log("[BetterMenuScreen.InstallHideHooks] " + e);
    }
  }

  private static HarmonyLib.Harmony _hideHarmony;

  private static void OnUnpausePrefix() {
    try {
      HideAll();
    } catch (Exception e) {
      Modding.Logger.Log("[BetterMenuScreen.OnUnpausePrefix] " + e);
    }
  }

  /// <summary>Hides every CK settings screen (unpause / scene change).</summary>
  public static void HideAll() {
    BetterMenuNavigator.CloseAll();
  }
}

/// <summary>Shows one screen and hides the previous one.</summary>
internal static class BetterMenuNavigator {
  // Every screen built by Menu.Build. Tracking them all (not just Current)
  // guarantees that a screen which became active without going through Show
  // cannot be left behind when another screen opens or when the UI closes.
  private static readonly List<BetterMenuScreen> Screens = new List<BetterMenuScreen>();

  internal static BetterMenuScreen Current;

  internal static void Register(BetterMenuScreen screen) {
    if (screen != null && !Screens.Contains(screen)) {
      Screens.Add(screen);
    }
  }

  internal static void Show(MenuScreen screen) {
    var target = screen as BetterMenuScreen;
    if (target == null) {
      return;
    }

    for (var i = 0; i < Screens.Count; i++) {
      var other = Screens[i];
      if (other != null && other != target && other.Screen != null) {
        other.Screen.SetActive(false);
      }
    }

    if (Current != null && Current != target && Current.Screen != null) {
      Current.Screen.SetActive(false);
    }

    Current = target;
    if (target.Screen != null) {
      target.Screen.SetActive(true);
    }
  }

  internal static bool IsOpen {
    get {
      if (Current != null && Current.Screen != null && Current.Screen.activeSelf) {
        return true;
      }

      for (var i = 0; i < Screens.Count; i++) {
        var screen = Screens[i];
        if (screen != null && screen.Screen != null && screen.Screen.activeSelf) {
          return true;
        }
      }

      return false;
    }
  }

  /// <summary>Hides every settings screen.</summary>
  internal static void CloseAll() {
    for (var i = 0; i < Screens.Count; i++) {
      var screen = Screens[i];
      if (screen != null && screen.Screen != null) {
        screen.Screen.SetActive(false);
      }
    }

    if (Current != null && Current.Screen != null) {
      Current.Screen.SetActive(false);
    }

    Current = null;
  }

  internal static void Close() {
    CloseAll();
  }

  /// <summary>
  /// Esc/Back: return to the screen that opened the current one, or close the
  /// whole settings UI when there is no parent (top-level F8 menu).
  /// </summary>
  internal static void BackOrClose() {
    var current = Current;
    if (current == null) {
      for (var i = 0; i < Screens.Count; i++) {
        var screen = Screens[i];
        if (screen != null && screen.Screen != null && screen.Screen.activeSelf) {
          current = screen;
          break;
        }
      }
    }

    var target = current != null && current.Owner != null ? current.Owner.returnScreen : null;
    var targetScreen = target as BetterMenuScreen;
    if (targetScreen != null) {
      Show(targetScreen);
      return;
    }

    CloseAll();
    if (target != null && target.gameObject != null) {
      target.gameObject.SetActive(true);
    }
  }
}

/// <summary>Fonts for the shim's widgets: a Windows system font for all text.</summary>
internal static class MenuFonts {
  internal static Font Bold => BepInEx_CustomKnight.UIController.GetFontFor(null, bold: true);

  internal static Font Normal => BepInEx_CustomKnight.UIController.GetFontFor(null, bold: false);

  /// <summary>
  /// Font for a specific label. All menu text uses the same system font, which
  /// covers both Latin and CJK, so a non-ASCII skin name renders instead of
  /// appearing blank through TrajanPro's Latin-only glyph set.
  /// </summary>
  internal static Font For(string text, bool bold) {
    return BepInEx_CustomKnight.UIController.GetFontFor(text, bold);
  }
}

/// <summary>A titled list of elements.</summary>
public class Menu {
  internal readonly string Title;
  internal readonly List<Element> Elements;

  public Action<object, Element> OnBuilt;

  public BetterMenuScreen menuScreen { get; private set; }

  private MenuScreen _returnScreen;
  private MenuButton _back;

  /// <summary>
  /// The screen Back/Esc returns to. Satchel exposes this as a public field;
  /// a property keeps source compatibility (mods assign to it) while also
  /// keeping the Back button's visibility and the screen's navigation target
  /// in sync.
  /// </summary>
  public MenuScreen returnScreen {
    get { return _returnScreen; }
    set {
      _returnScreen = value;
      if (_back != null) {
        _back.isVisible = value != null;
      }
      if (menuScreen != null) {
        menuScreen.ReturnScreen = value;
      }
    }
  }

  private Transform _content;

  public Menu(string title, Element[] elements) {
    Title = title;
    Elements = new List<Element>(elements ?? new Element[0]);
  }

  public Element Find(string id) {
    return Elements.FirstOrDefault(e => e.Id == id);
  }

  public void AddElement(Element element) {
    if (element != null) {
      Elements.Add(element);
    }
  }

  /// <summary>Re-renders every element from its current setting.</summary>
  public void Update() {
    foreach (var element in Elements) {
      element?.Refresh();
      element?.ApplyVisibility();
    }
  }

  public void updateAfter(Action<Element> change) {
    change?.Invoke(null);
    Update();
  }

  public MenuScreen GetMenuScreen(MenuScreen lastMenu = null) {
    returnScreen = lastMenu;
    if (menuScreen == null) {
      Build();
    } else if (_back != null) {
      _back.isVisible = returnScreen != null;
      _back.ApplyVisibility();
    }

    // Satchel builds the screen from the current settings every time it is
    // requested and then raises OnBuilt; mirror that ordering so the widgets
    // show this opening's values before handlers run.
    Update();
    OnBuilt?.Invoke(this, null);
    return menuScreen;
  }

  private void Build() {
    var root = new GameObject($"CK Menu: {Title}");
    UnityEngine.Object.DontDestroyOnLoad(root);
    var canvas = root.AddComponent<Canvas>();
    canvas.renderMode = RenderMode.ScreenSpaceOverlay;
    var scaler = root.AddComponent<CanvasScaler>();
    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
    scaler.referenceResolution = new Vector2(1920f, 1080f);
    root.AddComponent<GraphicRaycaster>();

    var panel = new GameObject("Panel");
    panel.transform.SetParent(root.transform, false);
    var image = panel.AddComponent<Image>();
    image.color = new Color(0f, 0f, 0f, 0.85f);
    var panelRect = panel.GetComponent<RectTransform>();
    panelRect.anchorMin = new Vector2(0.15f, 0.05f);
    panelRect.anchorMax = new Vector2(0.85f, 0.95f);
    panelRect.offsetMin = Vector2.zero;
    panelRect.offsetMax = Vector2.zero;

    // Satchel hosts mod menus in the game's scroll pane; the shim needs its own
    // or the lower rows of long menus (Skin List) become unreachable.
    var scroll = panel.AddComponent<ScrollRect>();

    var viewport = new GameObject("Viewport");
    viewport.transform.SetParent(panel.transform, false);
    var viewportRect = viewport.AddComponent<RectTransform>();
    viewportRect.anchorMin = Vector2.zero;
    viewportRect.anchorMax = Vector2.one;
    viewportRect.offsetMin = new Vector2(20f, 20f);
    viewportRect.offsetMax = new Vector2(-20f, -20f);
    viewport.AddComponent<RectTransform>();
    viewport.AddComponent<Mask>().showMaskGraphic = false;
    var viewportImage = viewport.AddComponent<Image>();
    viewportImage.color = new Color(0f, 0f, 0f, 0.01f);

    var content = new GameObject("Content");
    content.transform.SetParent(viewport.transform, false);
    var contentRect = content.AddComponent<RectTransform>();
    contentRect.anchorMin = new Vector2(0f, 1f);
    contentRect.anchorMax = new Vector2(1f, 1f);
    contentRect.pivot = new Vector2(0.5f, 1f);
    contentRect.offsetMin = Vector2.zero;
    contentRect.offsetMax = Vector2.zero;

    var layout = content.AddComponent<VerticalLayoutGroup>();
    layout.childAlignment = TextAnchor.UpperCenter;
    layout.childControlHeight = false;
    layout.childControlWidth = true;
    layout.childForceExpandHeight = false;
    layout.spacing = 6f;
    // One shared horizontal inset for every element, so single-button rows
    // (Apply Skin), HorizontalOption rows and multi-button rows all share the
    // same left/right edges. MenuRow itself must not add its own padding.
    layout.padding = new RectOffset(60, 60, 20, 20);
    content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

    scroll.viewport = viewportRect;
    scroll.content = contentRect;
    scroll.horizontal = false;
    scroll.vertical = true;
    scroll.scrollSensitivity = 30f;
    scroll.movementType = ScrollRect.MovementType.Clamped;

    _content = content.transform;

    foreach (var element in Elements) {
      element.Owner = this;
      element.Build(_content);
      element.ApplyVisibility();
    }

    menuScreen = root.AddComponent<BetterMenuScreen>();
    menuScreen.Screen = root;
    menuScreen.Owner = this;
    menuScreen.ReturnScreen = returnScreen;
    BetterMenuNavigator.Register(menuScreen);

    // Satchel always adds a Back button to every BetterMenus screen
    // (Menu.GetMenuScreen calls AddBackButton); it is hidden on screens with
    // nothing to return to (the top-level F8 menu).
    _back = new MenuButton("Back", "Return to the previous menu",
                           _ => Satchel.Utils.GoToMenuScreen(returnScreen));
    _back.Owner = this;
    _back.Build(_content);
    _back.isVisible = returnScreen != null;
    _back.ApplyVisibility();
  }
}

/// <summary>Clickable action.</summary>
public class MenuButton : Element {
  private readonly Action<MenuButton> _onClick;
  private Text _label;

  public MenuButton(string name, string description, Action<MenuButton> onClick, string Id = null) {
    Name = name;
    this.Id = Id;
    _onClick = onClick;
  }

  internal override void Build(Transform parent) {
    go = new GameObject($"Button: {Name}");
    go.transform.SetParent(parent, false);
    var rect = go.AddComponent<RectTransform>();
    rect.sizeDelta = new Vector2(600f, 36f);
    var image = go.AddComponent<Image>();
    image.color = new Color(1f, 1f, 1f, 0.12f);
    var button = go.AddComponent<Button>();
    button.onClick.AddListener(() => _onClick?.Invoke(this));

    var label = new GameObject("Label");
    label.transform.SetParent(go.transform, false);
    _label = label.AddComponent<Text>();
    _label.font = MenuFonts.For(Name, bold: true);
    _label.fontSize = 18;
    _label.alignment = TextAnchor.MiddleCenter;
    _label.color = Color.white;
    var labelRect = label.GetComponent<RectTransform>();
    labelRect.anchorMin = Vector2.zero;
    labelRect.anchorMax = Vector2.one;
    labelRect.offsetMin = Vector2.zero;
    labelRect.offsetMax = Vector2.zero;
    _label.text = Name;
  }

  internal override void Refresh() {
    if (_label != null) {
      _label.text = Name;
    }
  }
}

/// <summary>Left/right option over a string list.</summary>
public class HorizontalOption : Element {
  private string[] _values;
  private readonly Action<int> _applySetting;
  private readonly Func<int> _getCurrentIndex;
  private Text _valueText;

  public string[] Values {
    get { return _values; }
    set {
      if (value != null) {
        _values = value;
      }
    }
  }

  public HorizontalOption(string name, string description, string[] values,
                          Action<int> applySetting, Func<int> getCurrentIndex, string Id = null) {
    Name = name;
    this.Id = Id;
    _values = values ?? new string[0];
    _applySetting = applySetting;
    _getCurrentIndex = getCurrentIndex;
  }

  private int CurrentIndex() {
    if (_values == null || _values.Length == 0) {
      return 0;
    }

    var index = _getCurrentIndex != null ? _getCurrentIndex() : 0;
    return Math.Max(0, Math.Min(index, _values.Length - 1));
  }

  private void Cycle(int delta) {
    if (_values == null || _values.Length == 0) {
      return;
    }

    var index = (CurrentIndex() + delta + _values.Length) % _values.Length;
    _applySetting?.Invoke(index);
    Owner?.Update();
  }

  internal override void Build(Transform parent) {
    go = new GameObject($"Option: {Name}");
    go.transform.SetParent(parent, false);
    var rect = go.AddComponent<RectTransform>();
    rect.sizeDelta = new Vector2(600f, 36f);

    var label = new GameObject("Label");
    label.transform.SetParent(go.transform, false);
    var labelText = label.AddComponent<Text>();
    labelText.text = Name;
    labelText.font = MenuFonts.Normal;
    labelText.fontSize = 16;
    labelText.alignment = TextAnchor.MiddleLeft;
    labelText.color = Color.white;
    var labelRect = label.GetComponent<RectTransform>();
    labelRect.anchorMin = new Vector2(0f, 0f);
    labelRect.anchorMax = new Vector2(0.6f, 1f);
    labelRect.offsetMin = Vector2.zero;
    labelRect.offsetMax = Vector2.zero;

    CreateArrow("Prev", "<", 0.6f, 0.72f, () => Cycle(-1));
    CreateArrow("Next", ">", 0.88f, 1f, () => Cycle(1));

    var value = new GameObject("Value");
    value.transform.SetParent(go.transform, false);
    _valueText = value.AddComponent<Text>();
    _valueText.font = MenuFonts.Normal;
    _valueText.fontSize = 16;
    _valueText.alignment = TextAnchor.MiddleCenter;
    _valueText.color = Color.white;
    var valueRect = value.GetComponent<RectTransform>();
    valueRect.anchorMin = new Vector2(0.72f, 0f);
    valueRect.anchorMax = new Vector2(0.88f, 1f);
    valueRect.offsetMin = Vector2.zero;
    valueRect.offsetMax = Vector2.zero;

    RenderValue();
  }

  private void CreateArrow(string name, string glyph, float min, float max, Action onClick) {
    var arrow = new GameObject(name);
    arrow.transform.SetParent(go.transform, false);
    var rect = arrow.AddComponent<RectTransform>();
    rect.anchorMin = new Vector2(min, 0f);
    rect.anchorMax = new Vector2(max, 1f);
    rect.offsetMin = Vector2.zero;
    rect.offsetMax = Vector2.zero;
    arrow.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.12f);
    arrow.AddComponent<Button>().onClick.AddListener(() => onClick());

    var text = new GameObject("Text").AddComponent<Text>();
    text.transform.SetParent(arrow.transform, false);
    text.text = glyph;
    text.font = MenuFonts.Normal;
    text.fontSize = 16;
    text.alignment = TextAnchor.MiddleCenter;
    text.color = Color.white;
    var textRect = text.GetComponent<RectTransform>();
    textRect.anchorMin = Vector2.zero;
    textRect.anchorMax = Vector2.one;
    textRect.offsetMin = Vector2.zero;
    textRect.offsetMax = Vector2.zero;
  }

  private void RenderValue() {
    if (_valueText != null) {
      var value = (_values == null || _values.Length == 0) ? "" : _values[CurrentIndex()];
      _valueText.text = value;
      _valueText.font = MenuFonts.For(value, bold: false);
    }
  }

  internal override void Refresh() {
    RenderValue();
  }

  /// <summary>Cycle to the next value and notify the owner.</summary>
  public void Next() {
    Cycle(1);
  }
}

/// <summary>Horizontal group of elements.</summary>
public class MenuRow : Element {
  public float XDelta;
  private readonly List<Element> _elements;

  public MenuRow(List<Element> elements, string Id = null) {
    this.Id = Id;
    _elements = elements ?? new List<Element>();
  }

  internal override void Build(Transform parent) {
    go = new GameObject("Row");
    go.transform.SetParent(parent, false);
    var rect = go.AddComponent<RectTransform>();
    rect.sizeDelta = new Vector2(600f, 36f);
    var layout = go.AddComponent<HorizontalLayoutGroup>();
    layout.childAlignment = TextAnchor.MiddleCenter;
    // Buttons share the row width equally instead of keeping their default
    // 600px width (three of those overflowed the menu panel). The horizontal
    // inset lives on the content layout, so this row aligns with single-button
    // and option rows at the same left/right edges.
    layout.childControlWidth = true;
    layout.childControlHeight = true;
    layout.childForceExpandWidth = true;
    layout.childForceExpandHeight = false;
    layout.spacing = 8f;
    layout.padding = new RectOffset(0, 0, 0, 0);

    foreach (var element in _elements) {
      element.Owner = Owner;
      element.Build(go.transform);
      element.ApplyVisibility();

      var layoutElement = element.go.GetComponent<LayoutElement>();
      if (layoutElement == null) {
        layoutElement = element.go.AddComponent<LayoutElement>();
      }
      layoutElement.minWidth = 0f;
      layoutElement.preferredWidth = 0f;
      layoutElement.flexibleWidth = 1f;
      layoutElement.minHeight = 36f;
      layoutElement.preferredHeight = 36f;
    }
  }

  internal override void Refresh() {
    foreach (var element in _elements) {
      element?.Refresh();
      element?.ApplyVisibility();
    }
  }
}

/// <summary>Static text.</summary>
public class TextPanel : Element {
  private readonly string _text;

  public TextPanel(string text, string Id = null) {
    _text = text;
    this.Id = Id;
  }

  internal override void Build(Transform parent) {
    go = new GameObject($"Text: {_text}");
    go.transform.SetParent(parent, false);
    var rect = go.AddComponent<RectTransform>();
    rect.sizeDelta = new Vector2(600f, 30f);
    var label = go.AddComponent<Text>();
    label.text = _text;
    label.font = MenuFonts.For(_text, bold: false);
    label.fontSize = 16;
    label.alignment = TextAnchor.MiddleCenter;
    label.color = Color.white;
  }
}

/// <summary>Rebindable action.</summary>
public class KeyBind : Element {
  private readonly InControl.PlayerAction _action;
  private Text _label;
  private bool _wasListening;

  private static readonly List<KeyBind> Built = new List<KeyBind>();

  /// <summary>True while any KeyBind widget is waiting for a key press.</summary>
  internal static bool IsListeningAny {
    get {
      for (var i = 0; i < Built.Count; i++) {
        var bind = Built[i];
        if (bind != null && bind._action != null && bind._action.IsListeningForBinding) {
          return true;
        }
      }

      return false;
    }
  }

  /// <summary>Cancels an in-progress rebind (Esc), keeping the old binding.</summary>
  internal static void CancelListening() {
    for (var i = 0; i < Built.Count; i++) {
      var bind = Built[i];
      if (bind != null && bind._action != null && bind._action.IsListeningForBinding) {
        bind._action.StopListeningForBinding();
        bind._wasListening = false;
        bind.Refresh();
      }
    }
  }

  public KeyBind(string name, InControl.PlayerAction action, string Id = null) {
    Name = name;
    _action = action;
    this.Id = Id;
  }

  private string BindingText() {
    if (_action == null) {
      return "-";
    }

    var key = _action.GetKeyOrMouseBinding().Key;
    return key == InControl.Key.None ? "-" : key.ToString();
  }

  /// <summary>
  /// Starts listening for a replacement. InControl's default ListenOptions
  /// append the new binding and leave the old one active, so replace the
  /// current binding explicitly, the way the Modding API's MappableKey does.
  /// </summary>
  private void BeginRebind() {
    if (_action == null) {
      return;
    }

    // ListenForBindingReplacing sets ReplaceBinding on whichever options
    // object exists. PlayerAction.ListenOptions is null unless an action
    // overrides it, so assigning ReplaceBinding directly throws; use the
    // helper that creates the options object first.
    _action.ListenForBindingReplacing(FirstBindingSource());
    _wasListening = true;
    if (_label != null) {
      _label.text = $"{Name}: press a key...";
    }
  }

  private InControl.BindingSource FirstBindingSource() {
    foreach (var binding in _action.Bindings) {
      if (binding is InControl.KeyBindingSource) {
        return binding;
      }
    }

    return null;
  }

  internal override void Build(Transform parent) {
    go = new GameObject($"KeyBind: {Name}");
    go.transform.SetParent(parent, false);
    var rect = go.AddComponent<RectTransform>();
    rect.sizeDelta = new Vector2(600f, 36f);
    go.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.12f);
    go.AddComponent<Button>().onClick.AddListener(BeginRebind);

    var label = new GameObject("Label");
    label.transform.SetParent(go.transform, false);
    _label = label.AddComponent<Text>();
    _label.font = MenuFonts.Normal;
    _label.fontSize = 16;
    _label.alignment = TextAnchor.MiddleCenter;
    _label.color = Color.white;
    var labelRect = label.GetComponent<RectTransform>();
    labelRect.anchorMin = Vector2.zero;
    labelRect.anchorMax = Vector2.one;
    labelRect.offsetMin = Vector2.zero;
    labelRect.offsetMax = Vector2.zero;

    if (_action != null) {
      _action.OnBindingsChanged += Refresh;
    }

    Built.Add(this);
    go.AddComponent<KeyBindWatcher>().Bind = this;
    Refresh();
  }

  /// <summary>
  /// The bindings-changed event is not raised on every path InControl completes
  /// a listen through, so poll the listen state and refresh once it ends.
  /// </summary>
  internal void Tick() {
    if (_action == null) {
      return;
    }

    if (_wasListening && !_action.IsListeningForBinding) {
      _wasListening = false;
      BepInEx_CustomKnight.SettingsStore.SaveGlobal();
      Refresh();
    }
  }

  internal override void Refresh() {
    if (_label != null) {
      _label.text = $"{Name}: {BindingText()}";
    }
  }
}

/// <summary>Drives KeyBind.Tick from the widget's update loop.</summary>
internal class KeyBindWatcher : MonoBehaviour {
  internal KeyBind Bind;

  private void Update() {
    Bind?.Tick();
  }
}

/// <summary>The handful of prebuilt elements Custom Knight uses.</summary>
public static class Blueprints {
  public static Element HorizontalBoolOption(string name, string description,
                                             Action<bool> applySetting, Func<bool> getCurrentValue,
                                             string Id = null) {
    // Satchel v0.9.1 defaults to the game's localized MOH_ON/MOH_OFF strings.
    string on = "On";
    string off = "Off";
    try {
      on = TeamCherry.Localization.Language.Get("MOH_ON", "MainMenu");
      off = TeamCherry.Localization.Language.Get("MOH_OFF", "MainMenu");
      if (string.IsNullOrEmpty(on)) {
        on = "On";
      }

      if (string.IsNullOrEmpty(off)) {
        off = "Off";
      }
    } catch (Exception) {}

    return new HorizontalOption(name, description, new[] { off, on },
                                index => applySetting?.Invoke(index == 1),
                                () => (getCurrentValue != null && getCurrentValue()) ? 1 : 0, Id);
  }

  public static Element NavigateToMenu(string name, string description, Func<MenuScreen> getMenu,
                                       string Id = null) {
    return new MenuButton(name, description,
                          _ => {
                            var screen = getMenu?.Invoke();
                            if (screen != null) {
                              BetterMenuNavigator.Show(screen);
                            }
                          },
                          Id);
  }

  public static Element CreateToggle(Modding.ModToggleDelegates toggleDelegates, string name,
                                     string description, string on, string off, string Id = null) {
    return new HorizontalOption(
        name, description, new[] { off, on },
        index => {
          var delegates = toggleDelegates;
          if (index == 1) {
            delegates.EnableMod?.Invoke();
          } else {
            delegates.DisableMod?.Invoke();
          }
        },
        () => (toggleDelegates.GetModEnabled != null && toggleDelegates.GetModEnabled()) ? 1 : 0,
        Id);
  }
}
}
