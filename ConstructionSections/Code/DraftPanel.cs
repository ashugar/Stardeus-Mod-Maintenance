using System;
using System.Collections.Generic;
using System.Linq;
using Game.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DraftRow = Game.Systems.ConstructionSections.DraftProjection.Row;

namespace Game.Systems.ConstructionSections
{
  public sealed partial class BuildMenuSectionsSys
  {
    private sealed partial class SectionPanel
    {
      private sealed class DraftBlock
      {
        internal DraftRow Model;
        internal SectionView View;
        internal bool Focused;
        internal readonly List<RectTransform> Roots = new();
        internal void Clear()
        {
          foreach (var tile in View.Tiles)
            tile.Clear();
          foreach (var rect in Roots)
            SectionControls.Destroy(rect);
          Roots.Clear();
        }
      }

      private readonly Dictionary<string, DraftBlock> blocksByToken = new(StringComparer.Ordinal);
      private readonly List<RectTransform> suspended = new();
      private ScrollRect draftScroll;
      private float priorScroll;
      private TMP_Text draftStatus;
      private string lastBook, lastPage, lastGroup;
      private bool editingDraft;

      private bool OwnScroll => draftScroll != null && draftScroll.vertical && draftScroll.content != null && container != null &&
        (draftScroll.content == container || container.IsChildOf(draftScroll.content));
      private void BeginDraftView()
      {
        draftScroll = container.GetComponentInParent<ScrollRect>();
        priorScroll = OwnScroll ? draftScroll.verticalNormalizedPosition : 1;
        if (float.IsNaN(priorScroll) || float.IsInfinity(priorScroll))
          priorScroll = 1;
        editingDraft = true;
        lastBook = lastPage = lastGroup = null;
        void Suspend(RectTransform root)
        {
          if (root == null || root.parent != container || !root.gameObject.activeSelf)
            return;
          suspended.Add(root);
          root.gameObject.SetActive(false);
        }
        try
        {
          AttachReturn();
          if (OwnScroll)
            draftScroll.StopMovement();
          foreach (var row in rows)
          {
            Suspend(row.Header);
            foreach (var tile in row.Tiles)
              Suspend(tile.Rect);
          }
        }
        catch { EndDraftView(true); throw; }
      }

      private void EndDraftView(bool restore)
      {
        if (!editingDraft)
          return;
        editingDraft = false;
        DetachReturn();
        try
        {
          if (colorPager != null)
            colorPager.CancelTabs(lease);
        }
        catch (Exception error) { TabWarning(error); }
        foreach (var block in blocksByToken.Values)
          try
          {
            block.Clear();
          }
          catch (Exception error) { TabWarning(error); }
        blocksByToken.Clear();
        // On teardown Core disposes the original child lifetimes and pools the buttons.
        // Only a live editor returning to this same content may reactivate them.
        if (restore && Active && menu.CurrentTab == tab)
          foreach (var root in suspended)
            if (root != null && root.parent == container)
              root.gameObject.SetActive(true);
        suspended.Clear();
        lastBook = lastPage = lastGroup = null;
      }

      private void RestoreDraftScroll()
      {
        if (!Active || !OwnScroll || menu.CurrentTab != tab)
          return;
        Refresh();
        LayoutRebuilder.ForceRebuildLayoutImmediate(draftScroll.content);
        draftScroll.StopMovement();
        draftScroll.verticalNormalizedPosition = Mathf.Clamp01(priorScroll);
      }

      private void BackToEditor() => ActionSafe(() =>
      {
        SyncReturn();
        if (!editingDraft || !OwnScroll || returnHost == null || !returnHost.gameObject.activeSelf)
          return;
        draftScroll.StopMovement();
        draftScroll.verticalNormalizedPosition = 1;
        SyncReturn();
        if (draftScroll.verticalNormalizedPosition < .999f)
          ScrollWarning("Return request did not reach the top.");
        else
          Report("My tabs: Scroll to editor reached the top.");
      });

      private void FollowDraft(DraftBlock block)
      {
        if (!OwnScroll || !Active || menu.CurrentTab != tab)
          return;
        Refresh();
        var content = draftScroll.content;
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        var viewport = draftScroll.viewport != null ? draftScroll.viewport : (RectTransform)draftScroll.transform;
        float height = viewport.rect.height;
        float limit = content.rect.height - height;
        if (limit <= 0 || height <= 0)
          return;
        float current = (1 - Mathf.Clamp01(draftScroll.verticalNormalizedPosition)) * limit;
        float next = 0;
        if (block != null)
        {
          var rect = block.View.Header;
          float top = content.rect.yMax - content.InverseTransformPoint(rect.TransformPoint(
            new Vector3(0, rect.rect.yMax, 0))).y;
          float span = rect.rect.height + (block.View.Tiles.Count > 0 ? block.View.Tiles[0].Rect.rect.height : 0) + 8;
          next = DraftProjection.Follow(current, limit, height, top, span);
        }
        draftScroll.StopMovement();
        draftScroll.verticalNormalizedPosition = 1 - next / limit;
      }

      private void PickPersonal(string id) => ActionSafe(() =>
      {
        if (!editingDraft || book == null)
          return;
        var next = book.Pages.FirstOrDefault(p => DraftProjection.Key(p) == id);
        if (next == null)
        {
          personalHelp.text = T("personalOnly", "Select a personal tab or finish editing first.");
          return;
        }
        if (next == page)
          return;
        page = next;
        group = page.Groups.FirstOrDefault();
        memberPage = confirmDelete = 0;
        ShowPersonal();
      });

