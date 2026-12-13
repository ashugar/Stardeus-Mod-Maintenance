using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;

namespace OrbotronUpgrade
{
    internal sealed partial class RecoveryContractInspection
    {
        private partial void Abilities()
        {
            Type jobs=T("Game.Systems.Mental.Jobs"), job=T("Game.Systems.Mental.JobType"),
                slot=T("Game.Systems.Mental.JobSlot"), holder=T("Game.Systems.AI.IAbilityHolder");
            var has=M(holder,"HasAbility",typeof(bool),typeof(int));
            var definitions=jobs.GetMethods(BindingFlags.Public|BindingFlags.Instance|BindingFlags.DeclaredOnly)
                .Where(m=>m.Name=="SyncWithAbilities" && m.IsGenericMethodDefinition &&
                    m.GetGenericArguments().Length==1 && m.ReturnType==typeof(bool) &&
                    m.GetParameters().Length==1 && m.GetParameters()[0].ParameterType==m.GetGenericArguments()[0]).ToArray();
            if(definitions.Length!=1)throw new RecoveryContractException(jobs.FullName+".SyncWithAbilities: generic signature missing or ambiguous.");
            var sync=definitions[0];var generic=sync.GetGenericArguments()[0];
            if(generic.GenericParameterAttributes!=GenericParameterAttributes.None ||
                !generic.GetGenericParameterConstraints().SequenceEqual(new[]{holder}))
                throw new RecoveryContractException(jobs.FullName+".SyncWithAbilities: ability-holder constraint changed.");
            var lacks=M(slot,"SetLacksAbilities",typeof(void),typeof(bool)); ValidateLacksSetter(slot,lacks);
            var add=M(jobs,"AddJob",slot,job,typeof(byte));
            var affinity=MS(T("Game.Systems.Mental.JobAffinities"),"ApplyToNewSlot",typeof(void),slot);
            var dictionary=typeof(Dictionary<,>).MakeGenericType(typeof(int),slot);
            var lookup=dictionary.GetMethod("TryGetValue",new[]{typeof(int),slot.MakeByRefType()});
            var all=F(job,"All");var enabled=F(job,"EnabledByAbilitiesH");var any=F(job,"RequireAnyAbilities");
            var slots=F(jobs,"JobSlots");var hash=F(job,"IdHash");
            var il=new RecoveryIl(sync);var flow=new RecoveryFlow(il);
            Only(il,flow,Array.Empty<FieldInfo>(),RecoveryLoopProof.EnumerationCalls(il).Concat(new[]{has,lacks,add,affinity,lookup}));
            RecoveryLoopProof.Verify(il,flow);
            il.Require(flow.Loops.CounterLocals.Length==1,"ability loop must have one proved reverse ability traversal");
            int counter=flow.Loops.CounterLocals[0], inner=flow.Loops.HeaderForCounter(counter);
            int latch=flow.Loops.LatchForHeader(inner);
            var hasEffects=flow.Paths.SelectMany(p=>p.Effects).Where(e=>Member(e,has)).ToArray();
            il.Require(hasEffects.Length>0,"missing per-ability checks");
            RecoveryValue currentJob=null, abilityElement=null;
            foreach(var effect in hasEffects)
            {
                il.Require(effect.Values.Length==2 && effect.Values[0].Same(A(1)) &&
                    effect.Values[1].Kind=="iteration-element","ability holder or item provenance changed");
                var array=effect.Values[1].Inputs[0];
                il.Require(array.Kind=="field" && Same((FieldInfo)array.Data,enabled),"ability list changed");
                if(currentJob==null){currentJob=array.Inputs[0];abilityElement=effect.Values[1];}
                else il.Require(currentJob.Same(array.Inputs[0]) && abilityElement.Same(effect.Values[1]),"ability traversal source is ambiguous");
            }
            il.Require(CollectionItem(currentJob,out var collection) && collection.Same(V(all,RecoveryValue.Null)),
                "ability jobs must originate in current job registry");
            var ability=C(has,A(1),abilityElement);
            var requireAny=V(any,currentJob);var configured=V(enabled,currentJob);
            var dict=V(slots,A(0));var key=V(hash,currentJob);
            var contains=new RecoveryValue("contains",null,dict,key);
            var existing=new RecoveryValue("lookup",null,dict,key);
            var lackEffects=flow.Paths.SelectMany(p=>p.Effects).Where(e=>Member(e,lacks)).ToArray();
            il.Require(lackEffects.Length>0,"existing job ability restriction path missing");
            var boolLocals=lackEffects.SelectMany(e=>e.Values[1].Origins).Distinct().Where(n=>
                il.Locals[n].LocalType==typeof(bool) && Enumerable.Range(inner,latch-inner)
                    .Any(k=>RecoveryFlow.Local(il.Code[k].Op,il.Code[k].Operand,true,out int written)&&written==n)).ToArray();
            il.Require(boolLocals.Length==1,"ability aggregation state is not uniquely proved");
            int capableLocal=boolLocals[0];
            il.Require(flow.HeaderEntries.TryGetValue(inner,out var entries) && entries.All(e=>
                e.TryGetValue(capableLocal,out var initial)&&initial.IsNumber(1)),
                "empty ability set must start capable");
            var cycles=flow.Paths.Where(p=>p.LoopHeader==inner).ToArray();
            bool allCycle=false,anyCycle=false;
            foreach(var path in cycles)
            {
                bool hasAbility=Entails(il,path,ability,true),missingAbility=Entails(il,path,ability,false);
                bool requiresAny=Entails(il,path,requireAny,true),requiresAll=Entails(il,path,requireAny,false);
                il.Require(hasAbility&&requiresAll || missingAbility&&requiresAny,
                    "ability loop continuation does not implement all/any aggregation");
                il.Require(path.ExitLocals.TryGetValue(capableLocal,out var value)&&value.IsNumber(hasAbility?1:0),
                    "ability aggregate state transfer changed");
                allCycle|=hasAbility&&requiresAll;anyCycle|=missingAbility&&requiresAny;
            }
            il.Require(allCycle&&anyCycle,"both all-required and any-required continuation cases are required");
            var outerHeaders=flow.Paths.Where(p=>p.LoopHeader>=0&&p.LoopHeader!=inner).Select(p=>p.LoopHeader).Distinct().ToArray();
            il.Require(outerHeaders.Length==1,"job registry traversal is not uniquely proved");
            foreach(var path in flow.Paths.Where(p=>p.LoopHeader!=inner))
            {
                bool visitsJob=path.Effects.Any(e=>Member(e,has)||Member(e,lookup));
                if(!visitsJob)
                {
                    // A null list skips the current job; an empty registry never enters its body.
                    if(path.LoopHeader>=0) il.Require(Entails(il,path,configured,false),"job traversal skipped a nonnull ability contract");
                    continue;
                }
                var lookups=path.Effects.Where(e=>Member(e,lookup)).ToArray();
                il.Require(lookups.Length==1 && lookups[0].Values[0].Same(dict)&&lookups[0].Values[1].Same(key),
                    "ability result must rejoin the same current job lookup");
                il.Require(path.ExitLocals.TryGetValue(capableLocal,out var capable),"ability aggregate unavailable at publication");
                bool checkedAbility=path.Effects.Any(e=>Member(e,has));
                if(checkedAbility) il.Require(RecoveryBooleanProof.Equivalent(il,
                    RecoveryBooleanProof.And(RecoveryBooleanProof.Domain(new[]{path}),capable),
                    RecoveryBooleanProof.And(RecoveryBooleanProof.Domain(new[]{path}),ability)),
                    "terminating ability result does not control capability");
                else il.Require(capable.IsNumber(1),"empty ability set must remain capable");
                var restrictions=path.Effects.Where(e=>Member(e,lacks)).ToArray();
                var additions=path.Effects.Where(e=>Member(e,add)).ToArray();
                var affinities=path.Effects.Where(e=>Member(e,affinity)).ToArray();
                if(path.When(contains,true))
                {
                    il.Require(restrictions.Length==1 && restrictions[0].Values[0].Same(existing)&&
                        RecoveryBooleanProof.Equivalent(il,restrictions[0].Values[1],RecoveryBooleanProof.Not(capable)),
                        "existing slot temporary restriction changed");
                    il.Require(additions.Length==0&&affinities.Length==0,"existing ability slot must not be recreated");
                }
                else
                {
                    il.Require(path.When(contains,false)&&restrictions.Length==0,"ability lookup split changed");
                    bool eligible=RecoveryBooleanProof.Equivalent(il,capable,N(1));
                    bool ineligible=RecoveryBooleanProof.Equivalent(il,capable,N(0));
                    il.Require(eligible||ineligible,"unproved ability result at insertion");
                    if(eligible)
                    {
                        il.Require(additions.Length==1&&additions[0].Values[0].Same(A(0))&&
                            additions[0].Values[1].Same(currentJob)&&additions[0].Values[2].IsNumber(1),
                            "ability-created job identity/level changed");
                        il.Require(affinities.Length==1&&affinities[0].Values[0].Same(C(add,A(0),currentJob,N(1)))&&
                            additions[0].Instruction<affinities[0].Instruction,"new ability slot affinity application changed");
                    }
                    else il.Require(additions.Length==0&&affinities.Length==0,"incapable missing job must not be inserted");
                }
            }
            ValidateNativeAbilitySources();
        }
        private void ValidateLacksSetter(Type slot,MethodBase setter)
        {
            var field=F(slot,"LacksAbilities");var callback=F(slot,"changedB");
            var invoke=M(callback.FieldType,"Invoke",typeof(void));
            var il=new RecoveryIl(setter);var flow=new RecoveryFlow(il);Acyclic(il,flow);
            Only(il,flow,new[]{field},new[]{invoke});
            var changed=RecoveryBooleanProof.Not(RecoveryBooleanProof.Equal(V(field,A(0)),A(1)));
            var writes=flow.Paths.Where(p=>p.Effects.Any(e=>e.Kind=="write"));
            il.Require(RecoveryBooleanProof.Equivalent(il,RecoveryBooleanProof.Domain(writes),changed),
                "temporary ability flag must change only when value changes");
            foreach(var path in writes)RequireWrite(il,path,field,A(0),A(1));
            var notifications=flow.Paths.Where(p=>p.Effects.Any(e=>Member(e,invoke)));
            il.Require(RecoveryBooleanProof.Equivalent(il,RecoveryBooleanProof.Domain(notifications),
                RecoveryBooleanProof.And(changed,V(callback,A(0)))),"ability flag notification condition changed");
            foreach(var path in notifications)
                il.Require(path.Effects.Count(e=>Member(e,invoke)&&e.Values[0].Same(V(callback,A(0))))==1 &&
                    path.Effects.Single(e=>e.Kind=="write").Instruction<path.Effects.Single(e=>Member(e,invoke)).Instruction,
                    "ability flag callback target/order changed");
        }
        private void ValidateNativeAbilitySources()
        {
            Type being=T("Game.Systems.Creatures.BeingData");
            var sources=F(being,"AbilitySources");var sourceType=sources.FieldType.GetGenericArguments().Single();
            var ability=F(sourceType,"Ability");var sourceSlot=F(sourceType,"Slot");
            var id=F(ability.FieldType,"IdH");
            var usable=M(sourceSlot.FieldType,"get_IsUsableWithParent",typeof(bool));
            var method=M(being,"HasAbility",typeof(bool),typeof(int));
            var il=new RecoveryIl(method);var flow=new RecoveryFlow(il);
            var collections=il.Code.Select(i=>i.Operand).OfType<MethodBase>().Where(m=>
                RecoveryLoopProof.ListMethod(m)&&(m.Name=="get_Count"||m.Name=="get_Item")).Distinct().ToArray();
            Only(il,flow,Array.Empty<FieldInfo>(),collections.Concat(new[]{usable}));
            RecoveryLoopProof.Verify(il,flow);
            var source=flow.Paths.SelectMany(p=>p.Effects).Where(e=>Member(e,usable)).Select(e=>e.Values[0]).FirstOrDefault();
            il.Require(source!=null&&source.Kind=="field"&&Same((FieldInfo)source.Data,sourceSlot)&&
                source.Inputs[0].Kind=="iteration-element"&&source.Inputs[0].Inputs[0].Same(V(sources,A(0))),
                "ability source must belong to this being");
            var item=source.Inputs[0];
            var matches=RecoveryBooleanProof.Equal(V(id,V(ability,item)),A(1));
            var works=C(usable,V(sourceSlot,item));
            bool success=false,refusal=false;
            foreach(var path in flow.Paths)
            {
                if(path.LoopHeader>=0)
                {
                    il.Require(Entails(il,path,RecoveryBooleanProof.And(matches,works),false),
                        "ability traversal must continue only without a working match");
                    continue;
                }
                il.Require(path.Returned!=null&&(path.Returned.IsNumber(0)||path.Returned.IsNumber(1)),
                    "native ability Boolean return changed");
                if(path.Returned.IsNumber(1))
                { success=true;il.Require(Entails(il,path,RecoveryBooleanProof.And(matches,works),true),"ability granted without matching usable source"); }
                else refusal=true;
            }
            il.Require(success&&refusal,"native ability success/refusal paths missing");
            ValidateAbilityProviders(sourceSlot.FieldType);
        }
        private void ValidateAbilityProviders(Type provider)
        {
            var body=T("Game.Systems.BodyParts.BodyPartSlot");
            var inventory=T("Game.Systems.Items.InventoryItemSlot");
            var trait=T("Game.Systems.Traits.TraitSlot");
            var implementations=native.GetTypes().Where(t=>!t.IsInterface&&!t.IsAbstract&&provider.IsAssignableFrom(t)).ToArray();
            if(implementations.Length!=3||!implementations.All(t=>t==body||t==inventory||t==trait))
                throw new RecoveryContractException(provider.FullName+": unrecognized native ability-source provider.");
            var state=F(body,"state");var stateGetter=M(state.FieldType,"get_IsUsableWithParent",typeof(bool));
            var bodyGetter=M(body,"get_IsUsableWithParent",typeof(bool));
            ProveBooleanGetter(bodyGetter,new[]{stateGetter},RecoveryBooleanProof.And(V(state,A(0)),C(stateGetter,V(state,A(0)))));
            var flags=F(state.FieldType,"Flags");
            int mask=Convert.ToInt32(Enum.Parse(flags.FieldType,"Incapacitated"))|
                Convert.ToInt32(Enum.Parse(flags.FieldType,"Destroyed"))|
                Convert.ToInt32(Enum.Parse(flags.FieldType,"ParentUnusable"));
            ProveBooleanGetter(stateGetter,Array.Empty<MethodBase>(),RecoveryBooleanProof.Equal(
                new RecoveryValue("and",null,V(flags,A(0)),N(mask)),N(0)));
            ProveBooleanGetter(M(inventory,"get_IsUsableWithParent",typeof(bool)),Array.Empty<MethodBase>(),V(F(inventory,"Item"),A(0)));
            ProveBooleanGetter(M(trait,"get_IsUsableWithParent",typeof(bool)),Array.Empty<MethodBase>(),N(1));
        }
        private void ProveBooleanGetter(MethodBase method,IEnumerable<MethodBase> calls,RecoveryValue expected)
        {
            var il=new RecoveryIl(method);var flow=new RecoveryFlow(il);Acyclic(il,flow);
            Only(il,flow,Array.Empty<FieldInfo>(),calls);
            il.Require(RecoveryBooleanProof.Equivalent(il,RecoveryBooleanProof.ReturnValue(flow.Paths),expected),
                "native ability-source restriction changed");
        }
    }
}
