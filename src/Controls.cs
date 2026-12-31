using UnityEngine;
public static partial class Coach {
 static int muteThrough=-1;
 static CanvasGroup blocked;
 static bool oldRay,oldInteractive;
 static void BlockMenu(scnGame g){
  if(g.pauseMenu==null || g.pauseMenu.canvasGroup==null)return;
  var group=g.pauseMenu.canvasGroup;
  if(blocked!=group){
   RestoreMenu();blocked=group;oldRay=group.blocksRaycasts;oldInteractive=group.interactable;
  }
  group.blocksRaycasts=false;group.interactable=false;
 }
 static void RestoreMenu(){
  if(blocked!=null){blocked.blocksRaycasts=oldRay;blocked.interactable=oldInteractive;}
  blocked=null;
 }
 static void PollKeys(){
  if(!Application.isFocused||listening!=null||Time.frameCount<=quietFrame||(!panel&&scene.paused))return;
  if(Input.GetKeyDown(binds[14])){
   autoPlay=!autoPlay;SavePrefs();Tell(autoPlay?"AUTO ON":"AUTO OFF");
   return;
  }
  for(int i=0;i<commands.Length;i++){
   if(!Input.GetKeyDown(binds[i]))continue;
   if(i==6){visible=!visible;SavePrefs();}
   else if(i==7){bottom=!bottom;SavePrefs();}
   else cmd=commands[i];
   break;
  }
  if(!panel)return;
  if(Input.GetKeyDown(binds[10]))SetA(a-1);
  if(Input.GetKeyDown(binds[11]))SetA(a+1);
  if(Input.GetKeyDown(binds[12]))SetB(b-1);
  if(Input.GetKeyDown(binds[13]))SetB(b+1);
 }
 public static void FilterInput(){
  if(!CaptureKey()){
   if(scene==null||scene!=scnGame.instance)return;
   if(!panel&&Time.frameCount>muteThrough){
    if(!scene.started||!Allowed(scene)||scene.gameState==GameState.RankShown||scene.failedLevel||scene.paused)return;
    bool used=Input.GetKey(binds[14])||Input.GetKeyUp(binds[14]);
    for(int i=0;i<commands.Length;i++)if(Input.GetKeyDown(binds[i])||Input.GetKeyUp(binds[i])||Input.GetKey(binds[i])){used=true;break;}
    if(!used)return;
   }
  }
  RDInput.restartPressed=RDInput.skipPressed=RDInput.quitPressed=false;
  RDInput.cancelPress=RDInput.cancelIsPressed=RDInput.cancelRelease=false;
  RDInput.leftPress=RDInput.rightPress=RDInput.downPress=RDInput.upPress=false;
  RDInput.p1Press=RDInput.p2Press=RDInput.anyPlayerPress=false;
  RDInput.p1Release=RDInput.p2Release=RDInput.anyPlayerRelease=false;
  RDInput.p1IsPressed=RDInput.p2IsPressed=RDInput.anyPlayerIsPressed=false;
  RDInput.selectPress=RDInput.selectIsPressed=RDInput.selectRelease=false;
 }
}
