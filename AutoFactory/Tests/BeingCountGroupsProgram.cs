using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using AutoFactory;
using Game.Data;
using Game.Systems.Creatures;
namespace Game.Data { public sealed class Def { public int Id; } }
namespace Game.Systems.Creatures {
 public sealed class Species { public Def Def; }
 public sealed class BeingData { public Species Species; public bool Eligible; public int Id; }
}
internal static class BeingCountGroupsProgram {
 static int checks; static Dictionary<uint,BeingData>.ValueCollection Values(IEnumerable<BeingData> records)=>records.Select((b,i)=>(b,i)).ToDictionary(x=>(uint)x.i,x=>x.b).Values;
 static void Check(bool condition,string name) { if(!condition) throw new Exception(name); checks++; }
 static int Count(IEnumerable<BeingData> records,Def product,List<int> trace=null) { int n=0;foreach(var b in records) if(b?.Species?.Def==product){trace?.Add(b.Id);if(b.Eligible)n++;}return n; }
 static void Parity(BeingData[] records,Def[] products) {
  var groups=new BeingCountGroups();groups.Build(Values(records),new HashSet<Def>(products));
  foreach(var p in products){var a=new List<int>();var b=new List<int>();Check(Count(records,p,a)==Count(groups.GetRecords(p),p,b),"count parity");Check(a.SequenceEqual(b),"registry order parity");}
  groups.Clear();Check(!groups.IsBuilt,"clear built flag");foreach(var p in products)Check(!groups.GetRecords(p).Any(),"clear references");
 }
 static void Main(){
  var ps=Enumerable.Range(0,20).Select(i=>new Def{Id=i}).ToArray();var rng=new Random(189);
  var records=Enumerable.Range(0,10000).Select(i=>new BeingData{Id=i,Species=i%23==0?null:new Species{Def=ps[rng.Next(ps.Length)]},Eligible=i%3!=0}).ToArray();records[3]=null;
  Parity(records,ps);Parity(Array.Empty<BeingData>(),ps);Parity(records,Array.Empty<Def>());
  var g=new BeingCountGroups();g.Build(null,new HashSet<Def>(ps));Check(g.IsBuilt,"null query is built empty");Check(!g.GetRecords(ps[0]).Any(),"null query empty");g.Clear();
  var one=new BeingData{Id=1,Species=new Species{Def=ps[0]},Eligible=true};g.Build(Values(new[]{one}),new HashSet<Def>(ps));Check(Count(g.GetRecords(ps[0]),ps[0])==1,"one record");g.Clear();g.Build(Values(Array.Empty<BeingData>()),new HashSet<Def>(ps));Check(Count(g.GetRecords(ps[0]),ps[0])==0,"last record removed");
  var callbackRecords=new[]{new BeingData{Id=1,Species=new Species{Def=ps[0]},Eligible=true},new BeingData{Id=2,Species=new Species{Def=ps[1]},Eligible=false}};
  g.Build(Values(callbackRecords),new HashSet<Def>(ps));Count(g.GetRecords(ps[0]),ps[0]);callbackRecords[1].Eligible=true;Check(Count(g.GetRecords(ps[1]),ps[1])==Count(callbackRecords,ps[1]),"product-time eligibility mutation");
  callbackRecords[0].Species.Def=ps[1];Check(Count(g.GetRecords(ps[1]),ps[1])!=Count(callbackRecords,ps[1]),"species arrival adversary exposes documented boundary");g.Clear();
  Console.WriteLine($"PASS {checks} grouping assertions; membership-stable eligibility mutation parity; species-arrival boundary detected (not a parity pass).");
 }
}
