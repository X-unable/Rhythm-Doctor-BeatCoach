using System;
using UnityEngine;

public static partial class Coach {
 static bool therapy;
 static Beat stretch;
 static double nextLift;
 static bool IsLifting(){return stretch!=null&&stretch.playerDriven7thBeatHitTime>0;}
 static bool StretchDone(LevelBase l){return l.i2>0 && l.i1>=l.i2;}
 static bool StretchDialogue(scnGame g){
  return g.ink!=null&&g.ink.activeDialoguePresent&&g.ink.isPlaying;
 }
 static void ScanStretch(scnGame g){
  var old=stretch;
  stretch=null;
  foreach(var b in g.beats){
   if(b==null||b.dead||b.row==null||b.row.dead||b.bomb||b.unhittable||
      !b.playerDrives7thBeat||!b.isHeldClap||b.player!=RDPlayer.P1)continue;
   if(b.playerDriven7thBeatHitTime>0){stretch=b;break;}
   if(stretch==null||b.inputTime>stretch.inputTime)stretch=b;
  }
  if(stretch!=old&&stretch!=null&&!IsLifting()){
   double rest=Math.Min(.46,Math.Max(.18,scrConductor.instance.crotchet*.85));
   nextLift=Math.Max(now+rest,stretch.inputTime+.04);
  }
 }
 static void PlayStretch(scnGame g){
  if(stretch==null||StretchDialogue(g)||StretchDone(g.currentLevel)){
   one.Release();return;
  }
  if(stretch.playerDriven7thBeatHitTime>0){
   if(one.held)one.until=stretch.releaseTime;
   return;
  }
  // The chart creates a new hold after each release. Give the hand time to rise.
  if(!one.held&&now>=nextLift&&now>stretch.inputTime)
   one.Press(now+stretch.releaseTimeSansCalibration-stretch.inputTimeSansCalibration,true);
 }
 static void DrawStretch(scnGame g,Color mint,Color gold,Color white){
  var level=g.currentLevel;
  if(level==null)return;
  bool waiting=StretchDialogue(g);
  bool done=StretchDone(level);
  bool holding=IsLifting();
  double length=stretch==null?0:stretch.releaseTimeSansCalibration-stretch.inputTimeSansCalibration;
  double left=holding?stretch.releaseTime-now:length;
  string action=waiting?"DIALOGUE":done?"REST":stretch==null?"WAIT":
    holding?(left<=0?"RELEASE NOW":"UP IN "+Math.Round(left*1000)+" ms"):
    (level.b2?"HOLD   3 BEATS":"HOLD   1 BEAT");
  Text(446,1,288,action,holding?gold:mint);
  if(level.i2>0&&!waiting)Text(14,41,118,Math.Min(level.i1,level.i2)+" / "+level.i2,white,true);
  if(waiting||stretch==null||done){
   Text(146,41,570,waiting?"DIALOGUE":done?"REST   -   NEXT SET":"GET READY",white,true);
   return;
  }
  float fraction=holding&&length>0?Mathf.Clamp01((float)(1-left/length)):0;
  Box(147,49,480,9,new Color(.22f,.30f,.39f));
  if(fraction>0)Box(147,49,480*fraction,9,gold);
  if(level.b2)for(int i=1;i<3;i++)Box(146+i*160,43,2,21,white);
  Box(626,36,3,35,mint);
  Box(145+480*fraction,38,5,31,gold);
  if(!holding)Text(159,24,440,now>=stretch.inputTime?"HOLD WHEN READY":"GET READY",mint,true);
  Text(637,41,92,"UP",mint,true);
 }
}
