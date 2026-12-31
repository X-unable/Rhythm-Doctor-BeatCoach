using System;
using UnityEngine;
public static partial class Coach {
 const string GuideKey="beatcoach_intro_seen";
 static scnLevelSelect guideMap;
 static int guideSlot=-1;
 static bool guideActive,guideDone;
 static float guideReady;
 static RDInkType oldInkType;
 static Coroutine guideRun;
 static string[] pages;
 static int guidePage;
 static int[] guideTopics;
 static float pageStart;
 static string lastLine;
 static void TrackPage(RDInk i){
  string text=i.dialogueTextLatinPixel.gameObject.activeSelf?i.dialogueTextLatinPixel.text:i.dialogueTextVector.text;
  if(string.IsNullOrEmpty(text)||text==lastLine)return;
  lastLine=text;
  string clean=text.Replace("<color=#0000>","").Replace("</color>","").Trim();
  if(clean.Length<4)return;
  for(int n=guidePage+1;n<pages.Length;n++){
   if(!pages[n].StartsWith(clean,StringComparison.Ordinal))continue;
   if(guideTopics[n]!=guideTopics[guidePage])pageStart=Time.unscaledTime;
   guidePage=n;break;
  }
 }
 static string GuideText(){
  LoadPrefs();
  // One source line per topic. Use | between dialogue screens within that topic.
  string[] topics=Chinese?new[]{
   "……喂？听得见吗，实习生？按一下空格回个信。",
   "很好，找不到我的分机号吧？这条线停用很久了。|不用管我是谁，在这个医院实习很难吧？|借你用我的「节拍助手」一会儿。",
   "你不知道什么是「节拍助手」？",
   "………………",
   "算了，没事，我从头教你。|看到最上面的黑框没有，这就是「节拍助手」。",
   "当你在治疗病人时，会看到下落的光点，|等光点碰到 NOW 那条白线，就是你按下空格的时机。",
   "如果遇到需要长按的情况。|HOLD 时按住，等 UP 再松手。旁边是还剩多少毫秒。",
   "不想看到助手？"+K(6)+" 能收起提示条，再按就回来。|不喜欢助手现在这个位置？"+K(7)+" 就能换位置。|下面那条线指着曲子的进度。",
   "漏了一拍？幸好，使用助手时能按 "+K(8)+" 倒回去听。|按 "+K(9)+" 就往前跳。",
   "总在同一段失手？|在那一端的开始按 "+K(3)+" 标 A，那段结尾按 "+K(4)+" 标 B。",
   "按 "+K(5)+"，这端就会反复播放。|再按一次，时间就往前走了。"+K(2)+" 能单独跳回 A。",
   "按 "+K(0)+" 打开练习面板，能微调范围和跳转步长。|用过助手后，按 "+K(1)+" 从头再来。",
   "如果你想要助手主动帮你。按 "+K(14)+" 开启全自动，看它按下、松开。|想要自己再上手再按一次就能关掉。",
   "……走廊里有脚步声。|记好，设置里的「节拍助手」能改键，也能选「成绩保存」。",
   "「正常结算」连全自动的成绩也会算进去。|只想练习、不想留下评级，就选「仅练习」。",
   "「自动判断」下，看提示或进度条、|打开面板、做标记、跳转或代按，都算用过助手。",
   "一旦出现 NO RANK，这局就不评级了。|想自己试试？先收起提示条、关掉全自动，再从头来。",
   "嘘……护士站来接线了。你就当从来没见过我。再见，实习生。"
  }:new[]{
   "...Hello? Can you hear me, intern? Tap Space if you can.",
   "Good. Can't find my extension? This line's been dead for years.| Never mind who I am. Rough shift, huh? Borrow my Beat Coach.",
   "You don't know what Beat Coach is?",
   "......",
   "Right. Let's start from the top.| See that black box up there? That's Beat Coach.",
   "While you're treating a patient, watch the moving dots.| Press Space just as a dot hits the white NOW line.",
   "See HOLD? Keep Space down until you see UP, then let go.| The number counts down in milliseconds.",
   "Want it out of sight? Press "+K(6)+" to hide it.| Press again to bring it back. "+K(7)+" moves it.| The bar below tracks the song.",
   "Missed a beat? Press "+K(8)+" to go back and listen again.| "+K(9)+" skips ahead.",
   "Same passage getting you every time?| Mark the start with "+K(3)+" for A, then the end with "+K(4)+" for B.",
   "Press "+K(5)+" to loop that passage.| Press again to let time move on. "+K(2)+" jumps back to A.",
   "Press "+K(0)+" to open the practice panel.| Fine-tune the loop and seek distance there.| After using the coach, press "+K(1)+" to start over.",
   "Need a hand? Press "+K(14)+" for Autoplay.| Watch it press and release. Press again to take over.",
   "...Footsteps in the hall. In Settings, look for Beat Coach.| You can change shortcuts there, and choose how to save scores.",
   "Normal counts your score even with Autoplay.| Just practicing? Pick Practice only to leave no rank behind.",
   "In Automatic, even hints or the progress bar count as help.| So do the panel, markers, jumps and Autoplay.",
   "NO RANK means this run won't be graded. Want to try it yourself?| Hide the overlay, turn off Autoplay and start over.",
   "Shh... The nurses' station is picking up.| You never saw me. Goodbye, intern."
  };
  // Use the built-in 50 x 60 dialogue layout and ticker. Its stock image stays disabled.
  string prefix=Chinese?"Ian/神秘人: ":"Ian/Stranger: ";
  var lines=new System.Collections.Generic.List<string>();
  var owners=new System.Collections.Generic.List<int>();
  for(int j=0;j<topics.Length;j++){
   foreach(string part in topics[j].Split('|')){
    string line=part.Trim().Replace("[","［").Replace("]","］");
    if(line.Length==0)continue;
    lines.Add(line);owners.Add(j);
   }
  }
  pages=lines.ToArray();guideTopics=owners.ToArray();
  return prefix+string.Join("\n"+prefix,pages);
 }
 public static bool GuideUpdate(scnLevelSelect map){
  try{
   int slot=Persistence.currentSlotIndex;
   if(slot<0||slot>=3)return false;
   if(!ReferenceEquals(map,guideMap)||guideSlot!=slot){
    DisconnectCaller();LoadPrefs();
    guideMap=map;guideSlot=slot;guideActive=guideDone=false;guideRun=null;
    guideReady=Time.unscaledTime+1f;
   }
   // Level select only. Leave modified Home combinations to the game.
   bool replay=!guideActive&&Application.isFocused&&listening==null&&Time.frameCount>quietFrame&&
    Input.GetKeyDown(KeyCode.Home)&&!Input.GetKey(KeyCode.LeftControl)&&!Input.GetKey(KeyCode.RightControl)&&
    !Input.GetKey(KeyCode.LeftShift)&&!Input.GetKey(KeyCode.RightShift)&&
    !Input.GetKey(KeyCode.LeftAlt)&&!Input.GetKey(KeyCode.RightAlt);
   if(guideDone){
    if(stranger!=null&&(map.rdInk==null||map.rdInk.isPlaying||!map.rdInk.dialogue_panelUI.gameObject.activeInHierarchy))DisconnectCaller();
    if(!replay)return false;
   }
   RDInk ink=map.rdInk;
   if(ink==null)return false;
   if(guideActive){
    bool skip=Input.GetKeyDown(KeyCode.Escape)||RDInput.cancelPress;
    if(ink.isPlaying&&ReferenceEquals(ink.currentCoroutine,guideRun)){
     if(!skip){AnimateCaller();TrackPage(ink);return true;}
     ink.Stop(false);
    }
    guideActive=false;guideDone=true;guideRun=null;
    if(!ink.isPlaying){
     ink.SetType(oldInkType);
     if(!skip && guidePage<pages.Length-1)return true;
     var save=Persistence.currentSlot;
     if(!save.GetBool(GuideKey,false)){save.Set(GuideKey,true);save.Save();}
    }
    return true;
   }
   if(map.controlsAreLocked||map.enterIsLocked||map.dialogueIsRunning||ink.isPlaying||ink.visible||
      (map.pauseMenu!=null&&map.pauseMenu.showing)||(!replay&&RDInput.anyPlayerPress)||RDInput.cancelPress){
    guideReady=Time.unscaledTime+.35f;return false;
   }
   if(Time.timeSinceLevelLoad<1.5f||Time.unscaledTime<guideReady)return false;
   if(!replay&&Persistence.currentSlot.GetBool(GuideKey,false)){guideDone=true;return false;}
   guideDone=false;guidePage=0;lastLine=null;pageStart=Time.unscaledTime;
   oldInkType=ink.type;
   if(stranger!=null)DisconnectCaller();
   ConnectCaller(ink);
   ink.SetType(RDInkType.Active);
   ink.RunFromText(GuideText(),RDInk.PanelSide.Bottom,RDInk.PortraitSide.Left,false);
   guideRun=ink.currentCoroutine;guideActive=true;
   return true;
  }catch(Exception e){
   if(guideActive&&map.rdInk!=null&&ReferenceEquals(guideRun,map.rdInk.currentCoroutine)){
    map.rdInk.Stop(false);map.rdInk.SetType(oldInkType);
   }
   DisconnectCaller();
   guideDone=true;guideActive=false;Debug.LogWarning("[BeatCoach] Intro: "+e);return false;
  }
 }
}

