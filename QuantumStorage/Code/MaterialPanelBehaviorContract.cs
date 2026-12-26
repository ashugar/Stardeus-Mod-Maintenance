using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using V=Game.Systems.QuantumStorage.BehavioralFlow.Value;
using E=Game.Systems.QuantumStorage.BehavioralFlow.Event;
namespace Game.Systems.QuantumStorage
{
    internal static class MaterialPanelBehaviorContract
    {
        const string Tab="Game.Systems.UIUX.MatStorageTab",Storage="Game.Components.MatStorageComp",Spawn="Game.Systems.UIUX.UISpawn",Utils="Game.Utils.StorageUtils";
        static BehaviorContractResult No(string method,string predicate)=>BehaviorContractResult.Refuse(method,predicate);
        static bool Is(E e,string type,string name)=>e.Kind=="call"&&BehavioralFlow.Member(e.Member,type,name);
        static V Field(V root,Type t,string name)=>new V("field",t.GetField(name,BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance),root);
        static bool F(V v,string type,string name,V root)=>BehavioralFlow.FieldIs(v,type,name)&&v.Inputs[0].Same(root);
        static bool Same(V[] a,params V[] b)=>NanobotAdvisoryBehaviorContract.Same(a,b);
        static bool Action(V v)=>v!=null&&v.Kind=="delegate"&&v.Data is MethodInfo m&&!m.IsStatic&&m.ReturnType==typeof(void)&&m.GetParameters().Length==0&&!m.IsGenericMethod;
        internal static BehaviorContractResult Validate(MethodInfo root)
        {
            try {return Root(root);}catch(Exception){return No("BuildContentsList","unsupported-contract");}
        }
        static BehaviorContractResult Root(MethodInfo m)
        {
            if(m==null||m.DeclaringType.FullName!=Tab||m.Name!="BuildContentsList"||m.IsStatic||m.ReturnType!=typeof(void)||m.GetParameters().Length!=0||m.IsGenericMethod)return No("BuildContentsList","signature");
            var flow=BehavioralFlow.Analyze(m
#if STARDEUS_1_0_OR_NEWER
                ,panelLabelBranch:(branch,result)=>PanelLabelBranch(branch,result,m.DeclaringType)
#endif
                );if(!flow.Accepted)return No("BuildContentsList",flow.Failure);
            if(!ForeachProtocol(m,flow))return No("BuildContentsList","iterator-advance-current-finally-cleanup");
            var self=V.Arg(0);var storage=Field(self,m.DeclaringType,"storage");var oldLife=Field(self,m.DeclaringType,"contentsLifetime");
            var creations=flow.Events.Where(e=>Is(e,"Game.Utils.Lifetime","CreateChild")).ToList();
            if(creations.Count==0||creations.Any(e=>e.Receiver.Kind!="field"||((FieldInfo)e.Receiver.Data).Name!="lifetime"||!e.Receiver.Inputs[0].Same(self)))return No("BuildContentsList","child-lifetime");
            foreach(var path in flow.Paths) {
                var dispose=path.Events.Where(e=>Is(e,"Game.Utils.Lifetime","Dispose")&&e.Receiver.Same(oldLife)).ToList();
                if(dispose.Any(e=>!BehavioralFlow.Implies(e.Facts,oldLife,true)))return No("BuildContentsList","guarded-old-lifetime-disposal");
                foreach(var create in path.Events.Where(e=>Is(e,"Game.Utils.Lifetime","CreateChild"))) {
                    if(!BehavioralFlow.Implies(create.Facts,oldLife,false)&&!dispose.Any(e=>path.Events.IndexOf(e)<path.Events.IndexOf(create)))return No("BuildContentsList","dispose-before-child-lifetime");
                }
                if(!path.Events.Any(e=>e.Kind=="store"&&BehavioralFlow.Member(e.Member,Tab,"contentsLifetime")&&e.Receiver.Same(self)&&BehavioralFlow.Call(e.Args[0],"Game.Utils.Lifetime","CreateChild")))return No("BuildContentsList","lifetime-assignment");
            }
            var rows=flow.Events.Where(e=>Is(e,"Game.Systems.UIUX.WButtonIconText2","Load")).ToList();
            var alls=flow.Events.Where(e=>Is(e,"Game.Systems.UIUX.WButtonText","Load")).ToList();
            if(rows.Count==0||alls.Count==0||rows.Select(e=>e.Args.LastOrDefault()?.Data).Distinct().Count()!=1||alls.Select(e=>e.Args.LastOrDefault()?.Data).Distinct().Count()!=1)return No("BuildContentsList","unique-action-origins");
            var rowCaptures=new Dictionary<int,List<V>>();
            foreach(var row in rows) {
                if(row.Args.Length!=4||!Action(row.Args[3])||!Widget(row.Receiver,"Game.Systems.UIUX.WButtonIconText2",storage,self))return No("BuildContentsList","row-widget-lifetime-container");
                V material=row.Args[0].Inputs.FirstOrDefault();
                if(!BehavioralFlow.FieldIs(row.Args[0],"Game.Constants.MatType","IconId")||!RowLabel(row,storage,material)||!ItemKey(material,storage))return No("BuildContentsList","row-material-origin");
                if(!BehavioralFlow.Call(row.Args[2],"Game.Utils.Units","Num")||!ItemValue(row.Args[2].Inputs[0],material))return No("BuildContentsList","displayed-quantity-origin");
                var tip=flow.Paths.Where(p=>p.Events.Contains(row)).All(p=>p.Events.Any(e=>Is(e,"Game.UI.UIUtils","AddCodexTooltip")&&e.Args.Length==8&&e.Args[0].Same(row.Receiver.Inputs[0])&&e.Args[2].Same(row.Receiver)&&BehavioralFlow.FieldIs(e.Args[3],"Game.Constants.MatType","Def")&&e.Args[3].Inputs[0].Same(material)&&e.Args[1].Inputs.Length==1&&e.Args[1].Inputs[0].Same(row.Receiver)&&e.Args[4].IsConst(1)&&e.Args[5].IsConst(0f)&&e.Args[6].IsConst(0)&&e.Args[7].IsConst(1)));
                if(!tip)return No("BuildContentsList","tooltip-widget-material-lifetime");
                var action=row.Args[3];
                if(action.Inputs[0].Kind!="new")return No("BuildContentsList","fresh-material-capture");
                var r=Menu((MethodInfo)action.Data,action.Inputs[0],row.Heap,storage,material,self);if(!r.Accepted)return r;
            }
            foreach(var group in rows.GroupBy(e=>e.Site)) {
                var currents=group.Select(e=>e.Args[0].Inputs[0]).Where(v=>v!=null).ToList();
                for(int i=0;i<currents.Count;i++)for(int j=i+1;j<currents.Count;j++)if(!currents[i].Same(currents[j])&&group.ElementAt(i).Args[3].Inputs[0].Same(group.ElementAt(j).Args[3].Inputs[0]))return No("BuildContentsList","shared-material-capture");
            }
            foreach(var all in alls) {
                if(all.Args.Length!=2||!Action(all.Args[1])||!Widget(all.Receiver,"Game.Systems.UIUX.WButtonText",storage,self))return No("BuildContentsList","eject-all-action");
                var r=All((MethodInfo)all.Args[1].Data,all.Args[1].Inputs[0],all.Heap,storage,self);if(!r.Accepted)return r;
            }
            foreach(var path in flow.Paths) {
                var sorted=path.Events.FirstOrDefault(e=>Is(e,Storage,"get_SortedContents"));
                var count=path.Events.FirstOrDefault(e=>e.Kind=="call"&&e.Member.DeclaringType==typeof(Enumerable)&&e.Member.Name=="Count");
#if STARDEUS_1_0_OR_NEWER
                bool empty=path.Events.Any(e=>Is(e,Spawn,"Note"));
                if(path.Events.Where(e=>Is(e,Spawn,"Note")).Any(e=>!EmptyNote(e,self,m.DeclaringType,path)))return No("BuildContentsList","empty-note-lifetime-container-text-prefab");
#else
                bool empty=path.Events.Any(e=>Is(e,"Game.Systems.UIUX.WIconText","Load"));
#endif
                if(sorted==null||!sorted.Receiver.Same(storage))return No("BuildContentsList","sorted-storage-origin");
                if(empty) {
#if STARDEUS_1_0_OR_NEWER
                    if(path.Events.Count(e=>Is(e,Spawn,"Note"))!=1||path.Events.Any(e=>Is(e,Spawn,"Widget")))return No("BuildContentsList","empty-note-only");
#endif
                    if(!BehavioralFlow.Implies(path.Facts,sorted.Result,false)&&!(count!=null&&BehavioralFlow.Implies(path.Facts,count.Result,false)))return No("BuildContentsList","empty-state-condition");
                    if(path.Events.Any(e=>Is(e,"Game.Systems.UIUX.WButtonText","Load")||Is(e,"Game.Systems.UIUX.WButtonIconText2","Load")))return No("BuildContentsList","empty-state-only");
                }else {
                    if(count==null||!BehavioralFlow.Implies(path.Facts,sorted.Result,true)||!BehavioralFlow.Implies(path.Facts,count.Result,true))return No("BuildContentsList","nonempty-state-condition");
                    if(path.Result.Kind!="loop-summary"&&path.Events.Count(e=>Is(e,"Game.Systems.UIUX.WButtonText","Load"))!=1)return No("BuildContentsList","nonempty-eject-all");
                }
            }            foreach(var e in flow.Events)if(!RootEffect(e,self)
#if STARDEUS_1_0_OR_NEWER
                &&!PanelLabelEffect(e,flow,storage)
#endif
                )return No("BuildContentsList","unproved-refresh-effect");
            return BehaviorContractResult.Pass("BuildContentsList");
        }
        static bool PlainName(V label,V material) => BehavioralFlow.Call(label,"Game.Constants.MatType","get_NameT")&&Sig(label.Data as MemberInfo,false,"System.String")&&label.Inputs.Length==1&&label.Inputs[0].Same(material);
        static bool RowLabel(E row,V storage,V material)
        {
#if STARDEUS_1_0_OR_NEWER
            var flagMethod=((FieldInfo)row.Args[0].Data).DeclaringType.GetProperty("CarriesLots")?.GetGetMethod();
            if(!Sig(flagMethod,false,"System.Boolean"))return false;
            var flag=new V("call",flagMethod,material);
            if(PlainName(row.Args[1],material))return BehavioralFlow.Implies(row.Facts,flag,false);
            var label=row.Args[1];
            if(!BehavioralFlow.Call(label,"System.String","Concat")||!Sig(label.Data as MemberInfo,true,"System.String","System.String","System.String")||label.Inputs.Length!=2||!PlainName(label.Inputs[0],material)||!BehavioralFlow.Implies(row.Facts,flag,true))return false;
            var suffix=label.Inputs[1];
            return BehavioralFlow.Call(suffix,"Game.Systems.Inventory.MatLotUI","StorageLotTag")&&Sig(suffix.Data as MemberInfo,true,"System.String",Storage,"Game.Constants.MatType")&&Same(suffix.Inputs,storage,material);
#else
            return PlainName(row.Args[1],material);
#endif
        }
#if STARDEUS_1_0_OR_NEWER
        // This opt-in does not admit general branches. Both exact label arms must
        // reach their own row; all effects are independently checked by Root.
        static bool PanelLabelBranch(BehavioralFlow.Instruction branch,BehavioralFlow.Result flow,Type tabType)
        {
            if(!flow.BranchTests.TryGetValue(branch.Offset,out var tests)||tests.Count==0)return false;
            var storage=Field(V.Arg(0),tabType,"storage");
            foreach(var test in tests) {
                if(!BehavioralFlow.Call(test,"Game.Constants.MatType","get_CarriesLots")||!Sig(test.Data as MemberInfo,false,"System.Boolean")||test.Inputs.Length!=1||!ItemKey(test.Inputs[0],storage))return false;
                foreach(bool truth in new[]{false,true}) {
                    var paths=flow.Paths.Where(p=>BehavioralFlow.Implies(p.Facts,test,truth)).ToList();
                    if(paths.Count==0||paths.Any(p=>!p.Events.Any(e=>Is(e,"Game.Systems.UIUX.WButtonIconText2","Load")&&e.Site>branch.Offset&&e.Args.Length==4&&BehavioralFlow.FieldIs(e.Args[0],"Game.Constants.MatType","IconId")&&e.Args[0].Inputs[0].Same(test.Inputs[0])&&BehavioralFlow.Implies(e.Facts,test,truth)&&RowLabel(e,storage,test.Inputs[0]))))return false;
                }
            }
            return true;
        }
        static bool PanelLabelEffect(E e,BehavioralFlow.Result flow,V storage)
        {
            if(e.Kind!="call"||e.Result==null)return false;
            if(Is(e,"Game.Constants.MatType","get_CarriesLots"))return Sig(e.Member,false,"System.Boolean")&&ItemKey(e.Receiver,storage)&&flow.BranchTests.Values.Any(t=>t.Any(v=>v.Same(e.Result)));
            if(!Is(e,"Game.Systems.Inventory.MatLotUI","StorageLotTag")&&!Is(e,"System.String","Concat"))return false;
            var paths=flow.Paths.Where(p=>p.Events.Contains(e)).ToList();
            return paths.Count>0&&paths.All(path=> {
                var uses=path.Events.Where(row=>Is(row,"Game.Systems.UIUX.WButtonIconText2","Load")&&row.Args.Length==4&&BehavioralFlow.FieldIs(row.Args[0],"Game.Constants.MatType","IconId")&&RowLabel(row,storage,row.Args[0].Inputs[0])&&row.Args[1].Contains(e.Result)&&e.Facts.All(f=>BehavioralFlow.Implies(row.Facts,f.Test,f.Truth))).ToList();
                if(uses.Count!=1||path.Events.Count(other=>other.Kind=="call"&&Equals(other.Member,e.Member)&&other.Result!=null&&other.Result.Same(e.Result))!=1)return false;
                var matched=uses[0];var material=matched.Args[0].Inputs[0];
                var flagMethod=((FieldInfo)matched.Args[0].Data).DeclaringType.GetProperty("CarriesLots")?.GetGetMethod();
                return BehavioralFlow.Implies(e.Facts,new V("call",flagMethod,material),true);
            });
        }
        static bool EmptyNote(E note,V tab,Type tabType,BehavioralFlow.Path path)
        {
            if(!Sig(note.Member,true,"Game.Systems.UIUX.WText","Game.Utils.Lifetime","UnityEngine.RectTransform","System.Int32","System.String","System.String")||note.Args.Length!=5)return false;
            var life=note.Args[0];
            return BehavioralFlow.Call(life,"Game.Utils.Lifetime","CreateChild")&&life.Inputs.Length==4&&life.Inputs[0].Inputs[0].Same(tab)&&life.Inputs[1].IsConst("MatStorage.Contents")&&life.Inputs[2].IsConst(8)&&life.Inputs[3].IsConst(4)&&path.Events.Take(path.Events.IndexOf(note)).Any(e=>e.Kind=="store"&&BehavioralFlow.Member(e.Member,Tab,"contentsLifetime")&&e.Receiver.Same(tab)&&e.Args[0].Same(life))&&F(note.Args[1],"Game.Systems.UIUX.WGroup","Container",Field(tab,tabType,"contentsBlock"))&&note.Args[2].IsConst(0)&&BehavioralFlow.FieldIs(note.Args[3],"Game.Constants.T","StorageEmpty")&&((FieldInfo)note.Args[3].Data).IsStatic&&((FieldInfo)note.Args[3].Data).FieldType==typeof(string)&&note.Args[4].IsConst("WContentTextBlock");
        }
#endif
        static bool Widget(V v,string type,V storage,V tab) {
            if(!BehavioralFlow.Call(v,Spawn,"Widget")||!(((MethodInfo)v.Data).IsGenericMethod)||((MethodInfo)v.Data).GetGenericArguments()[0].FullName!=type||v.Inputs.Length!=4)return false;
            var life=v.Inputs[0];var container=v.Inputs[2];
            return v.Inputs[1].IsConst(type=="Game.Systems.UIUX.WButtonIconText2"?"WContent2Button":type=="Game.Systems.UIUX.WButtonText"?"WContent2ButtonSimple":"WContentText")&&BehavioralFlow.Call(life,"Game.Utils.Lifetime","CreateChild")&&life.Inputs[0].Inputs[0].Same(tab)&&F(container,"Game.Systems.UIUX.WGroup","Container",Field(tab,((FieldInfo)storage.Data).DeclaringType,"contentsBlock"));
        }
        static bool ItemKey(V v,V storage) {
            if(v==null||v.Kind!="call"||((MethodInfo)v.Data).Name!="get_Key"||v.Inputs.Length!=1)return false;
            var item=v.Inputs[0];if(item.Kind!="call"||((MethodInfo)item.Data).Name!="get_Current"||item.Inputs.Length!=1)return false;
            var iterator=item.Inputs[0];return iterator.Kind=="call"&&((MethodInfo)iterator.Data).Name=="GetEnumerator"&&iterator.Inputs.Length==1&&BehavioralFlow.Call(iterator.Inputs[0],Storage,"get_SortedContents")&&iterator.Inputs[0].Inputs[0].Same(storage);
        }
        static bool ItemValue(V v,V key)=>v!=null&&v.Kind=="call"&&((MethodInfo)v.Data).Name=="get_Value"&&v.Inputs.Length==1&&v.Inputs[0].Same(key.Inputs[0]);
        static BehaviorContractResult All(MethodInfo m,V closure,Dictionary<string,V> heap,V storage,V tab) {
            var f=BehavioralFlow.Analyze(m,heap,closure);if(!f.Accepted)return No("EjectAll",f.Failure);
            foreach(var p in f.Paths) {
                var dump=p.Events.Where(e=>Is(e,Storage,"DumpContents")).ToList();var reload=p.Events.Where(e=>e.Member?.Name=="ReloadTab"&&e.Kind=="call").ToList();
                if(dump.Count!=1||reload.Count!=1||!Sig(dump[0].Member,false,"System.Void","System.Boolean")||!Sig(reload[0].Member,false,"System.Void")||!dump[0].Receiver.Same(storage)||!BehavioralFlow.Member(dump[0].Receiver.ReadField,Tab,"storage")||dump[0].Receiver.ReadReceiver==null||!dump[0].Receiver.ReadReceiver.Same(tab)||!Same(dump[0].Args,V.Const(1))||!reload[0].Receiver.Same(tab)||reload[0].Args.Length!=0||p.Events.IndexOf(dump[0])>=p.Events.IndexOf(reload[0]))return No("EjectAll","current-tab-dump-then-reload");
                if(p.Events.Any(e=>e!=dump[0]&&e!=reload[0]&&!NanobotAdvisoryBehaviorContract.SafeDiagnostic(e)))return No("EjectAll","unproved-action-effect");
            }return BehaviorContractResult.Pass("EjectAll");
        }
        static BehaviorContractResult Menu(MethodInfo m,V closure,Dictionary<string,V> heap,V storage,V material,V tab) {
            var f=BehavioralFlow.Analyze(m,heap,closure);if(!f.Accepted)return No("RowClick",f.Failure);
            if(!ForeachProtocol(m,f))return No("RowClick","iterator-advance-current-finally-cleanup");
            var reads=f.Events.Where(e=>e.Kind=="call"&&e.Member.Name=="TryGetValue").ToList();
            if(reads.Count==0||reads.Any(e=>!BehavioralFlow.Call(e.Receiver,Storage,"get_Contents")||!CapturedStorage(e.Receiver.Inputs[0],storage)||e.Args.Length!=2||!e.Args[0].Same(material)))return No("RowClick","current-storage-material-quantity");
            var options=f.Events.Where(e=>Is(e,Utils,"QuantityChoiceOptions")).ToList();
            if(options.Count==0||options.Any(e=>e.Args.Length!=3||!e.Args[1].IsConst(0)||!e.Args[2].IsConst(0)||!Quantity(e.Args[0],e.Facts,reads,storage,material)))return No("RowClick","current-quantity-option-flags");
            var buttons=f.Events.Where(e=>Is(e,"Game.Systems.UIUX.QuickChoice","AddButton")).ToList();
            if(buttons.Count==0||buttons.Select(e=>e.Args.LastOrDefault()?.Data).Distinct().Count()!=1)return No("RowClick","unique-option-action-origin");
            foreach(var b in buttons) {
                if(b.Args.Length<2||!Action(b.Args[1])||!BehavioralFlow.Call(b.Args[0],Utils,"QuantityChoiceLabel")||b.Args[0].Inputs.Length!=2)return No("RowClick","quantity-label-action");
                var qty=b.Args[0].Inputs[0];var option=b.Args[0].Inputs[1];
                if(!Quantity(qty,b.Facts,reads,storage,material)||option.Kind!="call"||((MethodInfo)option.Data).Name!="get_Current"||option.Inputs.Length!=1||option.Inputs[0].Kind!="call"||((MethodInfo)option.Inputs[0].Data).Name!="GetEnumerator"||!BehavioralFlow.Call(option.Inputs[0].Inputs[0],Utils,"QuantityChoiceOptions")||!option.Inputs[0].Inputs[0].Inputs[0].Same(qty))return No("RowClick","per-option-quantity-provenance");
                if(b.Args[1].Inputs[0].Kind!="new")return No("RowClick","fresh-option-capture");
                var r=Eject((MethodInfo)b.Args[1].Data,b.Args[1].Inputs[0],b.Heap,storage,material,option);if(!r.Accepted)return r;
                if(!f.Events.Any(e=>e.Kind=="call"&&e.Member.Name=="Ask"&&e.Args.Length==1&&e.Args[0].Same(b.Receiver)&&ShowReceiver(e.Receiver,tab,((FieldInfo)storage.Data).DeclaringType)))return No("RowClick","current-tab-menu-query");
            }
            foreach(var group in buttons.GroupBy(e=>e.Site)) {
                var a=group.ToList();for(int i=0;i<a.Count;i++)for(int j=i+1;j<a.Count;j++)if(a[i].Args[0].Inputs[1].Generation!=a[j].Args[0].Inputs[1].Generation&&a[i].Args[1].Inputs[0].Same(a[j].Args[1].Inputs[0]))return No("RowClick","shared-option-capture");
            }
            foreach(var path in f.Paths.Where(p=>p.Result.Kind!="loop-summary")) {
                var menu=path.Events.FirstOrDefault(e=>Is(e,"Game.Systems.UIUX.QuickChoice","Create"));
                var shows=path.Events.Where(e=>e.Kind=="call"&&e.Member.Name=="Ask"&&menu!=null&&Same(e.Args,menu.Result)&&ShowReceiver(e.Receiver,tab,((FieldInfo)storage.Data).DeclaringType)).ToList();
                if(menu==null||!menu.Args[1].IsConst(0)||shows.Count!=1||path.Events.Any(e=>Is(e,"Game.Systems.UIUX.QuickChoice","AddButton")&&path.Events.IndexOf(e)>path.Events.IndexOf(shows[0])))return No("RowClick","show-menu-after-options");
            }            foreach(var e in f.Events)if(!MenuEffect(e))return No("RowClick","unproved-menu-effect");
            return BehaviorContractResult.Pass("RowClick");
        }
        static bool CapturedStorage(V actual,V expected) => actual!=null&&actual.Same(expected)&&actual.ReadField!=null&&actual.ReadField.FieldType.FullName==Storage&&actual.ReadField.DeclaringType.FullName!=Tab&&actual.ReadReceiver!=null&&actual.ReadReceiver.Kind=="new";        static bool ShowReceiver(V receiver,V tab,Type tabType) => receiver!=null&&BehavioralFlow.FieldIs(receiver,"Game.Systems.UIUX.UIQuery","ShowQuickChoice")&&BehavioralFlow.FieldIs(receiver.Inputs[0],"Game.Data.GameState","UIQuery")&&receiver.Inputs[0].Inputs[0].Same(Field(tab,tabType,"S"));        static bool Quantity(V qty,IEnumerable<BehavioralFlow.Fact> facts,List<E> reads,V storage,V material) {
            if(qty.IsConst(0))return reads.Any(r=>BehavioralFlow.Implies(facts,r.Result,false));
            return qty.Kind=="lookup-value"&&BehavioralFlow.Call(qty.Inputs[0],Storage,"get_Contents")&&qty.Inputs[0].Inputs[0].Same(storage)&&qty.Inputs[1].Same(material)&&reads.Any(r=>BehavioralFlow.Implies(facts,r.Result,true));
        }
        static BehaviorContractResult Eject(MethodInfo m,V closure,Dictionary<string,V> heap,V storage,V material,V option) {
            var f=BehavioralFlow.Analyze(m,heap,closure);if(!f.Accepted)return No("QuantityClick",f.Failure);
            foreach(var p in f.Paths) {
                var ejects=p.Events.Where(e=>Is(e,Storage,"Eject")).ToList();if(ejects.Count!=1||!Sig(ejects[0].Member,false,"Game.Components.UnstoredMatComp","Game.Constants.MatType","System.Boolean","System.Int32")||!CapturedStorage(ejects[0].Receiver,storage)||!Same(ejects[0].Args,material,V.Const(1),option))return No("QuantityClick","eject-storage-material-option-flags");
                var eject=ejects[0];bool nonnull=BehavioralFlow.Implies(p.Facts,eject.Result,true);
                var writes=p.Events.Where(e=>e.Kind=="store"||Is(e,"Game.Components.UnstoredMatComp","set_IsForbidden")).ToList();var updates=p.Events.Where(e=>e.Kind=="call"&&e.Member.Name=="UpdateForbiddenIcon").ToList();
                if(nonnull&&(writes.Count!=1||!BehavioralFlow.Member(writes[0].Member,"Game.Components.UnstoredMatComp","set_IsForbidden")||!Sig(writes[0].Member,false,"System.Void","System.Boolean")||!writes[0].Receiver.Same(eject.Result)||!Same(writes[0].Args,V.Const(1))||updates.Count!=1||!BehavioralFlow.Member(updates[0].Member,"Game.Components.UnstoredMatComp","UpdateForbiddenIcon")||!Sig(updates[0].Member,false,"System.Void","System.Boolean")||!updates[0].Receiver.Same(eject.Result)||!Same(updates[0].Args,V.Const(1))))return No("QuantityClick","returned-pile-forbidden-policy");
                if(!nonnull&&(writes.Count!=0||updates.Count!=0))return No("QuantityClick","null-return-policy");
                if(p.Events.Any(e=>e!=eject&&!writes.Contains(e)&&!updates.Contains(e)&&!NanobotAdvisoryBehaviorContract.SafeDiagnostic(e)))return No("QuantityClick","no-row-use-after-eject");
            }return BehaviorContractResult.Pass("QuantityClick");
        }
        static bool ClosureConstructor(E e) {
            if(!(e.Member is ConstructorInfo c)||e.Args.Length!=0||c.DeclaringType.DeclaringType==null)return false;
            // Constructor summary is checked, not inferred from generated names.
            return BehavioralFlow.PureConstructor(c);
        }
        static bool Sig(MemberInfo m,bool s,string r,params string[] a)=>BehavioralFlow.Signature(m,s,r,a);
        static bool NativeSignature(MemberInfo member) {
            string t=member.DeclaringType.FullName,n=member.Name;
#if STARDEUS_1_0_OR_NEWER
            if(t==Spawn&&n=="Note")return Sig(member,true,"Game.Systems.UIUX.WText","Game.Utils.Lifetime","UnityEngine.RectTransform","System.Int32","System.String","System.String");
#endif
            if(t==Spawn&&n=="Widget")return member is MethodInfo m&&m.IsStatic&&m.IsGenericMethod&&m.GetGenericArguments().Length==1&&m.ReturnType==m.GetGenericArguments()[0]&&m.GetParameters().Select(p=>p.ParameterType.FullName).SequenceEqual(new[]{"Game.Utils.Lifetime","System.String","UnityEngine.RectTransform","System.Int32"});
            if(t=="Game.Utils.Lifetime")return n=="Dispose"?Sig(member,false,"System.Void"):n=="CreateChild"&&Sig(member,false,"Game.Utils.Lifetime","System.String","System.Int32","System.Int32");
            if(t=="Game.Constants.MatType"&&n=="get_NameT")return Sig(member,false,"System.String");
            if(t=="Game.Utils.Units"&&n=="Num")return Sig(member,true,"System.String","System.Int32");
            if(t=="Game.Utils.Texts"&&n=="Italic")return Sig(member,true,"System.String","System.String");
            if(t=="UnityEngine.Component"&&n=="get_gameObject")return Sig(member,false,"UnityEngine.GameObject");
            if(t=="Game.UI.UIUtils"&&n=="AddCodexTooltip")return Sig(member,true,"System.Void","Game.Utils.Lifetime","UnityEngine.GameObject","Game.Systems.UIUX.WBase","Game.Data.Def","System.Boolean","System.Single","System.Boolean","System.Boolean");
            if(t=="Game.Systems.UIUX.WIconText"&&n=="Load")return Sig(member,false,"System.Void","System.String","System.String");
            if(t=="Game.Systems.UIUX.WButtonIconText2"&&n=="Load")return Sig(member,false,"System.Void","System.String","System.String","System.String","System.Action");
            if(t=="Game.Systems.UIUX.WButtonText"&&n=="Load")return Sig(member,false,"System.Void","System.String","System.Action");
            if(t==Storage&&(n=="get_Contents"||n=="get_SortedContents"))return member is MethodInfo getter&&!getter.IsStatic&&getter.GetParameters().Length==0&&MaterialSequenceType(getter.ReturnType,n=="get_Contents");
            if(t==Utils&&n=="QuantityChoiceOptions")return member is MethodInfo opts&&opts.IsStatic&&opts.ReturnType==typeof(IOrderedEnumerable<int>)&&opts.GetParameters().Select(p=>p.ParameterType).SequenceEqual(new[]{typeof(int),typeof(bool),typeof(bool)});
            if(t==Utils&&n=="QuantityChoiceLabel")return Sig(member,true,"System.String","System.Int32","System.Int32");
            if(t=="Game.Systems.UIUX.QuickChoice")return n=="Create"?Sig(member,true,t,"System.String","System.Boolean"):n=="AddButton"&&Sig(member,false,t,"System.String","System.Action");
            return n=="Ask"&&member is MethodInfo ask&&!ask.IsStatic&&ask.ReturnType==typeof(bool)&&ask.GetParameters().Length==1&&ask.GetParameters()[0].ParameterType.FullName=="Game.Systems.UIUX.QuickChoice";
        }
        // Iterator objects are fresh results even when obtained from the same
        // sequence. Advance, Current and finally cleanup must use that same
        // object; source equality alone cannot establish this protocol.
        static bool ForeachProtocol(MethodInfo method,BehavioralFlow.Result flow)
        {
            var clauses=method.GetMethodBody().ExceptionHandlingClauses;
            foreach(var path in flow.Paths) {
                var acquired=path.Events.Where(e=>e.Kind=="call"&&e.Member is MethodInfo member&&member.DeclaringType.IsGenericType&&member.DeclaringType.GetGenericTypeDefinition()==typeof(IEnumerable<>)&&member.Name=="GetEnumerator").ToList();
                foreach(var acquire in acquired) {
                    if(!Sequence(acquire.Receiver)||acquire.Result==null)return false;
                    var iterator=acquire.Result;
                    var operations=path.Events.Where(e=>e.Kind=="call"&&e.Receiver!=null&&e.Receiver.Same(iterator)&&(e.Member.Name=="MoveNext"||e.Member.Name=="get_Current")).ToList();
                    if(operations.Count==0)return false;
                    var scope=clauses.Where(c=>c.Flags==ExceptionHandlingClauseOptions.Finally&&operations.All(e=>e.Site>=c.TryOffset&&e.Site<c.TryOffset+c.TryLength)).ToList();
                    if(scope.Count!=1)return false;
                    var finallyScope=scope[0];
                    var cleanup=path.Events.Where(e=>Is(e,"System.IDisposable","Dispose")&&e.Receiver.Same(iterator)).ToList();
                    foreach(var operation in operations.Where(e=>e.Member.Name=="get_Current")) {
                        var advance=path.Events.Take(path.Events.IndexOf(operation)).LastOrDefault(e=>Is(e,"System.Collections.IEnumerator","MoveNext"));
                        if(advance==null||!advance.Receiver.Same(iterator)||!BehavioralFlow.Implies(operation.Facts,advance.Result,true))return false;
                    }
                    if(cleanup.Any(e=>e.Site<finallyScope.HandlerOffset||e.Site>=finallyScope.HandlerOffset+finallyScope.HandlerLength||!BehavioralFlow.Implies(e.Facts,iterator,true)))return false;
                    if(path.Result.Kind!="loop-summary") {
                        bool nullIterator=BehavioralFlow.Implies(path.Facts,iterator,false);
                        if(nullIterator?cleanup.Count!=0:cleanup.Count!=1)return false;
                    }
                    // Normal loop summaries stop before leaving the try, but the
                    // same resolved iterator still needs a reachable cleanup in
                    // its owning finally on all non-null normal exit paths.
                    if(!flow.Paths.Where(p=>p.Result.Kind!="loop-summary"&&p.Events.Any(e=>e.Result!=null&&e.Result.Same(iterator)&&e.Site==acquire.Site)&&!BehavioralFlow.Implies(p.Facts,iterator,false)).Any(p=>p.Events.Any(e=>Is(e,"System.IDisposable","Dispose")&&e.Receiver.Same(iterator)&&e.Site>=finallyScope.HandlerOffset&&e.Site<finallyScope.HandlerOffset+finallyScope.HandlerLength)))return false;
                }
            }
            return true;
        }        static bool MaterialSequenceType(Type type,bool dictionary) {
            if(!type.IsGenericType)return false;var args=type.GetGenericArguments();
            if(dictionary)return type.GetGenericTypeDefinition()==typeof(Dictionary<,>)&&args[0].FullName=="Game.Constants.MatType"&&args[1]==typeof(int);
            if(type.GetGenericTypeDefinition()!=typeof(IOrderedEnumerable<>)||!args[0].IsGenericType||args[0].GetGenericTypeDefinition()!=typeof(KeyValuePair<,>))return false;
            var pair=args[0].GetGenericArguments();return pair[0].FullName=="Game.Constants.MatType"&&pair[1]==typeof(int);
        }        static bool Sequence(V v)=>BehavioralFlow.Call(v,Storage,"get_SortedContents")||BehavioralFlow.Call(v,Utils,"QuantityChoiceOptions");
        static bool Iterator(V v)=>v!=null&&v.Kind=="call"&&v.Data is MethodInfo m&&m.DeclaringType.IsGenericType&&m.DeclaringType.GetGenericTypeDefinition()==typeof(IEnumerable<>)&&m.Name=="GetEnumerator"&&m.GetParameters().Length==0&&v.Inputs.Length==1&&Sequence(v.Inputs[0]);
        static bool FrameworkRead(E e) {
            if(!(e.Member is MethodInfo m))return false;string t=m.DeclaringType.FullName;
            if(t=="System.Collections.IEnumerator")return m.Name=="MoveNext"&&m.ReturnType==typeof(bool)&&e.Args.Length==0&&Iterator(e.Receiver);
            if(t=="System.IDisposable")return m.Name=="Dispose"&&e.Args.Length==0&&Iterator(e.Receiver);
            if(m.DeclaringType.IsGenericType) {var d=m.DeclaringType.GetGenericTypeDefinition();return (d==typeof(IEnumerable<>)&&m.Name=="GetEnumerator"&&Sequence(e.Receiver)||d==typeof(IEnumerator<>)&&m.Name=="get_Current"&&Iterator(e.Receiver)||d==typeof(KeyValuePair<,>)&&(m.Name=="get_Key"||m.Name=="get_Value"))&&e.Args.Length==0 || d==typeof(Dictionary<,>)&&m.Name=="TryGetValue"&&e.Args.Length==2;}
            return t=="System.Linq.Enumerable"&&m.Name=="Count"&&m.IsStatic&&m.ReturnType==typeof(int)&&e.Args.Length==1&&BehavioralFlow.Call(e.Args[0],Storage,"get_SortedContents");
        }
        static bool RootEffect(E e,V tab) {
            if(e.Kind=="store")return e.Receiver.Kind=="new"||e.Receiver.Same(tab)&&BehavioralFlow.Member(e.Member,Tab,"contentsLifetime");
            if(e.Kind!="call")return false;if(ClosureConstructor(e)||FrameworkRead(e)||NanobotAdvisoryBehaviorContract.SafeDiagnostic(e))return true;
            if(e.Member is MethodInfo&&!NativeSignature(e.Member))return false;
            if(e.Member is ConstructorInfo c)return c.DeclaringType==typeof(Action)&&e.Args.Length==2&&e.Args[1].Kind=="function";
            string t=e.Member.DeclaringType.FullName,n=e.Member.Name;
            return t==Spawn&&(n=="Widget"
#if STARDEUS_1_0_OR_NEWER
                ||n=="Note"
#endif
                )||t=="Game.Utils.Lifetime"&&(n=="Dispose"&&F(e.Receiver,Tab,"contentsLifetime",tab)&&e.Args.Length==0||n=="CreateChild"&&e.Receiver.Kind=="field"&&((FieldInfo)e.Receiver.Data).Name=="lifetime"&&e.Receiver.Inputs[0].Same(tab))||t==Storage&&n=="get_SortedContents"||t=="Game.Constants.MatType"&&(n=="get_IconId"||n=="get_NameT"||n=="get_Def")||t=="Game.Utils.Units"&&n=="Num"||t=="Game.Utils.Texts"&&n=="Italic"||t=="UnityEngine.Component"&&n=="get_gameObject"||t=="Game.UI.UIUtils"&&n=="AddCodexTooltip"||t=="Game.Systems.UIUX.WIconText"&&n=="Load"||t=="Game.Systems.UIUX.WButtonIconText2"&&n=="Load"||t=="Game.Systems.UIUX.WButtonText"&&n=="Load";
        }
        static bool MenuEffect(E e) {
            if(e.Kind=="store")return e.Receiver.Kind=="new";
            if(e.Kind!="call")return false;if(ClosureConstructor(e)||FrameworkRead(e)||NanobotAdvisoryBehaviorContract.SafeDiagnostic(e))return true;
            if(e.Member is MethodInfo&&!NativeSignature(e.Member))return false;
            if(e.Member is ConstructorInfo c)return c.DeclaringType==typeof(Action)&&e.Args.Length==2&&e.Args[1].Kind=="function";
            string t=e.Member.DeclaringType.FullName,n=e.Member.Name;
            return t==Storage&&n=="get_Contents"||t==Utils&&(n=="QuantityChoiceOptions"||n=="QuantityChoiceLabel")||t=="Game.Systems.UIUX.QuickChoice"&&(n=="Create"||n=="AddButton")||n=="Ask"&&e.Args.Length==1&&e.Args[0]!=null&&BehavioralFlow.Call(e.Args[0],"Game.Systems.UIUX.QuickChoice","Create");
        }
    }
}
