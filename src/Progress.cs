using System;
using UnityEngine;
using RDLevelEditor;
public static partial class Coach {
 static bool tutorial;
 static LevelBase clockLevel;
 static bool IsTutorial(scnGame g){
  return g.currentLevel!=null && (g.currentLevel.levelType==LevelType.Tutorial ||
   (scnGame.levelToLoadSource==LevelSource.InternalPath && g.levelIdentifier!=null &&
    g.levelIdentifier.EndsWith("Tutorial",StringComparison.OrdinalIgnoreCase)));
 }
 static void SyncClockLevel(scnGame g){
  bool teaching=IsTutorial(g);
  if(ReferenceEquals(clockLevel,g.currentLevel)&&teaching==tutorial)return;
  ResetClock();
  clockLevel=g.currentLevel;
  therapy=g.currentLevel is Level_AthleteTherapy||(scnGame.levelToLoadSource==LevelSource.InternalPath&&g.levelIdentifier=="AthleteTherapy");
  beans=scnGame.levelToLoadSource==LevelSource.InternalPath&&g.levelIdentifier=="BeansHopper";
  tutorial=teaching;
  notes.Clear();screen.Clear();
 }
 static double[] starts;
 static double elapsed,total;
 static double lastJumpClock=-1;
 static int jumpScore;
 static bool built,clipTime;
 static int finishBar;
 static bool dialogueHold;
 static AudioClip dialogueClip;
 static void ClearDialogueHold(){
  dialogueHold=false;dialogueClip=null;
 }
 static void SetClockPosition(double pos,AudioClip clip){
  // A repeated bar can still be behind the frozen position on the first frame after confirmation.
  if(dialogueHold&&clip==dialogueClip&&pos<elapsed)return;
  ClearDialogueHold();
  elapsed=Math.Max(0,Math.Min(total,pos));
 }
 static void ResetClock(){
  therapy=false;stretch=null;nextLift=0;
  ClearDialogueHold();lastJumpClock=-1;jumpScore=0;jumps.Clear();jumpBar=0;jumpStart=0;beans=false;
  clockLevel=null;tutorial=false;starts=null;elapsed=total=0;built=clipTime=false;finishBar=0;
 }
 static void BuildClock(LevelBase level){
  built=true;
  LevelEvent_FinishLevel finish=null;
  if(level.levelEvents!=null)foreach(var ev in level.levelEvents){
   var f=ev as LevelEvent_FinishLevel;
   if(f==null||!f.active||f.bar<1||(!string.IsNullOrEmpty(f.tag)&&!f.tagRunNormally))continue;
   if(finish==null||f.bar<finish.bar||(f.bar==finish.bar&&f.beat<finish.beat))finish=f;
  }
  var changes=level.bpmChanges;
  var meters=level.crotchetsInEachBar;
  if(finish==null||finish.bar>100000||changes==null||changes.Count==0||meters==null||meters.Length==0)return;
  // Work on a local timeline, leaving the game's event lists untouched.
  var tempo=changes.ToArray();
  // A stable sort preserves the priority of simultaneous song and tempo events.
  for(int i=1;i<tempo.Length;i++){
   var e=tempo[i];int j=i;
   while(j>0 && (tempo[j-1].bar>e.bar || (tempo[j-1].bar==e.bar && tempo[j-1].beat>e.beat))){tempo[j]=tempo[j-1];j--;}
   tempo[j]=e;
  }
  var times=new double[finish.bar+2];
  double t=0,bpm=LevelBase.DefaultBPM;
  int index=0;
  for(int n=1;n<=finish.bar;n++){
   times[n]=t;
   int count=meters[Math.Min(n,meters.Length-1)];
   if(count<1)count=LevelBase.DefaultCrotchetsPerBar;
   double end=n==finish.bar?Math.Max(0,finish.beat-1):count;
   double beat=0;
   while(index<tempo.Length && tempo[index].bar<=n){
    var change=tempo[index++];
    double at=change.bar==n?Math.Min(end,Math.Max(beat,change.beat-1)):0;
    t+=(at-beat)*60/bpm;
    beat=at;
    if(change.bpm>0)bpm=change.bpm;
   }
   t+=(end-beat)*60/bpm;
  }
  if(t<=0||double.IsInfinity(t)||double.IsNaN(t))return;
  times[finish.bar+1]=t;
  starts=times;finishBar=finish.bar;total=t;
 }
 static void UpdateClock(scnGame g,scrConductor c){
  if(tutorial||!g.levelFinishedLoading||g.currentLevel==null)return;
  var ink=g.ink;
  bool waiting=ink!=null&&ink.activeDialoguePresent&&ink.isPlaying;
  if(beans){
   // The bonus chart repeats and shuffles bars until a miss or score 250.
   jumpScore=Math.Max(0,g.currentLevel.i1);
   if(waiting||g.paused||leaving||!g.started||c.isScrubbing||bar<3||bar>=45){
    lastJumpClock=-1;return;
   }
   if(lastJumpClock>=0)elapsed+=Math.Max(0,c.audioPos-lastJumpClock);
   lastJumpClock=c.audioPos;
   return;
  }
  if(!built)BuildClock(g.currentLevel);
  if(g.paused||leaving)return;
  if(c.isScrubbing||!g.startTheGameCalled||g.gameState==GameState.RankShown)ClearDialogueHold();
  else if(waiting){
   if(!dialogueHold)dialogueClip=starts==null&&c.currentSong!=null?c.currentSong.clip:null;
   dialogueHold=true;
   return;
  }
  if(practice && starts!=null && (c.isScrubbing || (c.barNumber+1==g.barToScrubTo && c.currentSong!=null && !c.currentSong.isPlaying))){
   elapsed=Math.Max(0,starts[Mathf.Clamp(g.barToScrubTo,1,finishBar)]-scrConductor.latency);return;
  }
  if(c.isScrubbing)return;
  if(starts!=null){
   if(c.barNumber<=0||!g.startTheGameCalled){elapsed=0;return;}
   if(c.barNumber>finishBar||g.gameState==GameState.RankShown){elapsed=total;return;}
   // startOfNextBar is the scheduled downbeat of the currently prepared bar.
   // During the lead-in the delta is negative and counts the end of the previous bar.
   double speed=c.crotchet>0?c.unscaledCrotchet/c.crotchet:1;
   double pos=starts[c.barNumber]+(c.audioPos-c.startOfNextBar)*speed;
   // A prolonged bar may continue looping while the next dialogue loads.
   if(c.playStyle==PlayStyle.Prolong&&pos<elapsed)dialogueHold=true;
   if(!double.IsInfinity(pos)&&!double.IsNaN(pos))SetClockPosition(pos,null);
  }else if(c.currentSong!=null && c.currentSong.clip!=null && c.currentSong.clip.length>0){
   clipTime=true;total=c.currentSong.clip.length;
   SetClockPosition(c.currentSong.time,c.currentSong.clip);
  }
 }
 static string Stamp(int seconds){
  return (seconds/60).ToString("00")+":"+(seconds%60).ToString("00");
 }
 static void DrawClock(Color mint,Color gold){
  float ratio=total>0?Mathf.Clamp01((float)(elapsed/total)):0;
  int duration=(int)Math.Round(total);
  int pos=ratio>=.99999f?duration:(int)elapsed;
  string label=total>0?Stamp(pos)+" / "+Stamp(duration):"--:-- / --:--";
  if(beans){
   ratio=Mathf.Clamp01(jumpScore/250f);
   label="RUN  "+Stamp((int)elapsed);
  }
  Text(14,85,145,label,Color.white);
  float x=157,width=492;
  Box(x,94,width,6,new Color(.23f,.30f,.39f));
  if(ratio>0)Box(x,94,width*ratio,6,mint);
  if(starts!=null && (loop||panel)){
   float left=x+width*(float)(starts[Math.Min(a,finishBar+1)]/total);
   float right=x+width*(float)(starts[Math.Min(b,finishBar+1)]/total);
   Box(left,103,Mathf.Max(1,right-left),2,gold);
   Box(left-1,90,2,15,gold);Box(right-1,90,2,15,gold);
  }
  if(total>0)Box(x+width*ratio-2,91,4,12,Color.white);
  if(beans){Text(654,85,83,jumpScore+"/250",gold,true);return;}
  string percent=total>0?Math.Floor(ratio*100)+"%":"--";
  if(!clipTime||total<=0){Text(662,85,75,percent,mint);return;}
  if(!pixel&&backupStyle.font!=null&&backupStyle.font.HasCharacter('≈')){
   Text(656,85,81,"≈"+percent,gold);return;
  }
  // The pixel atlas only covers ASCII. Draw two stepped waves for ≈.
  for(int y=93;y<=99;y+=6){
   Box(656,y+2,2,2,gold);Box(658,y,4,2,gold);
   Box(662,y+2,4,2,gold);Box(666,y,2,2,gold);
  }
  Text(671,85,66,percent,gold);
 }
}
