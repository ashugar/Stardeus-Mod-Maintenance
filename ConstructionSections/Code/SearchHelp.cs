using Game.Systems.UIUX;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Systems.ConstructionSections
{
  internal sealed partial class TabPager
  {
    private RectTransform helpHost, searchAnchor;
    private TMP_Text helpLabel;
    internal RectTransform HelpAnchor => helpHost;
    internal event System.Action<float> BannerSpace;
    private float available = -1;

    private void ReportSpace(float space)
    {
      if (available == space)
        return;
      available = space;
      BannerSpace?.Invoke(space);
    }

    internal float BannerWidth => available;

    internal static float SpaceForTools(float right, float left, float scale, bool show) =>
      show && scale > 0 ? (right - left) / scale - 27 : 0;

    internal void BindSearchHelp(WInput input)
    {
      if (input == null || input.InputField == null || input.InputField.textComponent == null)
      {
        DropSearchHelp();
        return;
      }
      if (helpHost != null && searchAnchor == input.Rect && helpHost.parent == input.Rect.parent)
        return;
      DropSearchHelp();
      searchAnchor = input.Rect;
      helpHost = SectionControls.Create(searchAnchor.parent, "CS search help");
      helpHost.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
      helpHost.anchorMin = helpHost.anchorMax = helpHost.pivot = new Vector2(0, .5f);
      helpHost.sizeDelta = new Vector2(24, 24);
      helpLabel = SectionControls.Label(helpHost, input.InputField.textComponent, "?", null, true);
      var cell = (RectTransform)helpLabel.transform.parent;
      cell.GetComponent<Image>().raycastTarget = true;
      var tip = string.Join("\n", new[]{
        PanelText.Get("findName","Building name")+"   Bed",
        PanelText.Get("findMod","Source mod")+"   mod:\"Hotel and Hospitality\"",
        PanelText.Get("findTab","Tab")+"   tab:Floors",
        PanelText.Get("findSection","Section")+"   section:Dining",
        PanelText.Get("findPin","Pinned building")+"   is:pinned",
        PanelText.Get("findHide","Hidden building")+"   is:hidden",
        PanelText.Get("findCost","Material")+"   material:Steel",
        PanelText.Get("findId","Exact ID")+"   id:BedSteel",
        PanelText.Get("findBoth","Match all")+"   chair material:Steel",
        PanelText.Get("findHint","Quote phrases. Click a result to build.")});
      Tooltip.CreateFor(lifetime, menu, cell, tip);
      PositionSearchHelp();
    }

    private void PositionSearchHelp()
    {
      if (helpHost == null)
        return;
      if (searchAnchor == null || !searchAnchor.gameObject.activeInHierarchy)
      {
        if (helpHost.gameObject.activeSelf)
          helpHost.gameObject.SetActive(false);
        ReportSpace(0);
        return;
      }
      var rect = searchAnchor.rect;
      var point = searchAnchor.TransformPoint(rect.xMax + 3, rect.center.y, 0);
      bool show = rect.width > 0 && point.x + 24 * Mathf.Abs(helpHost.lossyScale.x) < menu.Rect.TransformPoint(menu.Rect.rect.xMax - 36, 0, 0).x;
      if (helpHost.gameObject.activeSelf != show)
        helpHost.gameObject.SetActive(show);
      if (show && helpHost.position != point)
        helpHost.position = point;
      float scale = Mathf.Abs(helpHost.lossyScale.x);
      ReportSpace(SpaceForTools(menu.Rect.TransformPoint(menu.Rect.rect.xMax - 36, 0, 0).x, point.x, scale, show));
    }

    internal void DropSearchHelp()
    {
      ReportSpace(0);
      BannerSpace = null;
      SectionControls.Destroy(helpHost);
      helpHost = searchAnchor = null;
      helpLabel = null;
    }
  }
}