public static partial class Coach {
 public static void DrawPreview(){
  if(!guideActive||guideMap==null||Event.current.type!=EventType.Repaint)return;
  // Continuations share their original demonstration and animation clock.
  int demo=guideTopics[guidePage]-4;
  if(demo<0||demo>8)return;
  var tint=GUI.color;var matrix=GUI.matrix;int depth=GUI.depth;
  try{
   PrepareType();
   float s=Mathf.Min(Screen.width/850f,Screen.height/540f);
   if(s<=0)return;
   GUI.depth=-9999;
   GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-740*s)*.5f,Screen.height*.1f,0),Quaternion.identity,new Vector3(s,s,1));
   var mint=new Color(.29f,1,.81f);var gold=new Color(1,.77f,.34f);var w=Color.white;
   float t=Time.unscaledTime-pageStart;
   Box(0,0,740,116,new Color(.025f,.05f,.10f,.96f));
   if(demo>=4&&demo<=7){
    bool seek=demo==4;
    float cursor=seek?Mathf.PingPong(t*.38f,.5f)+.25f:.25f+Mathf.Repeat(t/3,1)*.5f;
    Text(16,6,700,seek?"DEMO     << "+K(8)+"    BAR "+(1+(int)(cursor*16))+"    "+K(9)+" >>":"DEMO     "+K(3)+"  A     /     "+K(4)+"  B        "+K(5)+"  LOOP",mint);
    Box(26,51,688,6,Color.gray);
    for(int i=0;i<=16;i++)Box(26+43*i,45,1,18,w);
    if(!seek){
     Box(198,49,344,10,mint);Box(196,37,4,34,mint);Box(540,37,4,34,gold);
     Text(164,75,70,"A",mint,true);Text(508,75,70,"B",gold,true);
    }
    Box(26+688*cursor,35,4,38,w);
    Text(252,76,238,seek?"REWIND / FORWARD":demo==7?K(0)+" PANEL    "+K(1)+" RESET":"BAR 5 - 12",w,true);
    return;
   }
   bool hold=demo==2;
   float phase=Mathf.Repeat(t,hold?3.4f:2f);
   float hit=(hold?1.25f:1.6f)-phase;
   float release=hit+(hold?1.45f:0);
   bool down=hit<=0&&release>=-.15f;
   float wait=Mathf.Max(0,hold&&hit<=0?release:hit);
   Text(14,3,400,demo==8?"DEMO    AUTO    "+K(14):"DEMO    P1    BAR 8",w);
   Text(444,3,285,(hold?(hit<=0?"UP":"HOLD"):"TAP")+"    "+Mathf.RoundToInt(wait*1000)+" ms",hold?gold:mint);
   Box(14,53,710,2,Color.gray);
   for(int i=1;i<=5;i++)Box(90+i*125,37,1,33,Color.gray);
   Box(89,28,down?6:3,54,down?gold:w);Text(17,29,65,"NOW",down?gold:w);
   float x=90+hit*250,y=90+release*250;
   if(hold&&y>=90){Box(Mathf.Max(90,x),49,y-Mathf.Max(90,x),10,gold);Box(y-2,39,4,30,gold);}
   if(x>=84)Box(x-4,38,8,32,hold?gold:mint);
   if(down)Text(110,55,220,hold?"HOLD":"TAP",gold);
   Box(16,95,485,5,Color.gray);Box(16,95,194,5,mint);
   Text(517,85,212,"00:32 / 01:20   40%",w);
  }catch(Exception ex){Error(ex);}finally{GUI.color=tint;GUI.matrix=matrix;GUI.depth=depth;}
 }
}
