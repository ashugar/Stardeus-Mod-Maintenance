using System;
using System.Collections.Generic;
using System.Reflection;
using Game.Data;
using Game.Data.Factions;
using Game.Input;
using Game.Systems.UIUX;
using Game.UI;
using Game.Utils;
using KL.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.Systems.StarWarsOverhaul
{
  // World-owned observer. No mutation of Core widgets, tooltip providers,
  // event targets, pooled row callbacks, or simulation data.
  public sealed class FactionHoverSys : GameSystem
  {
    const string Key="StarWarsOverhaulFactionHover";
    public override string Id => Key;
    [SelfInit] static void Register() => GameSystems.Register(Key,()=>new FactionHoverSys());
    readonly HoverDelay delay=new HoverDelay();
    readonly List<WIconText> rows=new List<WIconText>();
    readonly List<WImage> badges=new List<WImage>();
    readonly Vector3[] corners=new Vector3[4];
    FieldInfo currentTab,mainBadge,badgeImage,rowPath,badgePath,tipRect,indexLife,contentLife;
    bool stopped;
    RectTransform panel;
    Image art;
    TMP_Text label;
    Canvas host;
    string previousName,previousStanding;
    Vector2 pointer;

    static FieldInfo Field<T,V>(string name)
    {
      var f=typeof(T).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.DeclaredOnly);
      if(f!=null && f.FieldType==typeof(V))return f;
      ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Faction hover missing "+typeof(T).Name+"."+name+"; affected previews skipped.");
      return null;
    }
    protected override void OnInitialize()
    {
      try {
        tipRect=Field<MouseTooltip,RectTransform>("tooltipRekt");
        indexLife=Field<BaseCodexTab,Lifetime>("indexLifetime");
        contentLife=Field<BaseCodexTab,Lifetime>("contentLifetime");
        currentTab=Field<CodexHandler,BaseCodexTab>("currentTab");
        mainBadge=Field<WFaction,WImage>("wIcon");
        badgeImage=Field<WImage,Image>("image");
        rowPath=Field<WIconText,string>("lastIcon");
        badgePath=Field<WImage,string>("lastIcon");
        S.Sig.OnLateUpdate.AddListener(Tick);
        ProcessHookLifecycle.SafeInfo("[StarWarsOverhaul] Faction hover observer registered.");
      } catch(Exception e) { Fail(e); }
    }
    void Fail(Exception e)
    {
      if(stopped)return;
      Stop();
      ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Faction hover disabled for this world: "+e.GetBaseException().Message);
    }
    public override void OnDeactivate()=>Stop();
    public override void Unload()=>Stop();
    void Stop()
    {
      if(stopped)return;
      stopped=true;
      // World signals are cleared by Core on unload.
      delay.Clear(); rows.Clear(); badges.Clear();
      if(panel!=null){panel.gameObject.SetActive(false); UnityEngine.Object.Destroy(panel.gameObject);}
      panel=null; art=null; label=null; host=null;
    }
    void Hide(bool reset=true)
    {
      if(reset)delay.Clear();
      if(panel!=null && panel.gameObject.activeSelf){ panel.gameObject.SetActive(false); art.sprite=null; }
    }
    void Tick()
    {
      if(stopped)return;
      try {
#if STARDEUS_1_0_OR_NEWER
        if(!(UIShowing.Codex || UIShowing.Diplomacy) ||
#else
        if(!(UIShowing.Codex || UIShowing.Diplomacy || UIShowing.Starmap) ||
#endif
           !GameState.IsCurrent(S) || !Application.isFocused || EventSystem.current==null ||
           MouseUtils.CurrentMouse==null){ Hide();return; }
        var hit=MouseUtils.FirstUnderCursor;
        if(hit==null){ Hide();return; }
        pointer=MouseUtils.ScreenPos;
        var widgets=S.UIQuery.GetWidgetRegistry.Ask();
        if(widgets!=null && (Codex(widgets.Codex,hit.transform) ||
           Diplomacy(widgets.Diplomacy,hit.transform) || Map(hit.transform)))return;
        Hide();
      } catch(Exception e){ Fail(e); }
      finally { rows.Clear(); badges.Clear(); }
    }

    static Camera CameraFor(Canvas c) => c.renderMode==RenderMode.ScreenSpaceOverlay?null:c.worldCamera;
    bool Contains(RectTransform rect,Camera cam) =>
      rect!=null && RectTransformUtility.RectangleContainsScreenPoint(rect,pointer,cam);

    // A non-raycastable row image can leave its viewport as the top hit.
    // Accept only the row itself, its descendants or its own backing ancestors.
    static bool Hit(Transform hit,Transform row,Transform area) =>
      hit.IsChildOf(row) || (row.IsChildOf(hit) && hit.IsChildOf(area));

    bool Codex(CodexWidget w,Transform hit)
    {
      if(!UIShowing.Codex || w==null || !w.isActiveAndEnabled ||
         !hit.IsChildOf(w.transform) || currentTab==null || rowPath==null ||
         !(w.OnTabChanged?.Target is CodexHandler handler) ||
         !(currentTab.GetValue(handler) is CodexFactionsTab tab))return false;
      bool index=hit.IsChildOf(w.ScrollIndex.transform);
      var scope=(index?indexLife:contentLife)?.GetValue(tab) as Lifetime;
      if(scope==null || scope.IsDisposed)return false;
      var scroll=index?w.ScrollIndex:w.Scroll;
      if(!hit.IsChildOf(scroll.transform))return false;
      var viewport=scroll.viewport!=null?scroll.viewport:(RectTransform)scroll.transform;
      var root=index?w.Index.Container:w.Content.Container;
      root.GetComponentsInChildren(false,rows);
      foreach(var row in rows){
        if(row.GetType()!=(index?typeof(WButtonIconText2):typeof(WIconText2)) ||
           !Hit(hit,row.transform,scroll.transform))continue;
        if(TryBadge(row.Image,rowPath.GetValue(row) as string,scope,viewport,
           row is WButtonIconText2 b?b.Text2:((WIconText2)row).Text2))return true;
      }
      return false;
    }

    bool Diplomacy(DiplomacyWidget w,Transform hit)
    {
      if(!UIShowing.Diplomacy || w==null || !w.isActiveAndEnabled || !hit.IsChildOf(w.transform)
         || badgeImage==null || badgePath==null)return false;
      var scroll=hit.GetComponentInParent<ScrollRect>();
      if(scroll==null || !scroll.transform.IsChildOf(w.transform))return false;
      var view=scroll.viewport!=null?scroll.viewport:(RectTransform)scroll.transform;
      for(int i=0;i<w.Rows.Count;i++){
        var row=w.Rows[i];
        if(row==null || !row.isActiveAndEnabled || !Hit(hit,row.transform,scroll.transform))continue;
        var primary=mainBadge?.GetValue(row) as WImage;
        row.GetComponentsInChildren(false,badges);
        foreach(var badge in badges){
          bool main=badge==primary;
          if(!main && !badge.transform.IsChildOf(row.Allies.Container) &&
             !badge.transform.IsChildOf(row.Enemies.Container))continue;
          var image=badgeImage.GetValue(badge) as Image;
          if(image==null || !Hit(hit,badge.transform,scroll.transform))continue;
          string path=badgePath.GetValue(badge) as string;
          if(main && row.Faction?.FlagIcon!=path)continue;
          if(TryBadge(image,path,row.Faction,view,null))return true;
        }
      }
      return false;
    }

    bool Map(Transform hit)
    {
#if STARDEUS_1_0_OR_NEWER
      // Galaxy traffic exposes text, with no native ship faction badge to observe.
      return false;
#else
      if(!UIShowing.Starmap)return false;
      var obj=hit.GetComponentInParent<UISpaceObject>();
      if(obj==null || !obj.isActiveAndEnabled)return false;
      var icon=obj.StatusIcon;
      if(icon==null || !hit.IsChildOf(icon.transform))return false;
      // Only consume an already revealed faction. Asking for the owner again
      // could initialize saved map knowledge. Never invoke the dynamic provider.
      var tips=S.UIQuery.GetActiveTooltips.Ask();
      for(int i=tips.Count-1;i>=0;i--){
        var tip=tips[i];
        if(tip==null || tip.IsDisposed || (tip.Flags & TooltipFlags.Destroyed)!=0 ||
           tip.Target!=icon.rectTransform)continue;
        return tip.Owner==obj && tip.TooltipFun?.Target is UISpaceObjectIcons &&
          TryBadge(icon,null,tip,null,null);
      }
      return false;
#endif
    }

    bool TryBadge(Image image,string path,object scope,RectTransform viewport,TMP_Text standing)
    {
      if(image==null || !image.isActiveAndEnabled || image.sprite==null || image.canvas==null ||
         image.canvasRenderer.cull || image.overrideSprite!=image.sprite || scope==null)return false;
      var cam=CameraFor(image.canvas.rootCanvas);
      if(!Contains(image.rectTransform,cam) || (viewport!=null && !Contains(viewport,cam)))return false;
      FactionDef found=null;
      for(int i=0;i<HoverLayout.Ids.Length;i++){
        var id=HoverLayout.Ids[i];
        if(!FactionDef.Known.TryGetValue(id,out var f) || f==null || f.Id!=id ||
           !HoverLayout.Matches(id,f.FlagIcon) || (!(scope is Tooltip) && path!=f.FlagIcon) ||
           !Images.TrySprite(f.FlagIcon,out var sprite) || sprite!=image.sprite)continue;
        if(found!=null)return false;
        found=f;
      }
      if(found==null)return false;
      if(!delay.Ready(image,image.sprite,scope,Time.unscaledTimeAsDouble)){Hide(false);return true;}
      var name=found.NameT;
      if(string.IsNullOrEmpty(name))return false;
      Draw(image,name,standing);
      return true;
    }

    static RectTransform Child(Transform parent,string name,float width,float height,float y)
    {
      var t=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
      t.gameObject.layer=parent.gameObject.layer;
      t.SetParent(parent,false);
      t.anchorMin=t.anchorMax=t.pivot=new Vector2(.5f,0);
      t.sizeDelta=new Vector2(width,height);
      t.anchoredPosition=new Vector2(0,y);
      return t;
    }
    void Create(Canvas canvas, TMP_FontAsset font)
    {
      host=canvas;
      panel=Child(host.transform,"SWO faction preview",HoverLayout.Width,HoverLayout.Height,0);
      panel.gameObject.SetActive(false);
      panel.anchorMin=panel.anchorMax=panel.pivot=Vector2.zero;
      panel.gameObject.AddComponent<LayoutElement>().ignoreLayout=true;
      var group=panel.gameObject.AddComponent<CanvasGroup>();
      group.blocksRaycasts=false; group.interactable=false;
      var bg=panel.gameObject.AddComponent<Image>();
      bg.raycastTarget=false;
      bg.color=new Color32(34,34,36,251);
      art=Child(panel,"Flag",HoverLayout.Size,HoverLayout.Size,48).gameObject.AddComponent<Image>();
      art.raycastTarget=false; art.preserveAspect=true;
      label=Child(panel,"Faction",156,41,4).gameObject.AddComponent<TextMeshProUGUI>();
      previousName=previousStanding=null;
      label.raycastTarget=false;
      if(font!=null)label.font=font;
      label.alignment=TextAlignmentOptions.Center;
      label.enableAutoSizing=true; label.fontSizeMin=10; label.fontSizeMax=16;
      label.overflowMode=TextOverflowModes.Ellipsis;
    }
    void Draw(Image icon,string name,TMP_Text standing)
    {
      var widgets=S.UIQuery.GetWidgetRegistry.Ask();
      var tip=widgets.MainMenu.MouseTooltip;
      var canvas=tip.GetComponentInParent<Canvas>(true)?.rootCanvas;
      if(canvas==null || !canvas.isActiveAndEnabled){ Hide();return; }
      var root=(RectTransform)canvas.transform;
      var cam=CameraFor(canvas);
      if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(root,pointer,cam,out var point)){Hide();return;}
      point-=root.rect.min;
      float l=point.x,r=l,b=point.y,t=b;
      void Include(RectTransform rect,Camera source)
      {
        rect.GetWorldCorners(corners);
        for(int i=0;i<4;i++){
          var screen=RectTransformUtility.WorldToScreenPoint(source,corners[i]);
          if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(root,screen,cam,out var local))continue;
          local-=root.rect.min;
          l=Math.Min(l,local.x); r=Math.Max(r,local.x);
          b=Math.Min(b,local.y); t=Math.Max(t,local.y);
        }
      }
      Include(icon.rectTransform,CameraFor(icon.canvas.rootCanvas));
      if(UIShowing.MouseTooltip && tip.gameObject.activeInHierarchy)
      {
        // Core moves this child, not necessarily the full widget rectangle.
        var shown=tipRect?.GetValue(tip) as RectTransform;
        if(shown==null){ Hide(false);return; }
        if(shown.gameObject.activeInHierarchy)Include(shown,cam);
      }
      if(!HoverLayout.Place(root.rect.width,root.rect.height,l,b,r,t,point.x,point.y,out var x,out var y))
      { Hide(false);return; }
      if(panel==null || host!=canvas){
        if(panel!=null){ panel.gameObject.SetActive(false); UnityEngine.Object.Destroy(panel.gameObject); }
        Create(canvas,widgets.Codex?.Search?.InputField?.textComponent?.font);
      }
      if(art.sprite!=icon.sprite)art.sprite=icon.sprite;
      var pct=standing!=null && standing.isActiveAndEnabled ? standing.text : null;
      if(previousName!=name || previousStanding!=pct){
        label.text=string.IsNullOrEmpty(pct)?name:name+"\n"+pct;
        previousName=name;
        previousStanding=pct;
      }
      panel.anchoredPosition=new Vector2(x,y);
      if(!panel.gameObject.activeSelf){panel.SetAsLastSibling();panel.gameObject.SetActive(true);}
    }
  }
}
