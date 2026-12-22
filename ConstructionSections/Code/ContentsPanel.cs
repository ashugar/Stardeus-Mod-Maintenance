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
    private sealed partial class SectionPanel
    {
      private Organization organization, contentDraft;
      private Dictionary<string, string[]> catalog;
      private RectTransform contentsPanel;
      private SectionView focusRow;
      private string focusItem;
      private readonly HashSet<string> picked = new();
      private TMP_Text rowCaption, itemCaption, visibility, markItem, batchPin, batchHide, saveContents;
      private string SectionId => focusRow.State.Token;
      private TabPreferences Buildings => contentDraft.Items(SectionId);
      private SectionView pinRow;
      private static readonly string PinToken = HeadingState.Encode(PinIdentity);
      private const string PinIdentity = "internal:ConstructionSections.Pinned.v1";
      private readonly Dictionary<string, SectionView> sources = new();
      private readonly Dictionary<BuildMenuGroups.Entry, SectionView> origins = new();
      private string[] originNames = Array.Empty<string>();
      private BranchLayout branches;

      // Keep the contents editor and building keys leaf-only. Insert a single
      // parent at the first eligible child, before loading the saved row order.
      private void AddParents()
      {
        if (!unique || !rows.Any(r => r.Options.Parent != null))
          return;
        var groups = new Dictionary<string, SectionView>(StringComparer.Ordinal);
        var leaves = rows.ToArray();
        rows.Clear();
        foreach (var row in leaves)
        {
          var spec = row.Options.Parent;
          if (spec != null)
          {
            if (!groups.TryGetValue(spec.Identity, out var group))
            {
              group = new SectionView
              {
                Children = new List<SectionView>(),
                Options = spec.Display,
                Items = new List<BuildMenuGroups.Entry>(),
                State = new HeadingState(tab, spec.Identity, spec.Title, 0, spec.Display, Read)
              };
              groups.Add(spec.Identity, group);
              rows.Add(group);
            }
            group.Options = group.Options.CommonArtwork(spec.Display);
            group.Children.Add(row);
            row.Parent = group;
          }
          rows.Add(row);
        }
      }

      private void ProjectBranches()
      {
        if (!rows.Any(r => r.Children != null))
          return;
        branches = new BranchLayout(rows.Where(r => r.Children == null)
          .Select(r => (r.State.Token, r.Parent?.State.Token, r.Items.Count)), PinToken);
        foreach (var row in rows)
          if (row.Children != null)
          {
            row.State.Icons = branches.Total(row.State.Token);
            if (row.Header != null)
              row.Header.gameObject.SetActive(!HiddenRow(row));
          }
      }

      private static bool Suppressed(SectionView row) => row.Parent?.State.Closed == true;

      private void ShowChildren(SectionView group, bool show)
      {
        foreach (var child in group.Children)
        {
          bool visible = show && !HiddenRow(child);
          child.Header.gameObject.SetActive(visible);
          if (!visible || child.State.Closed)
          {
            child.Contents?.Dispose();
            child.Contents = null;
            child.Tiles.Clear();
          }
          else if (child.Contents == null)
            Spawn(child, 0, child.Header);
          if (!Active || menu.CurrentTab != tab)
            return;
        }
      }

      private bool HiddenRow(SectionView row) => row.Children != null
        ? row.State.Icons == 0 : organization != null && row.Items.Count == 0;

      private void PrepareContents()
      {
        if (!unique)
          return;
        catalog = new Dictionary<string, string[]>();
        foreach (var row in rows)
        {
          if (row.Children != null)
            continue;
          row.Original = row.State.Title;
          row.Catalog = new Dictionary<string, BuildMenuGroups.Entry>();
          var ids = new List<string>();
          foreach (var entry in row.Items)
          {
            var id = Palette.Identity(entry.Def?.Id, entry.Group ?? entry.Def?.BuildGroup);
            if (id.Length < 2 || row.Catalog.ContainsKey(id))
            {
              Report("Ambiguous building identity. Contents editing disabled for " + tab, true);
              return;
            }
            row.Catalog.Add(id, entry);
            ids.Add(id);
          }
          if (ids.Count == 0)
            return;
          catalog.Add(row.State.Token, ids.ToArray());
          sources.Add(row.State.Token, row);
          foreach (var entry in row.Items)
            origins.Add(entry, row);
        }
        string saved = null;
        try
        {
          saved = The.Prefs.GetStringAutoHash(Organization.Key(tab), null);
        }
        catch (Exception ex) { ReportFailure("Contents read", ex); return; }
        organization = new Organization(saved, catalog);
        var options = new HeadingOptions();
        var title = T("pinHeading", "Pinned");
        pinRow = new SectionView
        {
          Options = options,
          Original = title,
          Items = new List<BuildMenuGroups.Entry>(),
          State = new HeadingState(tab, PinIdentity, title, 0, options, Read)
        };
        rows.Add(pinRow);
        Project(organization);
      }

      private void Project(Organization model)
      {
        foreach (var row in rows)
        {
          if (row.Children != null)
            continue;
          var id = row.State.Token;
          bool synthetic = row == pinRow;
          row.State.Title = synthetic ? row.Original : model.Sections.Alias(id) ?? row.Original;
          var next = synthetic
            ? model.Pins().Select(pair => sources[pair.section].Catalog[pair.id]).ToList()
            : model.Ordinary(id).Select(key => row.Catalog[key]).ToList();
          bool renamed = false;
          if (synthetic)
          {
            // Source rows precede this row, so aliases already match the draft.
            var names = next.Select(e => origins[e].State.Title).ToArray();
            renamed = !names.SequenceEqual(originNames);
            originNames = names;
          }
          row.State.Icons = next.Count;
          if (row.Header != null)
            row.Header.gameObject.SetActive(next.Count != 0 && !Suppressed(row));
          if (!renamed && row.Items.SequenceEqual(next) && (row.Header == null || row.State.Closed ||
              next.Count == 0 || row.Contents != null))
            continue;
          row.Items = next;
          if (row.Header == null || row.State.Closed || Suppressed(row))
            continue;
          row.Contents?.Dispose();
          row.Contents = null;
          row.Tiles.Clear();
          if (!Active || menu.CurrentTab != tab)
            return;
          if (next.Count != 0)
            Spawn(row, 0, row.Header);
        }
        ResolveExpansion();
      }

      // The projected catalog already excludes hidden items and respects native eligibility.
      private void ResolveExpansion()
      {
        ProjectBranches();
        if (!unique || !rows.Any(r => r.Options.SingleVisibleExpansion))
          return;
        bool single = rows.Count(r => r != pinRow && r.Items.Count != 0) == 1;
        foreach (var row in rows)
        {
          if (!row.Options.SingleVisibleExpansion || !row.State.CanToggle)
            continue;
          var state = row.State;
          state.ResolveDefault(row.Options, branches?.Only(state.Token) ?? (single && row.Items.Count != 0));
          bool close = Read(state.Key, state.DefaultClosed);
          if (state.Closed == close)
            continue;
          if (row.Header == null)
            state.SetClosed(close);
          else
          {
            SetFold(row, close);
            if (!Active || menu.CurrentTab != tab)
              return;
          }
        }
      }

      private void OpenContents()
      {
        if (contentsPanel == null)
          BuildContents();
        contentDraft = new Organization(organization.Save(), catalog);
        editing = false;
        editor.gameObject.SetActive(false);
        contentsPanel.gameObject.SetActive(true);
        toolbar.GetComponent<ConstructionSectionHeading>().Bands = 5;
        BrowseRow(0);
        UpdateRows();
      }

      private void BrowseRow(int delta)
      {
        var order = choices.Visible(present).ToList();
        int i = delta == 0 ? 0 : (order.IndexOf(SectionId) + delta + order.Count) % order.Count;
        focusRow = rows.First(row => row.State.Token == order[i]);
        picked.Clear();
        focusItem = Buildings.Order.First();
        DescribeContents();
      }

      private void BrowseItem(int delta)
      {
        var order = Buildings.Order.ToList();
        focusItem = order[(order.IndexOf(focusItem) + delta + order.Count) % order.Count];
      }

      private string[] Targets() => picked.Count == 0 ? new[] { focusItem } : picked.ToArray();

      private void DescribeContents()
      {
        var order = Buildings.Order.ToList();
        var entry = focusRow.Catalog[focusItem];
        var def = entry.Def ?? entry.Members[0];
        string Flag(bool hidden) => hidden ? T("hiddenTab", "[Hidden]") + " " : "";
        bool hidden = contentDraft.Sections.Hidden(SectionId);
        rowCaption.text = ScopeName(1) + " · " + (choices.Visible(present).ToList().IndexOf(SectionId) + 1) + "/" + catalog.Count +
          "  " + Flag(hidden) + focusRow.State.Title;
        visibility.text = hidden ? T("showTab", "Show") : T("hideTab", "Hide");
        var pins = contentDraft.Pins().ToList();
        int position = pins.IndexOf((SectionId, focusItem));
        var pinLabel = position < 0 ? T("pinned", "[Pinned]") : T("pinHeading", "Pinned") + " " + (position + 1) + "/" + pins.Count;
        itemCaption.text = ScopeName(2) + " · " + (order.IndexOf(focusItem) + 1) + "/" + order.Count + "  " +
          Flag(Buildings.Hidden(focusItem)) + (Buildings.Pinned(focusItem) ? pinLabel + " " : "") +
          (def.NameT ?? def.Id) + (entry.Group != null ? " ×" + entry.Members.Count : "");
        markItem.text = (picked.Contains(focusItem) ? "[X] " : "[ ] ") + picked.Count + " " + T("selected", "selected");
        batchPin.text = Targets().All(Buildings.Pinned) ? T("unpin", "Unpin") : T("pin", "Pin");
        batchHide.text = Targets().All(Buildings.Hidden) ? T("showTab", "Show") : T("hideTab", "Hide");
        saveContents.text = T("apply", "Apply");
      }

      private void PreviewContents(Action edit)
      {
        var prior = contentDraft.Save();
        try
        {
          edit();
          Project(contentDraft);
        }
        catch
        {
          contentDraft = new Organization(prior, catalog);
          Project(contentDraft);
          UpdateRows();
          Refresh();
          throw;
        }
        if (!Active || menu.CurrentTab != tab)
          return;
        UpdateRows();
        DescribeContents();
      }

      private void FinishContents(bool save)
      {
        if (save)
        {
          var key = Organization.Key(tab);
          var prefs = The.Prefs;
          try
          {
            PreferenceWrites.Text(key, contentDraft.Save());
          }
          catch (Exception ex)
          {
            saveContents.text = T("contentsFailed", "Save failed · retry");
            ReportFailure("Contents save", ex);
            return;
          }
          organization = contentDraft;
          ProcessHookLifecycle.SafeInfo("[ConstructionSections] Contents saved for " + tab + " · " + organization.Summary());
        }
        else
          Project(organization);
        contentDraft = null;
        if (!Active || menu.CurrentTab != tab)
          return;
        contentsPanel.gameObject.SetActive(false);
        toolbar.GetComponent<ConstructionSectionHeading>().Bands = 1;
        Mode(true);
      }

      private void RenameSection()
      {
        var model = contentDraft;
        var id = SectionId;
        var original = focusRow.Original;
        var alias = model.Sections.Alias(id);
        tabInput = WPopup.Create(false, null, T("renameSection", "Rename section"), null)
          .WithInput(T("tabInput", "Up to 48 characters. Leave blank for the original name."), original, alias ?? original, value =>
          {
            if (!Active || menu.CurrentTab != tab || contentDraft != model || SectionId != id)
              return null;
            var name = (value ?? "").Trim();
            if (name == original)
              name = "";
            if (name != (alias ?? "") && !model.Sections.Rename(id, name))
              return T("badTabName", "Invalid name");
            ActionSafe(() => PreviewContents(() => { }));
            return null;
          }).WithAction(T("done", "Done"), null).WithAction2(T("cancel", "Cancel"), null).Spawn(true);
      }
      private void BuildContents()
      {
        contentsPanel = Layer(toolbar);
        var marker = toolbar.GetComponent<ConstructionSectionHeading>();
        TMP_Text Cell(int band, float left, float right, string label, Action act, bool change = false)
        {
          Action click = act == null ? null : () => ActionSafe(() =>
          {
            if (contentDraft == null)
              return;
            if (change)
              PreviewContents(act);
            else
            {
              act();
              if (band != 4 && contentDraft != null && Active)
                DescribeContents();
            }
          });
          var text = SectionControls.Label(contentsPanel, style, label, click, true, left, right);
          marker.Cell(text, band);
          return text;
        }
        Cell(0, 0, .15f, T("prev", "Previous"), () => BrowseRow(-1));
        rowCaption = Cell(0, .15f, .55f, "", null);
        Cell(0, .55f, .7f, T("next", "Next"), () => BrowseRow(1));
        Cell(0, .7f, .88f, T("renameSection", "Rename section"), RenameSection);
        visibility = Cell(0, .88f, 1, "", () => contentDraft.Sections.ToggleHidden(SectionId), true);
        Cell(1, 0, .15f, T("prev", "Previous"), () => BrowseItem(-1));
        itemCaption = Cell(1, .15f, .55f, "", null);
        Cell(1, .55f, .7f, T("next", "Next"), () => BrowseItem(1));
        Cell(1, .7f, .85f, T("moveLeft", "Move left"), () => contentDraft.MoveItem(SectionId, focusItem, -1), true);
        Cell(1, .85f, 1, T("moveRight", "Move right"), () => contentDraft.MoveItem(SectionId, focusItem, 1), true);
        markItem = Cell(2, 0, .2f, "", () => { if (!picked.Add(focusItem)) picked.Remove(focusItem); });
        Cell(2, .2f, .4f, T("selectAll", "Select all"), () => picked.UnionWith(Buildings.Order));
        Cell(2, .4f, .6f, T("clearSelection", "Clear selection"), picked.Clear);
        batchPin = Cell(2, .6f, .8f, "", () => contentDraft.Batch(SectionId, Targets(), true, !Targets().All(Buildings.Pinned)), true);
        batchHide = Cell(2, .8f, 1, "", () => contentDraft.Batch(SectionId, Targets(), false, !Targets().All(Buildings.Hidden)), true);
        Cell(3, 0, .74f, T("contentsTip", "Move affects the current building. Pin and Hide affect checked buildings or the current building when none are checked."), null);
        Cell(3, .74f, .86f, T("byName", "A–Z"), () => contentDraft.SortSection(SectionId, id =>
        {
          var entry = focusRow.Catalog[id];
          var def = entry.Def ?? entry.Members[0];
          return def.NameT ?? def.Id;
        }), true);
        Cell(3, .86f, 1, T("variantsFirst", "Variants first"), () => contentDraft.SortSection(SectionId, id => focusRow.Catalog[id].Group != null ? "0" : "1"), true);
        Cell(4, 0, .25f, T("resetSection", "Reset section"), () => { contentDraft.Reset(SectionId); picked.Clear(); }, true);
        Cell(4, .25f, .5f, T("resetContents", "Reset tab contents"), () => { contentDraft = new Organization(null, catalog); picked.Clear(); }, true);
        saveContents = Cell(4, .5f, .75f, T("apply", "Apply"), () => FinishContents(true));
        Cell(4, .75f, 1, T("cancel", "Cancel"), () => FinishContents(false));
        marker.Bind();
      }
    }
  }
}
