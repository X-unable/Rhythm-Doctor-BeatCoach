using System;
using UnityEngine;
public static partial class Coach {
 // Feed the same frame of input to gameplay, scripted conditions and RDArm.
 class ButtonState {
  public bool down,up,held;
  public double until;
  public bool longNote;
  public void Begin(){down=up=false;}
  public void Press(double end,bool hold=false){
   if(!held)down=true;
   if(hold||!longNote)until=Math.Max(hold&&!longNote?0:until,end);
   held=true;longNote|=hold;
  }
  public void Release(){
   up=held;held=longNote=false;until=0;
  }
 }
 static ButtonState one=new ButtonState(),two=new ButtonState();
 static int inputFrame=-1;
 static void ResetButtons(){
  autoActive=false;inputFrame=-1;
  one=new ButtonState();two=new ButtonState();
 }
 static void UpdateAuto(scnGame g,scrConductor c){
  inputFrame=Time.frameCount;
  one.Begin();two.Begin();
  if(leaving||panel||!g.started||!g.levelFinishedLoading||g.currentLevel==null||g.editorMode||
     (!therapy&&g.currentLevel.cutsceneLevel)||g.failedLevel||g.gameState!=GameState.Handmode||c.isScrubbing){
   ResetButtons();return;
  }
  if(!autoPlay){one.Release();two.Release();return;}
  autoActive=true;
  if(therapy)PlayStretch(g);
  else if(beans){
   foreach(var j in jumps){
    if(j.triggered||now<j.t||now-j.t>.1)continue;
    j.triggered=true;one.Press(now+.075);
   }
  }else{
   foreach(var b in g.beats){
    if(b==null||b.dead||b.row==null||b.row.dead||b.bomb||b.unhittable)continue;
    var player=b.player;
    if(player!=RDPlayer.P1&&player!=RDPlayer.P2&&player!=RDPlayer.BOTH)continue;
    double t=b.inputTime;
    var button=player==RDPlayer.P2?two:one;
    if(t>now||now-t>.09)continue;
    Note n;
    if(!notes.TryGetValue(b,out n))continue;
    if(n.triggered)continue;
    if(button.held&&!button.longNote&&!button.down){button.Release();continue;}
    if(button.up)continue;
    n.triggered=true;
    bool hold=b.isHeldClap&&b.releaseTime>t;
    button.Press(hold?b.releaseTime:now+.065,hold);
   }
  }
  if(one.held&&!one.down&&now>=one.until)one.Release();
  if(two.held&&!two.down&&now>=two.until)two.Release();
 }
 public static void PlayerInput(){
  if(inputFrame!=Time.frameCount||scene==null||scene!=scnGame.instance||scene.paused||listening!=null)return;
  if(!autoActive&&!one.up&&!two.up)return;
  // Remember delivered inputs even if autoplay is switched off before grading.
  if((one.held||two.held||one.up||two.up)&&!IsTutorial(scene))autoUsed=true;
  // A stale hold on the same row can emit a late release while the next rep is held.
  if(therapy&&autoActive&&one.held&&!StretchDialogue(scene)){
   RDInput.p1Release=RDInput.p2Release=RDInput.anyPlayerRelease=false;
  }
  RDInput.p1Press|=one.down;RDInput.p1IsPressed|=one.held;RDInput.p1Release|=one.up;
  RDInput.p2Press|=two.down;RDInput.p2IsPressed|=two.held;RDInput.p2Release|=two.up;
  RDInput.anyPlayerPress|=one.down||two.down;
  RDInput.anyPlayerIsPressed|=one.held||two.held;
  RDInput.anyPlayerRelease|=one.up||two.up;
 }
}
