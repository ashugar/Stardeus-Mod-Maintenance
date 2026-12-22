using System;
using System.Collections.Generic;
using System.Linq;
using Game.Systems.UIUX;
using Game.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Page = Game.Systems.ConstructionSections.PersonalLayouts.Page;
using Group = Game.Systems.ConstructionSections.PersonalLayouts.Group;
using Choice = Game.Systems.ConstructionSections.PersonalCatalog.Choice;

namespace Game.Systems.ConstructionSections
{
  public sealed partial class BuildMenuSectionsSys
  {
    private sealed partial class SectionPanel
    {
      private PersonalLayouts book;
      private Page page;
      private Group group;
      private PersonalCatalog library;
      private bool personalConflict;
      private Button personalApply;
      private string originalBook, previousBook;
      private RectTransform personalPanel;
      private TMP_Text personalEntry, pageName, groupName, sourceName, draftTitle, personalHelp, removePage, removeGroup;
      private readonly List<(Button button, Func<bool> available)> personalActions = new();
      private readonly TMP_Text[] offers = new TMP_Text[4], members = new TMP_Text[4];
      private readonly List<List<Choice>> shelves = new();
      private List<Choice> assigned;
      private int shelf, offerPage, memberPage, confirmDelete;
      private string ReadBook(string key) => The.Prefs.GetStringAutoHash(key, null);
      private void OpenPersonal()
      {
        if (!PersonalReady())
        {
          personalEntry.text = T("unavailable", "Unavailable");
          return;
        }
        PersonalLayouts model;
        bool recovering;
        try
        {
          originalBook = ReadBook(PersonalLayouts.Key);
          previousBook = ReadBook(PersonalStore.Previous);
          model = PersonalStore.OpenPreview(originalBook, previousBook, out recovering);
          if (recovering)
            Report("Invalid personal layout. Previous snapshot offered for preview.", true);
          library = new PersonalCatalog(PersonalEligible());
        }
        catch (Exception error)
        {
          personalEntry.text = T("unavailable", "Unavailable");
          ReportFailure("Personal editor read", error);
          return;
        }
        shelves.Clear();
        foreach (var category in library.Choices.GroupBy(c => c.Category))
          shelves.Add(category.OrderBy(c => c.Title, StringComparer.CurrentCultureIgnoreCase).ToList());
        shelf = Math.Max(0, shelves.FindIndex(s => s[0].Category == tab));
        offerPage = memberPage = confirmDelete = 0;
        if (personalPanel == null)
          BuildPersonal();
        personalConflict = false;
        BeginDraftView();
        book = model;
        page = book.Pages.FirstOrDefault(p => tab == "cs:" + PersonalLayouts.Owner.Length + ":" + PersonalLayouts.Owner + ":" + p.Id)
          ?? book.Pages.FirstOrDefault();
        group = page?.Groups.FirstOrDefault();
        editing = false;
        editor.gameObject.SetActive(false);
        personalPanel.gameObject.SetActive(true);
        toolbar.GetComponent<ConstructionSectionHeading>().Bands = 8;
        UpdateRows();
        ShowPersonal(recovering ? T("restored", "Previous layout preview · Apply to restore") : null);
      }

      private static string Position(int at, int count) => count == 0 ? "0/0" : (at + 1) + "/" + count;
      private static void Caption(TMP_Text text, string value, bool enabled)
      {
        text.text = value;
        text.transform.parent.GetComponent<Button>().interactable = enabled;
      }
      private List<Choice> Shelf => shelves.Count == 0 ? null : shelves[shelf];
      private string ChoiceName(Choice item) => item.Category == null ? T("unavailable", "Unavailable") + " · " + item.Title :
        item.Title + (item.Ids.Length > 1 ? " ×" + item.Ids.Length : "");

