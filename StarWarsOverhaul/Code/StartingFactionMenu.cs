using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Game.Data;
using Game.Utils;
using Game.Systems.UIUX;
using HarmonyLib;
using KL.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Systems.StarWarsOverhaul
{
  internal static class StartingFactionMenu
  {
    static object declaration;
    static readonly ConditionalWeakTable<GameSetupData,FactionPanel> panels = new ConditionalWeakTable<GameSetupData,FactionPanel>();
    [SelfInit(SelfInit.Stage.CoreDefs, 10)]
    static void Register()
    {
      var show = AccessTools.Method(typeof(GameSetupCrewWidget),"Show",new[]{typeof(Lifetime),typeof(GameSetupData)});
      if (show == null) { ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Crew setup unavailable"); return; }
      ProcessHookLifecycle.Ensure(ref declaration,"StartingFactionMenu","jleas.stardeus.starwarsoverhaul.startingfaction",
        new MethodBase[]{show},new[]{AccessTools.Method(typeof(StartingFactionMenu),nameof(Shown))},new[]{false});
    }
    static void Shown(GameSetupCrewWidget __instance,Lifetime __0,GameSetupData __1)
    {
      if (__1 == null || __1.IsQuickStart || panels.TryGetValue(__1,out _)) return;
      GameObject root=null;
      try {
        T Field<T>(string key) => (T)AccessTools.Field(typeof(GameSetupCrewWidget),key).GetValue(__instance);
        var list=(RectTransform)Field<GameObject>("blockCrewList").transform;
        var catalog=StartingFactionLoader.Load();
        root=new GameObject("SWO Starting Faction",typeof(RectTransform),typeof(LayoutElement));
        root.GetComponent<LayoutElement>().ignoreLayout=true;
        root.transform.SetParent(list,false);
        var panel=root.AddComponent<FactionPanel>();
        panel.Draft=StartingFactionSys.Begin(__1);
        var rebuild=AccessTools.Method(typeof(GameSetupCrewWidget),"RebuildUI",Type.EmptyTypes);
        var select=AccessTools.Method(typeof(GameSetupCrewWidget),"SetSelectedBeing",new[]{typeof(StartingBeingData)});
        if(rebuild==null || select==null)throw new MissingMethodException("Core crew selection or refresh unavailable");
        void SelectRow(StartingBeingData row)=>select.Invoke(__instance,new object[]{row});
        panel.Preview=CrewPreview.Attach(__1,()=>rebuild.Invoke(__instance,null),catalog,()=>{
          if(__instance.SelectedBeing!=null)SelectRow(null);
        });
        panel.Preview?.BindPets(SelectRow);
        // Anchor to the visible close button rather than a stretched layout container.
        var details=AccessTools.Field(typeof(GameSetupCrewWidget),"startingBeingWidget")?.GetValue(__instance);
        if(details!=null && AccessTools.Field(typeof(StartingBeingWidget),"wCloseBtn")?.GetValue(details) is Component close)
          panel.MemberClose=close.transform as RectTransform;
        panel.Init(list,(RectTransform)Field<WButtonIcon>("btnRandomizeCrew").transform,Field<GameObject>("blockCrewMember"),Field<GameObject>("blockJobs"),Field<GameObject>("blockModifiers"),
          Field<WDropdownWithLabel>("wDropDifficulty").Dropdown,Field<WText>("wTextCrewList").Text.font,catalog);
        __0.OnDispose(()=>{ CrewPreview.Detach(__1); panels.Remove(__1); if(root){root.SetActive(false);UnityEngine.Object.Destroy(root);} });
        panels.Add(__1,panel);
      } catch(Exception ex) {
        CrewPreview.Detach(__1);
        if(root){root.SetActive(false);UnityEngine.Object.Destroy(root);}
        ProcessHookLifecycle.SafeWarn("[StarWarsOverhaul] Starting faction panel unavailable: "+ex.GetBaseException().Message);
      }
    }
  }

  public sealed class FactionPanel : MonoBehaviour
  {
    Canvas canvas;
    RectTransform list, panel, toggle, crewDice, memberClose;
    internal RectTransform MemberClose { set => memberClose=value; }
    GameObject member,jobs,mods;
    TMP_FontAsset font;
    TMP_Text toggleLabel;
    readonly TMP_Text[] fields=new TMP_Text[8];
    readonly Vector3[] corners=new Vector3[4];
    bool expanded=true;
    StartingFactionCatalog catalog;
    internal StartingFactionSys.Choice Draft;
    internal CrewPreview Preview;
    WDropdown drop;
    TMP_Text notice;
    int selection;
    static Color32 Tint(int hex)=>new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,255);
    static void Place(RectTransform t,float x,float y,float w,float h)
    {
      t.anchorMin=t.anchorMax=t.pivot=new Vector2(0,1);
      t.anchoredPosition=new Vector2(x,-y);
      t.sizeDelta=new Vector2(w,h);
    }
    static RectTransform Box(Transform parent,string name,int color,int x,int y,int w,int h)
    {
      var t=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
      t.SetParent(parent,false);
      Place(t,x,y,w,h);
      if(color>=0)t.gameObject.AddComponent<Image>().color=Tint(color);
      return t;
    }
    TMP_Text Label(Transform parent,string s,int x,int y,int w,int h,int size,int color=0xeeeaf8)
    {
      var t=Box(parent,"Label",-1,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
      t.font=font;t.color=Tint(color);t.enableAutoSizing=true;t.fontSizeMin=12;t.fontSizeMax=size;
      t.alignment=TextAlignmentOptions.MidlineLeft;t.raycastTarget=false;t.text=s;
      return t;
    }
    RectTransform ActionButton(Transform parent,string name,int x,int y,int w,Action click,out TMP_Text label)
    {
      var t=Box(parent,name,0x291989,x,y,w,40);
      var b=t.gameObject.AddComponent<Button>();
      b.targetGraphic=t.GetComponent<Image>();
      b.onClick.AddListener(()=>click());
      label=Label(t,name,6,0,w-12,40,15);
      label.alignment=TextAlignmentOptions.Center;
      return t;
    }
    internal void Init(RectTransform crew,RectTransform dice,GameObject details,GameObject job,GameObject modifiers,WDropdown template,TMP_FontAsset face,StartingFactionCatalog options)
    {
      list=crew;member=details;jobs=job;mods=modifiers;font=face;catalog=options;
      crewDice=dice;
      canvas=list.GetComponentInParent<Canvas>(true).rootCanvas;
      Place((RectTransform)transform,0,0,0,0);
      panel=Box(transform,"Faction",0x2b265b,0,0,380,604);
      var header=Box(panel,"Header",0x190528,0,0,380,56);
      Label(header,"Star Wars Overhaul",16,0,350,56,22);
      Label(panel,"Starting Faction",16,68,348,26,17);
      drop=Instantiate(template,panel,false);
      Place((RectTransform)drop.transform,16,102,348,42);
      drop.gameObject.SetActive(true);
      notice=Label(panel,"",16,150,348,44,15,0xf4d55e);
      int[] top={202,310,388,478,542};
      for(int i=0;i<4;i++){
        fields[i*2]=Label(panel,"",16,top[i],348,23,16,0xc0b4ff);
        fields[i*2+1]=Label(panel,"",16,top[i]+24,348,top[i+1]-top[i]-30,16);
        fields[i*2+1].alignment=TextAlignmentOptions.TopLeft;
      }
      ActionButton(panel,"Reset to Default",16,548,348,()=>{drop.SetValue(0,false);SelectOption(0);},out _);
      toggle=ActionButton(transform,"Starting Faction",0,0,224,()=>expanded=!expanded,out toggleLabel);
      drop.Load(options.Options.Select(x=>x.Name).ToList(),0,SelectOption);
      SelectOption(0);
      LateUpdate();
    }
    void SelectOption(int index)
    {
      if(index<0 || index>=catalog.Options.Count)return;
      var p=catalog.Options[index];
      if((Preview==null && p.DroidsOnly) || (Preview!=null && !Preview.Change(p)))
      {
        drop.SetValue(selection,false);
        notice.text="Crew update failed. Previous selection retained.";
        return;
      }
      selection=index;
      Draft.Id=p.Id;
      var petSummary=Preview?.PetSummary;
      notice.text=Preview==null ? "Selection saved. Crew preview unavailable." :
        petSummary==null ? "Faction pet setup unavailable." :
        p.DroidsOnly ? "One Robot, one Drone and two FX-7s. Droids replace organic crew. No pets." :
        p.IsDefault ? "Core crew and equal pet chances. Faction changes reroll people and pets." :
        "Pets roll 70% preferred, 15% other SWO and 15% Core.";
      var lines=FactionSummary.Lines(p);
      if(petSummary!=null)lines[7]=petSummary;
      for(int i=0;i<lines.Length;i++)fields[i].text=lines[i];
    }
    void LateUpdate()
    {
      if(!panel || !crewDice)return;
      bool show=!jobs.activeSelf && !mods.activeSelf;
      bool open=show && expanded;
      if(panel.gameObject.activeSelf!=open)panel.gameObject.SetActive(open);
      if(toggle.gameObject.activeSelf!=show)toggle.gameObject.SetActive(show);
      if(!show)return;
      float height=list.rect.height;
      toggle.anchoredPosition=new Vector2(-252,48-height);
      string title=expanded?"Close faction panel":"Starting Faction";
      if(toggleLabel.text!=title)toggleLabel.text=title;
      if(!open)return;

      // The crew block can stretch beyond the visible column. Follow its header die.
      crewDice.GetWorldCorners(corners);
      float edge=transform.InverseTransformPoint(corners[2]).x;
      float x=edge+36f;
      if(member.activeSelf)
      {
        // The close button sits flush with the right edge. Keep the same
        // 24-unit gutter as the native columns, including during layout changes.
        float next=x*2f;
        if(memberClose && memberClose.gameObject.activeInHierarchy)
        {
          memberClose.GetWorldCorners(corners);
          float right=transform.InverseTransformPoint(corners[2]).x;
          if(right>x)next=right+24f;
        }
        x=next;
      }
      panel.anchoredPosition=new Vector2(x,0);
      // Measure screen space in the same units as the crew header.

      var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
      var start=RectTransformUtility.WorldToScreenPoint(camera,transform.position);
      var end=RectTransformUtility.WorldToScreenPoint(camera,transform.TransformPoint(new Vector3(380,0,0)));
      float available=(Screen.width-start.x)/Mathf.Max(1f,end.x-start.x)-(x+12f)/380f;
      panel.localScale=Vector3.one*Mathf.Clamp(Mathf.Min(height/604f,available),0.1f,1f);
    }
  }
}


