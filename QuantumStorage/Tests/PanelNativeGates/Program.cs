using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Game.Components;
using Game.Constants;
using Game.Systems.UIUX;
using Game.Utils;
using Game.Systems.QuantumStorage;
class Program {
static int checks; static void Must(bool b,string n){checks++;if(!b)throw new Exception(n);}
static Type patch=typeof(QuantumMaterialPanelPatch);
static object Call(string n,params object[] a)=>patch.GetMethod(n,BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,a);
static object panels=>patch.GetField("Panels",BindingFlags.NonPublic|BindingFlags.Static).GetValue(null);
static bool Cached(MatStorageTab t){object[] a={t,null};return (bool)panels.GetType().GetMethod("TryGetValue").Invoke(panels,a);}
static bool Prefix(MatStorageTab t,MatStorageComp s,WGroup b,Lifetime l){object[] a={t,s,b,l,false};return (bool)Call("Prefix",a);}
static void Postfix(MatStorageTab t,MatStorageComp s,WGroup b,Lifetime l)=>Call("Postfix",t,s,b,l,true);
static void Main(){
var ordinary=new MatType{NameT="Steel",IconId="steel"};var special=new MatType{NameT="Food",IconId="food",CarriesLots=true};
var tab=new MatStorageTab();var storage=new MatStorageComp();var life=new Lifetime();var block=new WGroup();var widget=new WButtonIconText2{Parent=block.Container};widget.Seed("Steel","steel","1");block.Container.Rows=new[]{widget};
patch.GetField("Label",BindingFlags.NonPublic|BindingFlags.Static).SetValue(null,typeof(WIconText).GetField("lastText",BindingFlags.NonPublic|BindingFlags.Instance));patch.GetField("Icon",BindingFlags.NonPublic|BindingFlags.Static).SetValue(null,typeof(WIconText).GetField("lastIcon",BindingFlags.NonPublic|BindingFlags.Instance));patch.GetField("CountLabel",BindingFlags.NonPublic|BindingFlags.Static).SetValue(null,typeof(WButtonIconText2).GetField("lastText2",BindingFlags.NonPublic|BindingFlags.Instance));
void Contents(params (MatType,int)[] items){storage.Items=items.Select(x=>new KeyValuePair<MatType,int>(x.Item1,x.Item2)).ToList();}
Contents((ordinary,1));Must(Prefix(tab,storage,block,life),"uncached ordinary native");Postfix(tab,storage,block,life);Must(Cached(tab),"ordinary capture");Must(!Prefix(tab,storage,block,life),"ordinary reuse");Must(widget.Writes==0,"unchanged ordinary zero writes");
Contents((ordinary,4));Must(!Prefix(tab,storage,block,life)&&widget.Writes==1,"quantity reuse current");
foreach(var items in new[]{new[]{(special,4)},new[]{(ordinary,4),(special,4)},Array.Empty<(MatType,int)>()}){
Contents(items);int before=widget.Writes;block.Container.TouchForbidden=true;Must(Prefix(tab,storage,block,life),"current special or empty native");Must(!Cached(tab),"current special or empty invalidates cache");Postfix(tab,storage,block,life);Must(!Cached(tab),"special or empty no capture");Must(widget.Writes==before,"special and empty no widget writes");block.Container.TouchForbidden=false;
}
Contents((ordinary,4));Must(Prefix(tab,storage,block,life),"ordinary reentry rebuild");Postfix(tab,storage,block,life);Must(Cached(tab)&&!Prefix(tab,storage,block,life),"ordinary reentry capture then reuse");
var otherLife=new Lifetime();Must(Prefix(tab,storage,block,otherLife),"changed lifetime native");Must(Prefix(tab,storage,new WGroup(),life),"changed block native");var otherStorage=new MatStorageComp{Items=storage.Items};Must(Prefix(tab,otherStorage,block,life),"changed storage native");
life.IsDisposed=true;Must(Prefix(tab,storage,block,life),"disposed lifetime native");life.IsDisposed=false;widget.IsDisposed=true;Must(Prefix(tab,storage,block,life),"disposed row native");widget.IsDisposed=false;widget.transform.parent=new Transform();Must(Prefix(tab,storage,block,life),"changed hierarchy native");widget.transform.parent=block.Container;ordinary.NameT="Translated";Must(Prefix(tab,storage,block,life),"translated name change native");ordinary.NameT="Steel";ordinary.IconId="changed";Must(Prefix(tab,storage,block,life),"icon change native");ordinary.IconId="steel";
var replacement=new MatType{NameT="Steel",IconId="steel"};Contents((replacement,4));Must(Prefix(tab,storage,block,life),"same-count key replacement native");Contents((ordinary,4),(replacement,4));Must(Prefix(tab,storage,block,life),"addition native");Contents((ordinary,4));
var boom=new Exception("native");Must(ReferenceEquals(Call("Finalizer",tab,boom),boom)&&!Cached(tab),"native exception preserved and cache invalidated");Must(Call("Finalizer",tab,null)==null,"success finalizer preserves null");
Console.WriteLine("PASS "+checks+" compiled production-source native-gate checks; stub Core/widgets only, no game inventory/runtime.");
}
}