      private void ShowPersonal(string message = null)
      {
        if (book == null || !Active || menu.CurrentTab != tab)
          return;
        foreach (var action in personalActions)
          action.button.interactable = action.available();
        pageName.text = ScopeName(0) + " " + Position(book.Pages.IndexOf(page), book.Pages.Count) + " · " + (page?.Name ?? "—");
        groupName.text = ScopeName(1) + " " + (page == null ? "—" : Position(page.Groups.IndexOf(group), page.Groups.Count) + " · " + (group?.Name ?? "—"));
        Caption(removePage, confirmDelete == 1 ? T("confirmDelete", "Confirm delete") : T("delete", "Delete"), page != null);
        Caption(removeGroup, confirmDelete == 2 ? T("confirmDelete", "Confirm delete") : T("delete", "Delete"), group != null);
        assigned = library.Preview(group);
        memberPage = Math.Min(memberPage, PersonalCatalog.Pages(assigned.Count) - 1);
        var choices = Shelf;
        string category = choices == null ? "" : choices[0].Category;
        sourceName.text = choices == null ? T("unavailable", "Unavailable") :
          (colorPager != null ? colorPager.ColorTitle(category) : category) + " · " +
          Position(offerPage, PersonalCatalog.Pages(choices.Count));
        draftTitle.text = T("draftItems", "Preview · click to remove") + " (" + assigned.Count + ") · " +
          Position(memberPage, PersonalCatalog.Pages(assigned.Count));
        for (int i = 0; i < 4; i++)
        {
          var item = choices?.ElementAtOrDefault(offerPage * 4 + i);
          bool here = item != null && group != null && item.Ids.All(group.Ids.Contains);
          bool move = item != null && page != null && page.Groups.Any(g => g != group && item.Ids.Any(g.Ids.Contains));
          Caption(offers[i], item == null ? "—" : (here ? "[x] " : move ? "→ " : "+ ") + ChoiceName(item), item != null && group != null && !here);
          var member = assigned.ElementAtOrDefault(memberPage * 4 + i);
          Caption(members[i], member == null ? "—" : "− " + ChoiceName(member), member != null);
        }
        personalApply.interactable = !personalConflict;
        personalHelp.text = personalConflict ? T("layoutStale", "Layout changed. Cancel and reopen My tabs.") : message ?? (page == null ? T("newPage", "New tab") : group == null ? T("newGroup", "New section") :
          T("personalHint", "+ adds a building. → moves it from another section. Apply saves all tabs."));
        DrawDraft(false);
      }

      private void BrowsePersonal(bool pages, int step)
      {
        if (pages && book.Pages.Count > 0)
        {
          page = book.Pages[PersonalCatalog.Cycle(book.Pages.IndexOf(page), step, book.Pages.Count)];
          group = page.Groups.FirstOrDefault();
        }
        else if (!pages && page != null && page.Groups.Count > 0)
          group = page.Groups[PersonalCatalog.Cycle(page.Groups.IndexOf(group), step, page.Groups.Count)];
        memberPage = 0;
      }

      private void PersonalName(bool isPage, bool rename, bool copy = false)
      {
        if ((!isPage && page == null) || ((rename || copy) && (isPage ? page == null : group == null)))
          return;
        var model = book;
        var parent = page;
        var child = group;
        var currentName = rename || copy ? (isPage ? page.Name : group.Name) : "";
        var title = copy ? T("duplicate", "Duplicate") : rename ? T("rename", "Rename") :
          isPage ? T("newPage", "New tab") : T("newGroup", "New section");
        var hint = T("personalName", "Enter a unique name of up to 48 characters.");
        tabInput = WPopup.Create(false, null, title, null).WithInput(hint, title, currentName, value =>
        {
          if (!Active || menu.CurrentTab != tab || model != book || parent != page || child != group)
            return null;
          if (rename)
          {
            if (!book.Rename(page, isPage ? null : group, value))
              return hint;
          }
          else if (isPage)
          {
            var added = book.AddPage(value, copy ? page : null);
            if (added == null)
              return hint;
            page = added;
            group = page.Groups.FirstOrDefault();
          }
          else
          {
            var added = book.AddGroup(page, value);
            if (added == null)
              return hint;
            group = added;
          }
          memberPage = 0;
          ActionSafe(() => ShowPersonal());
          return null;
        }).WithAction(T("done", "Done"), null).WithAction2(T("cancel", "Cancel"), null).Spawn(true);
      }
      private void DeletePersonal(int kind)
      {
        if (page == null || (kind == 2 && group == null))
          return;
        if (confirmDelete != kind)
        {
          confirmDelete = kind;
          return;
        }
        confirmDelete = 0;
        book.Delete(page, kind == 1 ? null : group);
        if (kind == 1)
          page = book.Pages.FirstOrDefault();
        group = page?.Groups.FirstOrDefault();
        memberPage = 0;
      }