      private void DrawDraft(bool theme)
      {
        if (!editingDraft || book == null || !Active || menu.CurrentTab != tab)
          return;
        try
        {
          string key = DraftProjection.Key(page);
          string snapshot = book.Save();
          if (!theme && lastBook == snapshot && key == lastPage && lastGroup == group?.Id)
            return;
          bool switched = key != lastPage || lastBook == null;
          bool focusChanged = switched || lastGroup != group?.Id;
          bool dirty = snapshot != (originalBook ?? "v1");
          draftStatus.text = (dirty ? T("draftDirty", "Preview · Unsaved changes") : T("draftLive", "Preview")) +
            "  /  " + (page?.Name ?? T("newPage", "New tab"));
          if (page != null && page.Groups.Count == 0)
            draftStatus.text += "  ·  " + T("newGroup", "New section");
          if (switched || colorPager == null || !colorPager.ColorPicking(lease))
          {
            if (colorPager == null || colorPager.Preferences == null ||
              !colorPager.PreviewTabs(lease, colorPager.Preferences, key, PickPersonal))
            {
              draftStatus.text += " · " + T("draftFocusLost", "Tab outline unavailable");
              Report("Personal preview: tab outline unavailable.", true);
            }
          }

          var projection = DraftProjection.Build(page, PersonalEligible(), ReadBook, Read);
          var wanted = new HashSet<string>(projection.Select(r => r.Token), StringComparer.Ordinal);
          bool rearrange = false;
          foreach (var token in blocksByToken.Keys.Where(k => theme || switched || !wanted.Contains(k)).ToList())
          {
            blocksByToken[token].Clear();
            blocksByToken.Remove(token);
            rearrange = true;
          }
          DraftBlock focus = null;
          foreach (var model in projection)
          {
            bool selected = group != null && model.GroupId == group.Id;
            if (!blocksByToken.TryGetValue(model.Token, out var block) || block.Focused != selected ||
              !DraftProjection.Same(block.Model, model))
            {
              block?.Clear();
              block = new DraftBlock { Model = model, Focused = selected, View = new SectionView() };
              blocksByToken[model.Token] = block;
              BuildDraftBlock(block, key);
              rearrange = true;
            }
            if (selected)
              focus = block;
          }
          if (rearrange)
            foreach (var model in projection)
              foreach (var root in blocksByToken[model.Token].Roots)
                root.SetAsLastSibling();
          if (focusChanged || rearrange)
            FollowDraft(focus);
          SyncReturn(theme);
          lastBook = snapshot;
          lastGroup = group?.Id;
          lastPage = key;
        }
        catch (Exception error)
        {
          foreach (var block in blocksByToken.Values)
            block.Clear();
          blocksByToken.Clear();
          lastBook = null;
          draftStatus.text = T("draftUnavailable", "Preview unavailable. Cancel and reopen My tabs.");
          ReportFailure("Personal preview", error);
        }
      }
      private void BuildDraftBlock(DraftBlock block, string key)
      {
        var model = block.Model;
        var view = block.View;
        RectTransform CreateRoot(string name)
        {
          var rect = SectionControls.Create(container, name);
          block.Roots.Add(rect);
          return rect;
        }
        view.Header = CreateRoot("CS draft heading");
        view.Marker = view.Header.gameObject.AddComponent<ConstructionSectionHeading>();
        view.PreviewTab = Palette.Tab(key);
        view.PreviewToken = model.Token;
        view.Options = new HeadingOptions();
        view.State = new HeadingState(key, model.Token, model.Title, model.Items.Count, view.Options, (_, fallback) => fallback);
        view.State.Count = model.Count;
        bool folded = model.Closed && !block.Focused;
        view.State.SetClosed(folded);
        var text = (block.Focused ? "▶ " : "") + (model.PinnedHeading ? T("pinned", "[Pinned]") + " " : "") + model.Title;
        if (model.Hidden)
          text += " · " + T("hiddenTab", "[Hidden]");
        else if (model.Items.Count == 0)
        {
          int total = model.Assigned;
          text += " · " + (total == 0 ? T("draftEmpty", "No buildings assigned") : T("draftNone", "No visible buildings"));
        }
        if (model.Unavailable > 0)
          text += " · " + T("unavailable", "Unavailable") + " " + model.Unavailable;
        if (model.Closed)
          text += " · " + T("draftFolded", "Collapsed");
        if (model.Count)
          text += " (" + model.Items.Count + ")";
        view.Label = SectionControls.Label(view.Header, style, text, null);
        if (block.Focused)
        {

          var stripe = Paint.Layer(view.Header, "CS draft focus");
          stripe.color = NativeTheme.Basis(true, true);
          stripe.rectTransform.anchorMax = new Vector2(0, 1);
          stripe.rectTransform.offsetMax = new Vector2(4, 0);
        }
        view.Marker.Bind();
        if (!folded)
          foreach (var item in model.Items)
            view.Tiles.Add(MakeDraftTile(CreateRoot("CS draft building"), item));
        view.Marker.Items = view.Tiles.Count;
        PaintRow(view, model.PinnedHeading);
      }
    }
  }
}
