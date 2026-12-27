using System;
using System.Collections.Generic;
using System.Linq;
using Game.Systems.UIUX;
using Game.UI;
using Game.Utils;
using KL.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Systems.ConstructionSections
{
  internal static class SectionControls
  {
    internal static RectTransform Create(Transform parent, string name)
    {
      var obj = new GameObject(name, typeof(RectTransform));
      var rect = (RectTransform)obj.transform;
      rect.gameObject.layer = parent.gameObject.layer;
      rect.SetParent(parent, false);
      return rect;
    }

    internal static void Destroy(RectTransform rect)
    {
      if (rect == null)
        return;
      rect.gameObject.SetActive(false);
      rect.SetParent(null, false);
      UnityEngine.Object.Destroy(rect.gameObject);
    }

    internal static void Insignia(TMP_Text label, Texture2D texture)
    {
      // Keep the original button and disclosure clickable across the whole row.
      var rect = Create(label.transform.parent, "CS section icon");
      rect.anchorMin = rect.anchorMax = new Vector2(0, .5f);
      rect.anchoredPosition = new Vector2(13, 0);
      var size = new Vector2(texture.width, texture.height);
      rect.sizeDelta = size * (18f / Mathf.Max(size.x, size.y));
      var image = rect.gameObject.AddComponent<RawImage>();
      image.raycastTarget = false;
      image.texture = texture;
      label.rectTransform.offsetMin += new Vector2(22, 0);
    }

    internal static TMP_Text Label(RectTransform parent, TMP_Text style, string text, Action click,
      bool center = false, float start = 0, float end = 1)
    {
      var rect = Create(parent, "Section control");
      rect.anchorMin = new Vector2(start, 0);
      rect.anchorMax = new Vector2(end, 1);
      rect.offsetMin = new Vector2(1, 1);
      rect.offsetMax = new Vector2(-1, -1);
      var fill = rect.gameObject.AddComponent<Image>();
      fill.color = center ? Color.white : NativeTheme.Heading;
      fill.raycastTarget = click != null;
      if (click != null)
      {
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = fill;
        button.onClick.AddListener(() => click());
      }
      var body = Create(rect, "Label");
      body.anchorMin = Vector2.zero;
      body.anchorMax = Vector2.one;
      body.offsetMin = new Vector2(4, 0);
      body.offsetMax = new Vector2(-4, 0);
      var label = body.gameObject.AddComponent<TextMeshProUGUI>();
      label.font = style.font;
      label.color = NativeTheme.HeadingText;
      label.fontStyle = style.fontStyle;
      label.fontSize = Mathf.Max(12, style.fontSize * (center ? .85f : 1));
      label.richText = false;
      label.raycastTarget = false;
      label.alignment = center ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;
      label.textWrappingMode = TextWrappingModes.Normal;
      label.text = text;
      if (center)
        NativeTheme.Control(label);
      return label;
    }
  }

  public sealed partial class BuildMenuSectionsSys
  {
    private sealed class SectionView
    {
      internal HeaderArtwork Artwork;
      internal SectionView Parent;
      internal List<SectionView> Children;
      internal HeadingState State;
      internal RectTransform Header;
      internal TMP_Text Label, Pin, Up, Down;
      internal HeadingOptions Options;
      internal readonly List<TileView> Tiles = new();
      internal ConstructionSectionHeading Marker;
      internal List<BuildMenuGroups.Entry> Items;
      internal Lifetime Contents;
      internal string Original, PreviewTab, PreviewToken;
      internal Dictionary<string, BuildMenuGroups.Entry> Catalog;
    }

    private sealed partial class SectionPanel
    {
#if STARDEUS_1_0_OR_NEWER
      private bool refreshBadges;
#endif
      private readonly BuildMenuWidget menu;
      private readonly WButtonIconText prefab;
      private readonly RectTransform container;
      private readonly ConstructionSectionLayout layout;
      private readonly Lifetime life;
      private readonly object lease;
      private readonly List<SectionView> rows = new();
      private readonly List<RectTransform> controls = new();
      private TMP_Text counts, style, confirm, expandButton, collapseButton, editButton;
      private RectTransform toolbar, normal, editor, prompt;
      private string tab;
      private PlayerLayout choices;
      private readonly HashSet<string> present = new(StringComparer.Ordinal);
      private bool editing, unique;
      private IconAssets artworkAssets;
      private TMP_Text artworkButton;
      private bool hideArtwork;
      private RectTransform compact, banner;
      private TMP_Text compactLabel, bannerLabel;
      private string editCaption, doneCaption;

      private void PlaceTools(float space)
      {
        bool show = banner != null && space >= banner.sizeDelta.x;
        if (banner != null)
          banner.gameObject.SetActive(show && normal.gameObject.activeSelf);
        if (compact != null)
          compact.gameObject.SetActive(!show && normal.gameObject.activeSelf);
      }

      private void ToggleTools() => ActionSafe(() =>
      {
        if (!normal.gameObject.activeSelf)
          return;
        bool open = !toolbar.gameObject.activeSelf;
        toolbar.gameObject.SetActive(open);
        compactLabel.text = open ? doneCaption : editCaption;
        if (bannerLabel != null)
          bannerLabel.text = compactLabel.text;
      });

      private void BindTools()
      {
        if (colorPager == null || colorPager.HelpAnchor == null)
          return;
        banner = SectionControls.Create(colorPager.HelpAnchor, "CS edit");
        banner.anchorMin = banner.anchorMax = new Vector2(1, .5f);
        banner.pivot = new Vector2(0, .5f);
        banner.anchoredPosition = new Vector2(3, 0);
        bannerLabel = SectionControls.Label(banner, style, editCaption, ToggleTools, true);
        bannerLabel.fontSize = Mathf.Min(16, bannerLabel.fontSize);
        float width = Mathf.Max(bannerLabel.GetPreferredValues(editCaption).x,
          bannerLabel.GetPreferredValues(doneCaption).x);
        banner.sizeDelta = new Vector2(Mathf.Max(48, Mathf.Ceil(width) + 14), 24);
        colorPager.BannerSpace += PlaceTools;
        PlaceTools(colorPager.BannerWidth);
      }
      private enum Reset
      {
        Tab, All, Counts
      }
      private Reset pending;
      private bool busy;

      internal SectionPanel(BuildMenuWidget menu, WButtonIconText prefab, RectTransform container,
        ConstructionSectionLayout layout, Lifetime life, object lease)
      {
        this.menu = menu;
        this.prefab = prefab;
        this.container = container;
        this.layout = layout;
        this.life = life;
        this.lease = lease;
        life.OnDispose(Release);
      }

      private bool Active => !life.IsDisposed && menu != null && layout != null &&
        layoutOwners.TryGetValue(layout, out var record) && ReferenceEquals(record.Lease, lease) &&
        record.Binding.World.IsEligible;

      private void Release()
      {
        if (themeSource != null)
          themeSource.UIThemeReloaded.RemoveListener(ThemeChanged);
        themeSource = null;
        if (colorPager != null)
          colorPager.BannerSpace -= PlaceTools;
        SectionControls.Destroy(banner);
        try
        {
          CloseTabInput();
        }
        catch (Exception error) { ReportFailure("Tab input cleanup", error); }
        EndDraftView(false);
        book = null;
        ReleaseColors();
        foreach (var rect in controls)
          try
          {
            SectionControls.Destroy(rect);
          }
          catch (Exception ex) { ReportFailure("Layout cleanup", ex); }
        controls.Clear();
        rows.Clear();
      }

      private RectTransform Row(int index)
      {
        var rect = SectionControls.Create(container, "Construction Sections");
        controls.Add(rect);
        rect.SetSiblingIndex(index);
        rect.gameObject.AddComponent<ConstructionSectionHeading>();
        return rect;
      }

      private static bool Read(string key, bool fallback)
      {
        try
        {
          // Core caches even a missing key's fallback. Fold defaults can change with visibility.
          if (key.StartsWith(HeadingState.FoldPrefix, StringComparison.Ordinal))
          {
            var flags = The.Prefs.Data.Bools;
            return flags != null && flags.TryGetValue(key, out var closed) ? closed : fallback;
          }
          return The.Prefs.GetBoolAutoHash(key, fallback);
        }
        catch (Exception e) { ReportFailure("Preference read", e); return fallback; }
      }

      internal void Populate(TMP_Text style, List<(string Title, List<BuildMenuGroups.Entry> Items,
        string Identity, HeadingOptions Display)> groups, ref int index, Game.Data.GameState state)
      {
        if (groups.Count == 0)
          return;
        foreach (var group in groups)
          rows.Add(new SectionView
          {
            Options = group.Display,
            Items = group.Items,
            State = new HeadingState(menu.CurrentTab,
            group.Identity, group.Title, group.Items.Count, group.Display, Read)
          });
        tab = menu.CurrentTab;
        this.style = style;
        tabPrefix = Palette.Tab(tab);
        foreach (var row in rows)
          present.Add(row.State.Token);
        unique = present.Count == rows.Count;
        AddParents();
        string saved = null;
        try
        {
          saved = The.Prefs.GetStringAutoHash(PlayerLayout.Key(tab), null);
        }
        catch (Exception ex) { ReportFailure("Layout read", ex); }
        choices = new PlayerLayout(saved, rows.Select(r => r.State.Token));
        PrepareContents();
        if (organization == null)
          ResolveExpansion();
        editCaption = T("tools", "Edit");
        doneCaption = T("done", "Done");
        compact = Row(index++);
        compactLabel = SectionControls.Label(compact, style, editCaption, ToggleTools, true);
        compact.GetComponent<ConstructionSectionHeading>().Bind();
        toolbar = Row(index++);
        themeSource = The.SysSig;
        themeSource?.UIThemeReloaded.AddListener(ThemeChanged);
        normal = Layer(toolbar);
        expandButton = SectionControls.Label(normal, style, T("expand", "Expand all"), () => Change(null, false), true);
        collapseButton = SectionControls.Label(normal, style, T("collapse", "Collapse all"), () => Change(null, true), true);
        counts = SectionControls.Label(normal, style, "", ToggleCounts, true);
        if (rows.Any(r => r.Options.Artwork != null))
        {
          artworkAssets = AssetsFor(state);
          hideArtwork = Read(HeaderArtLayout.HiddenKey, false);
          artworkButton = SectionControls.Label(normal, style, "", ToggleArtwork, true);
          ImmediateTip(artworkButton);
        }
        toolbar.gameObject.SetActive(false);
        BindTools();
        ImmediateTip(expandButton);
        ImmediateTip(collapseButton);
        ImmediateTip(counts);
        if (unique)
          editButton = SectionControls.Label(normal, style, T("edit", "Edit layout"), () => ActionSafe(() => Mode(true)), true);
        else
          Report("Ambiguous section identities. Layout editing disabled for " + tab, true);
        toolbar.GetComponent<ConstructionSectionHeading>().Bind();
        foreach (var row in rows)
        {
          row.Header = Row(index++);
          row.Marker = row.Header.GetComponent<ConstructionSectionHeading>();
          row.Label = SectionControls.Label(row.Header, style, row.State.Label,
            row.State.CanToggle ? () => Change(row, !row.State.Closed) : (Action)null);
          if (row.Parent != null)
          {
            var cell = (RectTransform)row.Label.transform.parent;
            cell.offsetMin += new Vector2(16, 0);
          }
          if (row.State.CanToggle)
            ImmediateTip(row.Label);
          var icon = IconAssets.Resolve(state, row.Options.Icon);
          if (icon != null)
            SectionControls.Insignia(row.Label, icon);
          row.Marker.Bind();
          row.Header.gameObject.SetActive(!HiddenRow(row) && !Suppressed(row));
          if (!row.State.Closed && !Suppressed(row) && row.Items.Count > 0)
            index = Spawn(row, index);
        }
        UpdateRows();
      }

      private SysSig themeSource;
      private void ThemeChanged()
      {
        if (!Active || menu.CurrentTab != tab || toolbar == null)
          return;
        try
        {
          if (bannerLabel != null)
            NativeTheme.Control(bannerLabel);
          foreach (var root in controls)
            if (root != null)
            foreach (var label in root.GetComponentsInChildren<TMP_Text>(true))
              if (label.alignment == TextAlignmentOptions.Center)
                NativeTheme.Control(label);
          UpdateRows();
          if (book != null)
            DrawDraft(true);
          if (coloring && targets.Count > 0)
          {
            LoadSwatch();
            DisplayColor();
          }
        }
        catch (Exception error) { ReportFailure("Theme refresh", error); }
      }
      private static string T(string key, string fallback) => PanelText.Get(key, fallback);
      private static RectTransform Layer(RectTransform parent)
      {
        var layer = SectionControls.Create(parent, "Layout controls");
        layer.anchorMin = Vector2.zero;
        layer.anchorMax = Vector2.one;
        layer.offsetMin = layer.offsetMax = Vector2.zero;
        return layer;
      }

      private void ActionSafe(Action action)
      {
        if (busy || !Active || menu.CurrentTab != tab)
          return;
        busy = true;
        try
        {
          action();
          Refresh();
        }
        catch (Exception ex) { ReportFailure("Layout controls", ex); }
        finally { busy = false; }
      }

      // Keep the existing controls and lifetime. Dynamic band measurement
      // can grow for wrapped text at narrow widths and large UI scales.
      private void EditorTip(TMP_Text label, string key, string fallback)
      {
        if (label == null)
          return;
        try
        {
          BindColorTip(label, key, fallback);
        }
        catch (Exception ex) { ReportFailure("Editor tooltip", ex); }
      }
      private void ImmediateTip(TMP_Text label) => EditorTip(label, "saveNowTip", "This change saves immediately across colonies. Done closes the editor.");
      private void DraftTip(TMP_Text label) => EditorTip(label, "draftSaveTip", "Apply saves edits in this panel. Cancel discards its draft.");
      private void BuildEditor()
      {
        editor = Layer(toolbar);
        ImmediateTip(SectionControls.Label(editor, style, T("done", "Done"), () => ActionSafe(() => Mode(false)), true, 0, .12f));
        SectionControls.Label(editor, style, T("resetTab", "Reset tab"), () => ActionSafe(() => Ask(Reset.Tab)), true, .50f, .62f);
        SectionControls.Label(editor, style, T("resetAll", "Reset all tabs"), () => ActionSafe(() => Ask(Reset.All)), true, .62f, .75f);
        SectionControls.Label(editor, style, T("resetCounts", "Default counts"), () => ActionSafe(() => Ask(Reset.Counts)), true, .75f, .88f);
        if (organization != null)
          DraftTip(SectionControls.Label(editor, style, T("organize", "Contents"), () => ActionSafe(OpenContents), true, .88f, 1));
        DraftTip(SectionControls.Label(editor, style, T("colors", "Colors"), () => ActionSafe(OpenColors), true, .12f, .25f));
        var tabs = SectionControls.Label(editor, style, T("manageTabs", "Tabs"), () => ActionSafe(OpenTabManager), true, .25f, .38f);
        tabEntry = tabs.transform.parent.GetComponent<Button>();
        personalEntry = SectionControls.Label(editor, style, T("personal", "My tabs"), () => ActionSafe(OpenPersonal), true, .38f, .50f);
        DraftTip(tabs);
        DraftTip(personalEntry);
        prompt = Layer(toolbar);
        confirm = SectionControls.Label(prompt, style, "", () => ActionSafe(ApplyReset), true, 0, .72f);
        SectionControls.Label(prompt, style, T("cancel", "Cancel"), () => ActionSafe(() => Mode(true)), true, .72f, 1);
        toolbar.GetComponent<ConstructionSectionHeading>().Bind();
        foreach (var row in rows)
        {
          row.Up = SectionControls.Label(row.Header, style, T("up", "Up"), () => Edit(row, -1), true, .49f, .64f);
          row.Down = SectionControls.Label(row.Header, style, T("down", "Down"), () => Edit(row, 1), true, .64f, row == pinRow ? 1f : .82f);
          row.Pin = SectionControls.Label(row.Header, style, "", () => Edit(row, 0), true, .82f, 1);
          ImmediateTip(row.Up);
          ImmediateTip(row.Down);
          ImmediateTip(row.Pin);
          row.Marker.Bind();
        }
      }

      private void Mode(bool edit)
      {
        if (editor == null)
          BuildEditor();
        editing = edit;
        if (edit)
          tabEntry.interactable = colorPager != null && colorPager.Preferences != null;
        normal.gameObject.SetActive(!edit);
        PlaceTools(colorPager != null ? colorPager.BannerWidth : 0);
        editor.gameObject.SetActive(edit);
        prompt.gameObject.SetActive(false);
        UpdateRows();
      }

      private void Ask(Reset reset)
      {
        pending = reset;
        confirm.text = reset == Reset.All ? T("askAll", "Reset order, pins and folds on all tabs?") :
          reset == Reset.Tab ? T("askTab", "Reset order, pins and folds on this tab?") :
          T("askCounts", "Restore default counts on all tabs?");
        editing = false;
        editor.gameObject.SetActive(false);
        prompt.gameObject.SetActive(true);
        UpdateRows();
      }

      private HashSet<string> VisibleSections() => organization == null ? present :
        new HashSet<string>(rows.Where(row => !HiddenRow(row)).Select(row => row.State.Token));

      private void UpdateRows()
      {
        RefreshToolbar();
        var visible = VisibleSections();
        var order = branches?.Display(choices) ?? choices.Display(visible, PinToken);
        foreach (var row in rows)
        {
          var key = row.State.Token;
          int rank = order.IndexOf(key);
          row.Marker.Rank = unique ? rank : -1;
          row.Marker.Items = row.State.Closed || Suppressed(row) ? 0 : row.Items.Count;
          bool pinned = unique && choices.Pinned(key);
          row.Label.text = (pinned ? T("pinned", "[Pinned]") + " " : "") + row.State.Label;
          PaintRow(row, pinned);
          if (row.Pin == null || rank < 0)
            continue;
          ((RectTransform)row.Label.transform.parent).anchorMax = new Vector2(editing ? .49f : 1f, 1);
          row.Pin.text = pinned ? T("unpin", "Unpin") : T("pin", "Pin");
          void Enable(TMP_Text label, bool can)
          {
            var parent = label.transform.parent;
            parent.gameObject.SetActive(editing);
            parent.GetComponent<Button>().interactable = can;
          }
          var siblings = branches?.Siblings(key) ?? visible;
          Enable(row.Up, editing && choices.CanMove(key, -1, siblings, PinToken));
          Enable(row.Down, editing && choices.CanMove(key, 1, siblings, PinToken));
          if (row == pinRow)
            row.Pin.transform.parent.gameObject.SetActive(false);
          else
            Enable(row.Pin, true);
        }
      }

      private void Edit(SectionView row, int delta) => ActionSafe(() =>
      {
        if (!editing)
          return;
        var prior = choices;
        var next = new PlayerLayout(prior.Save(), Array.Empty<string>());
        if (!next.MoveRow(row.State.Token, delta, branches?.Siblings(row.State.Token) ?? VisibleSections(), PinToken))
          return;
        choices = next;
        try
        {
          UpdateRows();
          if (Active && menu.CurrentTab == tab)
            PreferenceWrites.Text(PlayerLayout.Key(tab), next.Save());
        }
        catch { choices = prior; if (Active) UpdateRows(); throw; }
      });

      private void ApplyReset()
      {
        if (!prompt.gameObject.activeSelf)
          return;
        if (pending == Reset.Counts)
        {
          var before = rows.Select(r => r.State.Count).ToArray();
          try
          {
            foreach (var row in rows)
              row.State.Count = row.State.DefaultCount;
            Mode(true);
            if (!Active || menu.CurrentTab != tab)
              return;
            PreferenceWrites.Reset(tab, false, true);
          }
          catch { RestoreCounts(before); throw; }
        }
        else
        {
          var prior = choices;
          var changed = new List<(SectionView Row, bool Closed)>();
          try
          {
            foreach (var row in rows)
            {
              if (!Active || menu.CurrentTab != tab)
                return;
              if (row.State.Closed == row.State.DefaultClosed)
                continue;
              changed.Add((row, row.State.Closed));
              SetFold(row, row.State.DefaultClosed);
              if (!Active || menu.CurrentTab != tab)
                return;
            }
            choices = new PlayerLayout(null, rows.Where(r => r != pinRow).Select(r => r.State.Token));
            Mode(true);
            if (!Active || menu.CurrentTab != tab)
              return;
            PreferenceWrites.Reset(tab, pending == Reset.All, false);
          }
          catch
          {
            choices = prior;
            for (int i = changed.Count - 1; i >= 0 && Active && menu.CurrentTab == tab; i--)
              try
              {
                SetFold(changed[i].Row, changed[i].Closed);
              }
              catch (Exception ex) { ReportFailure("Fold restore", ex); }
            if (Active && menu.CurrentTab == tab)
            {
              UpdateRows();
              Refresh();
            }
            throw;
          }

        }
      }

      private void SetFold(SectionView row, bool close)
      {
        if (row.Children != null)
        {
          try { ShowChildren(row, !close); }
          catch
          {
            if (Active && menu.CurrentTab == tab)
              ShowChildren(row, !row.State.Closed);
            throw;
          }
          row.State.SetClosed(close);
          return;
        }
        if (close)
        {
          row.Contents?.Dispose();
          row.Contents = null;
          row.Tiles.Clear();
        }
        else if (row.Items.Count > 0 && !Suppressed(row))
          Spawn(row, 0, row.Header);
        row.State.SetClosed(close);
        row.Marker.Items = close || Suppressed(row) ? 0 : row.Items.Count;
      }

      private int Spawn(SectionView row, int index, Transform anchor = null)
      {
        row.Tiles.Clear();
        var previous = lifetimeField.GetValue(menu);
        var contents = life.CreateChild("SectionItems");
        try
        {
#if STARDEUS_1_0_OR_NEWER
          var badges = new NativeEntries(menu, contents);
#endif
          lifetimeField.SetValue(menu, contents);
          foreach (var entry in row.Items)
          {
            // A pooled button can start before the header. Resolve the anchor
            // only after Core has moved the reused button to a known position.
#if STARDEUS_1_0_OR_NEWER
            using var badge = new NativeEntries.Capture(badges, entry);
#endif
            int target = anchor == null ? index++ : 0;
            if (entry.Group == null)
              spawnButton.Invoke(menu, new object[] { prefab, target, entry.Def });
            else
              spawnGroup.Invoke(menu, new object[] { target, entry.Group, entry.Members });
            BindTileView(row, entry, target, contents);
            if (anchor != null)
            {
              var tile = container.GetChild(0);
              if (anchor.parent != container || tile == anchor || !tile.gameObject.activeSelf ||
                  (entry.Group == null ? tile.GetComponent<WButtonIconText>() == null :
                    tile.GetComponent<WBuildMenuButtonExpandable>() == null))
                throw new InvalidOperationException("Unexpected native construction tile");
              tile.SetSiblingIndex(SectionInsertion.After(anchor.GetSiblingIndex(), tile.GetSiblingIndex()));
              anchor = tile;
            }
          }
#if STARDEUS_1_0_OR_NEWER
          // Core refreshes the initial tab. Batch interactive changes once.
          if (anchor != null)
            refreshBadges = true;
#endif
          row.Contents = contents;
          return index;
        }
        catch { contents.Dispose(); throw; }
        finally
        {
          if (ReferenceEquals(lifetimeField.GetValue(menu), contents))
            lifetimeField.SetValue(menu, previous);
        }
      }

      private HeadingToolbar ToolbarState()
      {
        var state = new HeadingToolbar();
        foreach (var row in rows)
          state.Include(!HiddenRow(row), row.State.CanToggle, row.State.Count);
        return state;
      }

      private void ToggleArtwork() => ActionSafe(() =>
      {
        var batch = new PreferenceBatch<bool?>();
        batch.Put(HeaderArtLayout.HiddenKey, !hideArtwork);
        PreferenceWrites.Commit(batch);
        hideArtwork = !hideArtwork;
        UpdateRows();
      });

      private void RefreshToolbar()
      {
        var state = ToolbarState();
        counts.text = state.Counts ? T("hide", "Hide counts") : T("show", "Show counts");
        bool art = artworkButton != null;
        float part = 1f / ((state.Bulk ? 3 : 1) + (unique ? 1 : 0) + (art ? 1 : 0));
        void Place(TMP_Text item, bool show, float start, float end)
        {
          var cell = (RectTransform)item.transform.parent;
          cell.gameObject.SetActive(show);
          cell.anchorMin = new Vector2(start, 0);
          cell.anchorMax = new Vector2(end, 1);
        }
        Place(expandButton, state.Bulk, 0, part);
        Place(collapseButton, state.Bulk, part, 2 * part);
        float end = unique ? 1 - part : 1;
        Place(counts, state.Any, state.Bulk ? 2 * part : 0, art ? end - part : end);
        if (art)
        {
          artworkButton.text = hideArtwork ? T("showArt", "Show artwork") : T("hideArt", "Hide artwork");
          Place(artworkButton, true, state.Any ? end - part : 0, end);
        }
        if (unique)
          Place(editButton, true, state.Any || art ? 1 - part : 0, 1);
      }

      private void RestoreCounts(bool[] before)
      {
        if (!Active || menu.CurrentTab != tab || rows.Count != before.Length)
          return;
        for (int i = 0; i < before.Length; i++)
          rows[i].State.Count = before[i];
        UpdateRows();
        Refresh();
      }

      private void ToggleCounts()
      {
        if (busy || !Active || contentDraft != null || book != null || coloring || (prompt != null && prompt.gameObject.activeSelf))
          return;
        var before = rows.Select(r => r.State.Count).ToArray();
        busy = true;
        try
        {
          bool show = !ToolbarState().Counts;
          foreach (var row in rows)
          {
            row.State.Count = show;
            row.Label.text = row.State.Label;
          }
          UpdateRows();

          Refresh();
          var batch = new PreferenceBatch<bool?>();
          batch.Put(HeadingState.CountsKey, show);
          batch.Put(HeadingState.CountsOverride, true);
          PreferenceWrites.Commit(batch);
        }
        catch (Exception ex) { ReportFailure("Icon counts", ex); RestoreCounts(before); }
        finally { busy = false; }
      }

      private void Change(SectionView only, bool close)
      {
        if (busy || !Active || contentDraft != null || book != null || coloring || (prompt != null && prompt.gameObject.activeSelf))
          return;
        var changed = new List<SectionView>();
        busy = true;
        try
        {
          var writes = new List<string>();
          foreach (var row in rows)
          {
            if (HiddenRow(row) || (only != null && only != row) || !row.State.CanToggle)
              continue;
            if (row.State.Closed == close)
            {
              // Bulk actions are explicit even on an already auto-expanded row.
              if (only == null && row.Options.SingleVisibleExpansion)
                writes.Add(row.State.Key);
              continue;
            }
            SetFold(row, close);
            if (!Active)
              return;
            changed.Add(row);
            writes.Add(row.State.Key);
          }
          if (writes.Count == 0)
            return;
          UpdateRows();
          Refresh();
          if (!Active)
            return;
          var batch = new PreferenceBatch<bool?>();
          foreach (var key in writes)
            batch.Put(key, close);
          PreferenceWrites.Commit(batch);
        }
        catch (Exception ex)
        {
          ReportFailure("Section toggle", ex);
          for (int i = changed.Count - 1; i >= 0 && Active && menu.CurrentTab == tab; i--)
            try
            {
              SetFold(changed[i], !close);
            }
            catch (Exception failure) { ReportFailure("Fold rollback", failure); }
          if (Active && menu.CurrentTab == tab)
          {
            UpdateRows();
            Refresh();
          }
        }
        finally { busy = false; }
      }

      private void Refresh()
      {
        if (!Active)
          return;
#if STARDEUS_1_0_OR_NEWER
        if (refreshBadges && menu.CurrentTab == tab)
        {
          refreshBadges = false;
          NativeEntries.Refresh(menu);
        }
#endif
        LayoutRebuilder.MarkLayoutForRebuild(container);
        if (container.gameObject.activeInHierarchy)
          LayoutRebuilder.ForceRebuildLayoutImmediate(container);
      }
    }
  }
}