      private void RestorePersonal()
      {
        if (previousBook == null)
        {
          ShowPersonal(T("noBackup", "No previous layout"));
          return;
        }
        try
        {
          book = new PersonalLayouts(previousBook);
        }
        catch (FormatException ex) { ReportFailure("Personal backup decode", ex); ShowPersonal(T("unavailable", "Unavailable")); return; }
        page = book.Pages.FirstOrDefault();
        group = page?.Groups.FirstOrDefault();
        memberPage = 0;
        ShowPersonal(T("restored", "Previous layout preview · Apply to restore"));
      }

      private void FinishPersonal(bool apply)
      {
        if (apply)
        {
          if (!PersonalReady())
          {
            ShowPersonal(T("unavailable", "Unavailable"));
            return;
          }
          try
          {
            var prefs = The.Prefs;
            apply = PersonalStore.ApplyPreview(originalBook, previousBook, book, ReadBook, (key, value) =>
            {
              PreferenceWrites.SetText(prefs, key, value);
            }, The.SaveGlobalSettings, ProcessHookLifecycle.SafeInfo);
          }
          catch (StalePersonalLayoutException)
          {
            personalConflict = true;
            Report("Personal layout changed during editing. Reopen My tabs.", true);
            ShowPersonal();
            return;
          }
          catch (Exception error)
          {
            ReportFailure("Personal layout save", error);
            ShowPersonal(T("contentsFailed", "Save failed · retry"));
            return;
          }

        }
        EndDraftView(true);
        book = null;
        page = null;
        group = null;
        assigned = null;
        library = null;
        shelves.Clear();
        if (!Active || menu.CurrentTab != tab)
          return;
        personalPanel.gameObject.SetActive(false);
        toolbar.GetComponent<ConstructionSectionHeading>().Bands = 1;
        Mode(true);
        if (!apply)
        {
          RestoreDraftScroll();
          return;
        }
        // Core caches its buttons across ordinary closes. Release row decorations
        // before pooled buttons return to Core. Rebuild disposes this panel.
        try
        {
          if (colorPager != null)
            colorPager.Release();
          menu.Rebuild();
        }
        catch (Exception ex) { ReportFailure("Personal menu refresh after save", ex); }
      }

