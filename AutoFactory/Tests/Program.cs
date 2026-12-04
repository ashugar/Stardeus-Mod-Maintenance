using System;
using System.Collections.Generic;
using AutoFactory;
class Program {
 static int tests;
 static void Verify(float[] tops,float[] bottoms,float a,float b,string label){
  GoalViewportRange.Find(tops,bottoms,a,b,out int first,out int end);
  if(first<0||first>end||end>tops.Length)throw new Exception(label+" invalid range");
  for(int i=0;i<tops.Length;i++){
   bool expected=b>a && bottoms[i]>a && tops[i]<b;
   if(expected!=(i>=first&&i<end))throw new Exception(label+" row "+i+" expected "+expected+" got "+first+".."+end);
  }
  tests++;
 }
 static void Main(){
  Verify(Array.Empty<float>(),Array.Empty<float>(),0,600,"empty");
  var t=new float[]{0,55,110,250};var b=new float[]{48,103,158,298};
  foreach(var q in new (float,float,string)[]{(-100,-1,"above"),(300,900,"below"),(0,48,"first exact"),(48,55,"gap"),(48,56,"partial second"),(47,55,"partial first"),(103,110,"gap second"),(158,250,"header gap"),(157,251,"two partial around header"),(0,1000,"all"),(0,0,"zero viewport"),(100,99,"inverted viewport"),(250,298,"last exact"),(297,298,"last partial")})Verify(t,b,q.Item1,q.Item2,q.Item3);
  var random=new Random(458137);
  for(int sample=0;sample<500;sample++){
   int n=random.Next(0,1000);var tops=new float[n];var bottoms=new float[n];float y=0;
   for(int i=0;i<n;i++){y+=random.Next(0,5)==0?random.Next(20,100):7;tops[i]=y;bottoms[i]=y+48;y+=48;}
   for(int trial=0;trial<100;trial++){
    float a=(float)(random.NextDouble()*(y+1200)-600),height=(float)(random.NextDouble()*1200);Verify(tops,bottoms,a,a+height,"random mixed headers resize");
   }
  }
  // Large catalog: visible controls must stay bounded by viewport, even at bottom.
  int count=100000;var lt=new float[count];var lb=new float[count];for(int i=0;i<count;i++){lt[i]=i*55;lb[i]=lt[i]+48;}
  int max=0;for(int i=0;i<1000;i++){float a=i*(count*55f/999);Verify(lt,lb,a,a+620,"large catalog");GoalViewportRange.Find(lt,lb,a,a+620,out int first,out int end);max=Math.Max(max,end-first);if(end-first>13)throw new Exception("active range exceeded viewport bound");}
  Console.WriteLine("PASS "+tests+" viewport cases using actual production helper; independent linear intersection oracle. Max visible rows "+max+" for 100000 products and 620px viewport.");
  Console.WriteLine("Does not execute Unity layout, widgets, focus, game state, or FPS; those require runtime acceptance.");
 }
}
