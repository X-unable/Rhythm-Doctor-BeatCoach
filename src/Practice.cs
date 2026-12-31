using System;
using UnityEngine;
using RDLevelEditor;
public static partial class Coach {
 const int Back=11,Forward=12;
 static int step=2;
 static int SeekTarget(int spot,int direction,int distance,int first,int last){
  return Mathf.Clamp(spot+direction*distance,first,last);
 }
 static void SeekRelative(scnGame g,int direction){
  Bounds(g);
  if(estimated && !loop && direction>0 && bar+step>=limit){
   span=limit=Math.Max(limit,Math.Min(4097,bar+step+1));
  }
  int first=loop?a:1,last=loop?b-1:limit-1;
  int dest=SeekTarget(bar,direction,step,first,last);
  if(dest==bar || (direction>0 && dest<bar) || (direction<0 && dest>bar)){
   Tell(direction<0?"AT START":"AT END");return;
  }
  Tell((direction<0?"REWIND":"FORWARD")+"   "+bar+"  >  "+dest);
  LiveSeek(g,scrConductor.instance,dest);
 }
 static int span=33; static bool estimated;
 static bool autoUsed,toolsUsed;
 static bool panel,loop,practice,leaving,autoPause;
 static int a=1,b=5,limit=1,pending,cmd;
 static float deadline,ready,transition;
 static string key;
 static string LevelKey(){return scnGame.levelToLoadSource==LevelSource.ExternalPath?scnGame.currentLevelPath:scnGame.internalIdentifier;}
 static void Tell(string s){status=s;until=Time.realtimeSinceStartup+2.5f;}
 static void Enter(scnGame g){
  if(ReferenceEquals(scene,g))return;
  RestoreMenu();
  ResetClock();ResetButtons();toolsUsed=autoUsed=moved=false;lastAnchor=0;anchors.Clear();
  scene=g;notes.Clear();screen.Clear();bar=0;ready=0;limit=1;leaving=practice=panel=autoPause=false;cmd=0;
  if(pending==0||key!=LevelKey()||Time.realtimeSinceStartup>deadline){
   pending=0;loop=false;a=1;b=5;span=33;
  }
 }
 static bool Allowed(scnGame g){return g.currentLevel!=null && !IsTutorial(g) && !g.editorMode && g.levelIsRestartable && !g.currentLevel.cutsceneLevel;}
 static void Bounds(scnGame g){
  int last=1,end=int.MaxValue;
  if(g.currentLevel.levelEvents!=null)foreach(var ev in g.currentLevel.levelEvents){
   if(ev==null||!ev.active)continue;
   last=Math.Max(last,ev.bar);
   if(ev is LevelEvent_FinishLevel && ev.bar>1)end=Math.Min(end,ev.bar);
  }
  estimated=end==int.MaxValue;
  span=Math.Max(span,bar+2);
  limit=estimated?Math.Max(span,last+1):end;
  a=Mathf.Clamp(a,1,limit-1);b=Mathf.Clamp(b,a+1,limit);
 }
 public static void OnStart(scnGame g){
  try{
   Enter(g);
   if(pending==0||!Allowed(g))return;
   Bounds(g);
   int dest=Mathf.Clamp(pending,1,limit-1);pending=0;
   practice=true;
   g.barToScrubTo=dest;
   var c=scrConductor.instance;
   c.isScrubbing=dest>1 && dest>c.barNumber;
   if(c.isScrubbing && g.windowChoreographer!=null)g.windowChoreographer.HideWindows();
   Tell("SEEK   >   BAR "+dest);
   Debug.Log("[BeatCoach] seek "+dest+" / "+limit);
  }catch(Exception e){pending=0;loop=false;Error(e);}
 }
 static void Jump(scnGame g,int dest){
  if(leaving||!Allowed(g)||g.failedLevel)return;
  RestoreMenu();if(g.paused)g.TogglePauseGame();
  if(g.paused){Tell("RESUME FIRST");return;}
  key=LevelKey();pending=dest;deadline=Time.realtimeSinceStartup+45;
  leaving=true;transition=Time.realtimeSinceStartup;panel=autoPause=false;
  g.Restart(false);
 }
 static bool Assisted {get{return toolsUsed||autoUsed||moved||practice;}}
 static bool SkipScore {get{return scoreMode==ScoreMode.Practice || (scoreMode==ScoreMode.Automatic && Assisted);}}
 static bool PracticeOnly(scnGame g){
  return SkipScore && g.currentLevel!=null &&
   !g.editorMode && !IsTutorial(g) && (therapy||!g.currentLevel.cutsceneLevel);
 }
 // Some fail sequences write the current rank before opening the rank screen.
 public static bool ProtectRank(string id){
  return scene!=null && scene==scnGame.instance && id==scene.levelIdentifier && PracticeOnly(scene);
 }
 public static bool PracticeEnd(){
  try{
   if(scene==null||scene!=scnGame.instance)return false;
   if(leaving)return true;
   if(loop&&practice){Jump(scene,a);return true;}
   if(!PracticeOnly(scene))return false;
   leaving=true;transition=Time.realtimeSinceStartup;
   scnBase.GoToLevelSelect();
   return true;
  }catch(Exception e){Error(e);return SkipScore;}
 }
 public static bool RetryLoop(){return loop && practice && PracticeEnd();}
 public static bool SkipTry(){return leaving&&scene!=null&&scene==scnGame.instance;}
 static void UpdatePractice(scnGame g,scrConductor c){
  float time=Time.realtimeSinceStartup;
  if(leaving){
   if(time-transition>8){leaving=loop=false;pending=0;Tell("RETRY MANUALLY");}
   return;
  }
  if(!g.levelFinishedLoading||g.currentLevel==null)return;
  if(tutorial){cmd=0;ready=0;return;}
  if(g.started && visible && !g.paused && !g.failedLevel && g.gameState!=GameState.RankShown)toolsUsed=true;
  if(ready==0){ready=time;if(Allowed(g))Bounds(g);}
  if(pending!=0){
   if(time>deadline||!Allowed(g)){pending=0;loop=false;return;}
   if(!g.startTheGameCalled && time-ready>.35f && !g.paused)g.StartCoroutine(g.StartTheGame(scnGame.levelSpeed,""));
   return;
  }
  int action=cmd;cmd=0;
  if(panel||action==8)muteThrough=Time.frameCount+1;
  if(!Allowed(g)||g.failedLevel||g.gameState==GameState.RankShown){
   if(action!=0)Tell("TIMELINE UNAVAILABLE HERE");return;
  }
  if(c.isScrubbing)return;
  if(!g.started){if(action!=0)Tell("START PLAYING FIRST");return;}
  if(lastAnchor!=bar)Capture(c);
  if(action==Back||action==Forward){SeekRelative(g,action==Back?-1:1);return;}
  if(action==8){
   panel=!panel;
   if(panel){
    toolsUsed=true;
    Bounds(g);
    if(!g.paused&&!scnGame.pauseBlocked){g.TogglePauseGame();autoPause=g.paused;}
   }else if(autoPause&&g.paused){RestoreMenu();g.TogglePauseGame();autoPause=false;}
  }
  if(panel&&g.paused)BlockMenu(g);
  if(!panel||!g.paused)RestoreMenu();
  if(panel&&!g.paused){panel=autoPause=false;Tell("PAUSE UNAVAILABLE HERE");}
  if(action==5){SetA(bar);Tell("A   BAR "+a);}
  if(action==6){SetB(bar+1);Tell("B   BAR "+b+"   (exclusive)");}
  if(action==7){
   loop=!loop;
   if(loop)Jump(g,a);else Tell("LOOP OFF");
  }
  if(action==4){loop=false;Jump(g,a);}
  if(action==3 && Assisted){
   RestoreMenu();if(g.paused)g.TogglePauseGame();
   if(!g.paused){loop=false;leaving=true;transition=time;g.Restart(false);}
  }
  if(loop&&practice&&!g.paused&&bar>=b&&!leaving)Jump(g,a);
 }
 static void SetA(int v){toolsUsed=true;a=Mathf.Clamp(v,1,limit-1);b=Math.Max(a+1,b);}
 static void SetB(int v){toolsUsed=true;b=Mathf.Clamp(v,a+1,limit);}
 static float X(int v){return 24+690f*(Mathf.Clamp(v,1,limit)-1)/Math.Max(1,limit-1);}
 static void Panel(Event e){
  if(!panel)return;
  var p=e.mousePosition;
  bool click=e.type==EventType.MouseDown;
  if(click&&estimated&&new Rect(590,122,145,28).Contains(p)){span=limit=Math.Min(4096,limit+32);e.Use();click=false;}
  if(click&&new Rect(11,152,718,45).Contains(p)){
   int k=1+Mathf.RoundToInt((p.x-24)*(limit-1)/690f);
   if(e.button==1)SetB(k);else SetA(k);
   e.Use();
  }
  string[] names={"A -","A +","B -","B +",K(2)+" JUMP",K(5)+(loop?" STOP":" LOOP"),K(1)+" RESET"};
  for(int i=0;i<7;i++){
   Rect r=new Rect(14+i*102,204,96,32);
   if(e.type==EventType.MouseDown&&e.button==0&&r.Contains(p)){
    switch(i){case 0:SetA(a-1);break;case 1:SetA(a+1);break;case 2:SetB(b-1);break;case 3:SetB(b+1);break;case 4:cmd=4;break;case 5:cmd=7;break;case 6:cmd=3;break;}
    e.Use();
   }
  }
  if(e.type==EventType.MouseDown && e.button==0 && new Rect(14,275,712,33).Contains(p)){
   if(p.x<246)cmd=Back;
   else if(p.x>=494)cmd=Forward;
   else if(p.x>=254 && p.x<486){step=step==8?1:step*2;SavePrefs();}
   e.Use();
  }
  if(e.type!=EventType.Repaint)return;
  Color mint=new Color(.29f,1,.81f),gold=new Color(1,.77f,.34f),w=Color.white;
  Box(0,118,740,201,new Color(.025f,.05f,.1f,BackAlpha(.98f)));
  Text(14,123,estimated?580:710,"BAR "+bar+"/"+limit+"    LEFT: A "+a+"    RIGHT: B "+b+"    PLAY "+a+"-"+(b-1)+"    "+K(0)+" CLOSE",w);
  if(estimated)Text(602,123,135,"+32 BARS",gold);
  Box(24,169,690,6,Color.gray);Box(X(a),167,X(b)-X(a),10,mint);
  Box(X(a)-2,157,4,29,mint);Box(X(b)-2,157,4,29,gold);Box(X(bar)-1,153,2,39,w);
  for(int i=0;i<7;i++){Box(14+i*102,204,96,32,new Color(.12f,.21f,.31f,BackAlpha(1f)));Text(14+i*102,208,96,names[i],i==5?mint:w,true);}
  for(int i=0;i<3;i++)Box(14+i*240,275,232,33,new Color(.12f,.21f,.31f,BackAlpha(1f)));
  Text(14,279,232,"<<  "+K(8)+"  REWIND",mint,true);
  Text(254,279,232,"STEP  "+step+(step==1?" BAR":" BARS")+"  [ + ]",gold,true);
  Text(494,279,232,K(9)+"  FORWARD  >>",mint,true);
  Text(14,242,719,K(3)+"  A = NOW      "+K(4)+"  B = NEXT      INPUT "+Math.Round(scrConductor.calibration_i*1000)+" ms     VISUAL "+Math.Round(scrConductor.calibration_v*1000)+" ms",gold);
 }
}
