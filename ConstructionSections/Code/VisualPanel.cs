using System;
using System.Collections.Generic;
using System.Linq;
using Game.Systems.UIUX;
using Game.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Systems.ConstructionSections
{
  public sealed partial class BuildMenuSectionsSys
  {
    private sealed class TileView
    {
      internal string Id;
      internal TMP_Text Label, Badge;
      internal RectTransform Rect;
      internal TintLease PaintLease;
      internal readonly object Token = new object();
      internal void Clear()
      {
        if (PaintLease != null)
          PaintLease.Release(Token);
      }
    }

    private sealed partial class SectionPanel
    {
      private readonly ColorDraft draft = Paint.Draft();
      private TabPager colorPager;
      private Dictionary<string, string> tabDefaults;
      private string tabPrefix;
      internal void SetAppearance(WeakReference<TabPager> pager, ShortcutTab shortcut)
      {
        if (pager != null)
          pager.TryGetTarget(out colorPager);
        tabDefaults = shortcut?.Colors;
      }
      private void ReleaseColors()
      {
        ReleaseScopeDropdown();
        draft.Cancel();
        try
        {
          EndColorTargets();
        }
        catch (Exception ex) { TabWarning(ex); }
        foreach (var row in rows)
        foreach (var tile in row.Tiles)
          try
          {
            tile.Clear();
          }
          catch (Exception ex) { TabWarning(ex); }
      }

      private void BindTileView(SectionView row, BuildMenuGroups.Entry entry, int target, Lifetime contents)
      {
        var rect = container.GetChild(target) as RectTransform;
        if (rect == null || !rect.gameObject.activeSelf)
          return;
        var button = entry.Group == null ? rect.GetComponent<WButtonIconText>() :
          rect.GetComponent<WBuildMenuButtonExpandable>()?.Button;
        if (button == null)
          return;
        var tile = new TileView
        {
          Rect = rect,
          Label = button.Text,
          Id = Palette.Identity(entry.Def?.Id, entry.Group ?? entry.Def?.BuildGroup)
        };
        if (row == pinRow)
        {
          var origin = origins[entry];
          tile.Id = origin.State.Token + ":" + tile.Id;
          BindOrigin(tile, origin, contents);
        }
        row.Tiles.Add(tile);
        contents.OnDispose(tile.Clear);
      }

      private void BindOrigin(TileView tile, SectionView source, Lifetime contents)
      {
        // Core rewires the codex target when the player picks a variant. Keep
        // our hover callback on a separate child, away from the expand arrow.
        var host = SectionControls.Create(tile.Rect, "Pinned origin");
        contents.OnDispose(() => SectionControls.Destroy(host));
        host.anchorMin = host.anchorMax = host.pivot = new Vector2(0, 1);
        host.anchoredPosition = new Vector2(2, -2);
        host.sizeDelta = new Vector2(20, 20);
        tile.Badge = SectionControls.Label(host, style, "i", null, true);
        tile.Badge.fontSize = 13;
        var cell = (RectTransform)tile.Badge.transform.parent;
        cell.GetComponent<Image>().raycastTarget = true;
        string Plain(string text) => text.Replace("<", "‹").Replace(">", "›");
        var title = colorPager != null ? colorPager.ColorTitle(tab) : tab;
        var tip = T("pinOrigin", "Original section") + " · " + Plain(source.State.Title) + "\n" +
          T("pinTabName", "Pinned in") + " · " + Plain(title ?? tab);
        Tooltip.CreateFor(contents, menu, cell, tip);
      }

      private string RowKey(SectionView row) => Palette.Row(row.PreviewTab ?? tabPrefix, row.PreviewToken ?? row.State.Token);
      private string Resolve(string field, SectionView row = null, TileView tile = null)
      {
        if (Palette.Bar.Contains(field))
          return draft.Get(Palette.Global + field + ".");
        var prefix = row == null ? null : RowKey(row);
        return draft.Resolve(field, row?.PreviewTab ?? tabPrefix, prefix, tile == null ? null : Palette.Item(prefix, tile.Id),
          row?.PreviewTab == null ? tabDefaults : null, row?.Options.Colors);
      }

      private void PaintRow(SectionView row, bool pinned)
      {
        var label = row.Label;
        var head = Resolve("Heading", row);
        if (pinned)
          head = Resolve("Pinned", row) ?? head;
        var bg = label.transform.parent.GetComponent<Image>();
        NativeTheme.PaintHeading(bg, head);
        var basis = NativeTheme.Panel;
        var ink = Resolve("Text", row);
        var count = Resolve("Count", row);
        var surface = head ?? (ink != null || count != null ? Paint.Hex(NativeTheme.Heading) : null);
        label.color = Paint.Ink(ink, ink == null ? head : surface, NativeTheme.HeadingText, basis, 1, draft.Mode);
        label.richText = count != null && row.State.Count;
        if (label.richText)
        {
          var value = Paint.Hex(Paint.Ink(count, surface, label.color, basis, 1, draft.Mode));
          var text = label.text.Replace('<', '‹').Replace('>', '›');
          int start = text.LastIndexOf(" (", StringComparison.Ordinal);
          if (start >= 0)
          {
            var title = Paint.Hex(label.color);
            label.color = Color.white;
            label.text = "<color=#" + title + ">" + text.Substring(0, start) + "</color> <color=#" + value + ">" + text.Substring(start + 1) + "</color>";
          }
        }
        if (!hideArtwork && row.Artwork == null && row.Options.Artwork != null && row.Header.gameObject.activeSelf)
        {
          var texture = artworkAssets?.Get(row.Options.Artwork, true);
          if (texture != null)
            row.Artwork = HeaderArtwork.Create(label, texture);
        }
        if (row.Artwork != null)
          row.Artwork.PaintLabel(label, head == null ? NativeTheme.Heading : Paint.ColorOf(head), hideArtwork);
        var content = Resolve("Content", row);
        if (content != null && row.Marker.ColorArea == null)
        {
          var area = Paint.Layer(row.Header, "CS section tint").rectTransform;
          area.SetAsFirstSibling();
          area.anchorMin = Vector2.zero;
          area.anchorMax = new Vector2(1, 0);
          area.pivot = new Vector2(.5f, 1);
          area.anchoredPosition = area.sizeDelta = Vector2.zero;
          row.Marker.ColorArea = area;
        }
        if (row.Marker.ColorArea != null)
        {
          row.Marker.ColorArea.gameObject.SetActive(content != null && !row.State.Closed);
          if (content != null)
            row.Marker.ColorArea.GetComponent<Image>().color = Paint.ColorOf(content, .65f);
        }
        foreach (var tile in row.Tiles)
        {
          if (tile.Badge != null)
            NativeTheme.Control(tile.Badge);
          if (tile.Rect == null || tile.Rect.parent != container || !tile.Rect.gameObject.activeSelf)
            continue;
          tile.PaintLease = TintLease.Set(tile.Rect, tile.Token, tile.Label, Resolve("Button", row, tile),
            Resolve("Border", row, tile), Resolve("Name", row, tile), draft.Mode);
        }
      }
    }
  }
}



