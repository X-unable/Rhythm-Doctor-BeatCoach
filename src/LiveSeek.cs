using System;
using UnityEngine;
using System.Collections.Generic;
public static partial class Coach {
 struct Anchor {
  public AudioClip clip;
  public double offset;
  public float bpm;
  public int meter;
 }
 static readonly Dictionary<int,Anchor> anchors=new Dictionary<int,Anchor>();
 static double partialBar;
 public static double Remaining(double beatDuration){return partialBar>0?Math.Max(0,beatDuration-partialBar):beatDuration;}
 public static bool StaleText(RDLevelEditor.LevelEvent_FloatingText ev){
  if(!moved || scene==null || scene!=scnGame.instance || ev.currentIds==null)return false;
  var map=scrVfxControl.instance.allVfxLyrics;
  if(!map.ContainsKey(ev.id))return false;
  foreach(int id in ev.currentIds){
   LyricsGame text;
   if(!map.TryGetValue(id,out text)||text==null)return true;
  }
  return false;
 }
 static bool moved,liveSeeking;
 public static bool SkipSeekDialogue(){return liveSeeking || (practice && scene!=null && scene==scnGame.instance && scrConductor.instance!=null && scrConductor.instance.isScrubbing);}
 static int lastAnchor;
 static double Offset(scrConductor c){
  return c.startOfLastPrebar-c.startOfSong+c.songHeaderLengthDSpeedAdjusted+c.songHeaderLengthPrebar;
 }
 static void Capture(scrConductor c){
  if(c.barNumber<1||c.currentSong==null||c.currentSong.clip==null)return;
  double off=Offset(c);
  if(double.IsNaN(off)||double.IsInfinity(off))return;
  anchors[c.barNumber]=new Anchor{clip=c.currentSong.clip,offset=off,bpm=c.bpm,meter=c.crotchetsPerBar};
  lastAnchor=c.barNumber;
 }
 static void LiveSeek(scnGame g,scrConductor c,int dest){
  if(g.gameState!=GameState.Handmode||c.playStyle!=0||c.barNumberToGo!=0||c.currentSong==null||c.currentSong.clip==null){
   Tell("WAIT FOR THE MUSIC");return;
  }
  int from=c.barNumber;
  bool reverse=dest<from;
  Anchor point=new Anchor();
  if(reverse){
   if(dest==1 && !anchors.ContainsKey(1) && from>2)dest=2;
   if(!anchors.TryGetValue(dest,out point)||point.clip!=c.currentSong.clip){
    Tell("NO MARK IN THIS SONG");return;
   }
   if(point.offset<0){
    if(dest+1>=from||!anchors.TryGetValue(dest+1,out point)||point.clip!=c.currentSong.clip||point.offset<0){Tell("AT SONG START");return;}
    dest++;
   }
  }
  if(g.paused){
   RestoreMenu();g.TogglePauseGame();
   if(g.paused){Tell("RESUME FIRST");return;}
  }
  panel=autoPause=false;
  ClearDialogueHold();notes.Clear();screen.Clear();moved=true;
  c.scrubDestination=dest;
  liveSeeking=true;c.isScrubbing=true;
  try{
   if(reverse){
    if(c.betweenPrebarAndBar){c.OnNewBar();c.betweenPrebarAndBar=false;}
    g.StopBeats(true,-1);

    // Rebuild long beats whose first pulse occurred several bars before the target.
    int lead=dest;
    for(int back=1;back<=8;back++){
     Anchor prev;
     if(!anchors.TryGetValue(dest-back,out prev)||prev.clip!=point.clip||prev.offset<0)break;
     lead=dest-back;point=prev;
    }
    g.timedActions.Clear();
    c.bpmChangesInBar.Clear();
    c.crotchetsPerBar=point.meter;
    c.SetBPM(point.bpm,false);
    c.barNumber=lead-1;c.barNumberToGo=0;
    double length=c.BeatToTime(c.crotchetsPerBar,false);
    c.startOfSong=c.startOfLastPrebar+length-point.offset+c.songHeaderLengthDSpeedAdjusted+c.songHeaderLengthPrebar;
   }
   for(int i=0;i<9 && c.barNumber<dest;i++){
    int old=c.barNumber;
    // The stock scrub assumes a complete bar remains. Account for mid-bar presses.
    partialBar=reverse?0:Math.Max(0,c.audioPos-c.startOfLastPrebar);
    // Keep long classic beats, even when the game would cull events more than three bars away.
    c.scrubDestination=Math.Min(dest,old+3);
    c.ScrubToNextBar(old+1==dest,false,true);
    partialBar=0;
    Capture(c);
    if(c.barNumber<=old||c.barNumberToGo!=0||c.playStyle!=0)break;
   }
   bar=c.barNumber;
   Tell((reverse?"REWIND":"FORWARD")+"   "+from+"  >  "+bar);
   Debug.Log("[BeatCoach] live "+from+" -> "+bar+" scene="+g.GetInstanceID()+" clock="+Offset(c));
  }finally{partialBar=0;liveSeeking=false;c.scrubDestination=dest;c.isScrubbing=false;}
 }
}
