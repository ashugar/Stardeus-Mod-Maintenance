using System;
using System.Collections.Generic;
using Game.Constants;
using Game.Systems.UIUX;
using Game.UI;
using Game.Utils;
using KL.Utils;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Systems.ConstructionSections
{
  public sealed partial class BuildMenuSectionsSys
  {
    private sealed partial class SectionPanel
    {
      private WDropdown scopePicker;

      private void BuildScopeDropdown()
      {
        var host = (RectTransform)scopeLabel.transform.parent;
        var fallback = host.GetComponent<Button>();
        try
        {
          // Owned by this panel only. Its anchors, options and callback must
          // never be passed back to another popup through the widget pool.
          var prefab = ResourceLibrary.FindPrefab<WDropdown>(UIPrefabId.WDropdownWithFrame);
          if (prefab == null)
            throw new InvalidOperationException("Missing WDropdownWithFrame");
          var widget = scopePicker = UISpawn.WidgetPermanent<WDropdown>(prefab, host);
          if (widget.Dropdown == null || widget.Dropdown.template == null || widget.Dropdown.captionText == null)
            throw new InvalidOperationException("Incomplete scope dropdown");
          var caption = widget.Dropdown.captionText;
          caption.fontSizeMax = Mathf.Max(12, scopeLabel.fontSize);
          caption.fontSizeMin = 11;
          caption.enableAutoSizing = true;
          var rect = widget.Rect;
          rect.anchorMin = Vector2.zero;
          rect.anchorMax = Vector2.one;
          rect.offsetMin = rect.offsetMax = Vector2.zero;
          var choices = new List<string>(4);
          for (int i = 0; i < 4; i++)
            choices.Add(ScopeCaption(i));
          widget.Load(choices, scope, i =>
          {
            if (i < 0 || i >= 4 || i == scope || widget != scopePicker)
              return;
            ActionSafe(() => { if (coloring) Scope(i); });
          });
          Tooltip.CreateFor(life, menu, widget.Rect, T("scopeTip", "Choose Tab, Section, Building or Scrollbar."));
          // Leave the host label available for toolbar height measurement.
          scopeLabel.enabled = false;
          if (fallback != null)
            fallback.enabled = false;
          widget.SetActive(true);
        }
        catch (Exception error)
        {
          if (scopePicker != null)
            SectionControls.Destroy(scopePicker.Rect);
          scopePicker = null;
          scopeLabel.enabled = true;
          if (fallback != null)
            fallback.enabled = true;
          TabWarning(error);
        }
      }

      private void UpdateScopeDropdown()
      {
        // Direct tab selection and section checkboxes can also change scope.
        if (scopePicker != null && scopePicker.Value != scope)
          scopePicker.SetValue(scope, false);
      }

      private void ReleaseScopeDropdown()
      {
        // The CS toolbar owns the widget hierarchy. Detach the callback target
        // before disabling that hierarchy, including any open native list.
        var widget = scopePicker;
        scopePicker = null;
        if (widget != null)
        {
          widget.SetActive(false);
        }
      }
    }
  }
}