      private void BuildPersonal()
      {
        personalPanel = Layer(toolbar);
        var marker = toolbar.GetComponent<ConstructionSectionHeading>();
        TMP_Text Cell(int band, float from, float to, string name, Action action, bool custom = false)
        {
          Action click = action == null ? null : () => ActionSafe(() =>
          {
            if (book == null)
              return;
            if (!custom)
              confirmDelete = 0;
            action();
            if (!custom && book != null)
              ShowPersonal();
          });
          var label = SectionControls.Label(personalPanel, style, name, click, true, from, to);
          marker.Cell(label, band);
          return label;
        }
        void When(TMP_Text label, Func<bool> available) =>
          personalActions.Add((label.transform.parent.GetComponent<Button>(), available));
        for (int band = 0; band < 2; band++)
        {
          bool pages = band == 0;
          bool CanBrowse() => pages ? book.Pages.Count > 1 : page != null && page.Groups.Count > 1;
          When(Cell(band, 0, .06f, "<", () => BrowsePersonal(pages, -1)), CanBrowse);
          var title = Cell(band, .06f, .36f, "", null);
          When(Cell(band, .36f, .42f, ">", () => BrowsePersonal(pages, 1)), CanBrowse);
          When(Cell(band, .42f, .58f, pages ? T("newPage", "New tab") : T("newGroup", "New section"), () => PersonalName(pages, false)), () => pages || page != null);
          When(Cell(band, .58f, .71f, T("rename", "Rename"), () => PersonalName(pages, true)), () => pages ? page != null : group != null);
          if (pages)
            When(Cell(band, .71f, .84f, T("duplicate", "Duplicate"), () => PersonalName(true, false, true)), () => page != null);
          else
            When(Cell(band, .71f, .84f, T("copyGroup", "Copy to tab"), CopyPersonalGroup), () => group != null && book.Pages.Count > 1);
          int kind = band + 1;
          var delete = Cell(band, .84f, 1, "", () => { DeletePersonal(kind); ShowPersonal(); }, true);
          if (pages)
          {
            pageName = title;
            removePage = delete;
          }
          else
          {
            groupName = title;
            removeGroup = delete;
          }
        }
        void Category(int step)
        {
          shelf = PersonalCatalog.Cycle(shelf, step, shelves.Count);
          offerPage = 0;
        }
        void Browse(int step)
        {
          offerPage = PersonalCatalog.Cycle(offerPage, step, PersonalCatalog.Pages(Shelf?.Count ?? 0));
        }
        Cell(2, 0, .18f, T("prevCategory", "Previous category"), () => Category(-1));
        Cell(2, .18f, .26f, "<", () => Browse(-1));
        sourceName = Cell(2, .26f, .74f, "", null);
        Cell(2, .74f, .82f, ">", () => Browse(1));
        Cell(2, .82f, 1, T("nextCategory", "Next category"), () => Category(1));
        Cell(4, 0, .1f, "<", () => memberPage = PersonalCatalog.Cycle(memberPage, -1, PersonalCatalog.Pages(assigned.Count)));
        draftTitle = Cell(4, .1f, .9f, "", null);
        Cell(4, .9f, 1, ">", () => memberPage = PersonalCatalog.Cycle(memberPage, 1, PersonalCatalog.Pages(assigned.Count)));
        for (int i = 0; i < 4; i++)
        {
          int slot = i;
          offers[i] = Cell(3, i * .25f, (i + 1) * .25f, "", () =>
          {
            var item = Shelf?.ElementAtOrDefault(offerPage * 4 + slot);
            if (item == null || group == null)
              return;
            book.Assign(page, group, item.Ids);
            int index = library.Preview(group).FindIndex(c => c.Ids.Contains(item.Ids[0]));
            memberPage = Math.Max(0, index / 4);
          });
          members[i] = Cell(5, i * .25f, (i + 1) * .25f, "", () =>
          {
            var item = assigned.ElementAtOrDefault(memberPage * 4 + slot);
            if (item != null)
              book.Remove(group, item.Ids);
          });
        }
        personalHelp = Cell(6, 0, .52f, "", null);
        Cell(6, .52f, .76f, T("recoverPersonal", "Restore previous"), () => { confirmDelete = 0; RestorePersonal(); }, true);
        personalApply = Cell(6, .76f, .88f, T("apply", "Apply"), () => { confirmDelete = 0; FinishPersonal(true); }, true).transform.parent.GetComponent<Button>();
        Cell(6, .88f, 1, T("cancel", "Cancel"), () => FinishPersonal(false), true);
        draftStatus = Cell(7, 0, 1, "", null);
        marker.Bind();
      }

      private void CopyPersonalGroup()
      {
        if (group == null)
          return;
        var model = book;
        var source = group;
        var hint = T("copyHint", "Enter the name of another personal tab. The section name and buildings must be unused there.");
        tabInput = WPopup.Create(false, null, T("copyGroup", "Copy to tab"), null)
          .WithInput(hint, T("scopeTab", "Tab"), "", value =>
          {
            if (!Active || menu.CurrentTab != tab || model != book || source != group)
              return null;
            var dest = book.Pages.FirstOrDefault(p => string.Equals(p.Name, value?.Trim(), StringComparison.OrdinalIgnoreCase));
            if (!book.CopyGroup(page, source, dest, out var added))
              return hint;
            page = dest;
            group = added;
            memberPage = 0;
            ActionSafe(() => ShowPersonal());
            return null;
          }).WithAction(T("done", "Done"), null).WithAction2(T("cancel", "Cancel"), null).Spawn(true);
      }
    }
  }
}
