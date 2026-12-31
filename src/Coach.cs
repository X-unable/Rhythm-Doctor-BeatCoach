using System;

using System.Collections.Generic;
using UnityEngine;
public static partial class Coach {
 class Note { public bool triggered,p2; public double t,end; public int row; }
 static Dictionary<Beat,Note> notes=new Dictionary<Beat,Note>();
 static List<Beat> expired=new List<Beat>();
 static List<Note> screen=new List<Note>();
 static scnGame scene;
 static int bar;

 static double now;
 static bool visible=true, bottom=false, warned;
 static float until;
 static string status="";

 static void Error(Exception e){if(!warned){Debug.LogException(e);warned=true;} status="ERROR - check Player.log";until=Time.realtimeSinceStartup+4;}
 public static void Tick(scnGame game){
  try{
   LoadPrefs();Enter(game);
   SyncClockLevel(game);
   PollKeys();
   var c=scrConductor.instance;
   if(c==null || game.beats==null)return;
   if(c.barNumber<bar || c.audioPos<now-.1) notes.Clear();
   bar=c.barNumber;
   UpdatePractice(game,c);
   UpdateClock(game,c);
   autoActive=false;
   if(leaving||c.isScrubbing){notes.Clear();jumps.Clear();jumpBar=0;return;}
   if(!game.paused){
    now=c.audioPos;
    if(therapy)ScanStretch(game);else if(beans)ScanJumps(game,c);else Scan(game.beats);
    UpdateAuto(game,c);
   }

  }catch(Exception e){Error(e);}
 }
 // Beans Hopper checks the jump half a beat after the scripted kick.
 // Only schedule the bar that the game actually chose (loops and shuffle).
 static bool beans;
 static int jumpBar;
 static double jumpStart;
 static readonly List<Note> jumps=new List<Note>();
 static void ScanJumps(scnGame game,scrConductor c){
  if(!game.started||bar<3||bar>=45){jumps.Clear();jumpBar=0;return;}
  for(int i=jumps.Count-1;i>=0;i--)if(jumps[i].t<now-.3)jumps.RemoveAt(i);
  double start=c.startOfNextBar;
  if(bar==jumpBar&&Math.Abs(start-jumpStart)<.001)return;
  if(start<=jumpStart)jumps.Clear();
  jumpBar=bar;jumpStart=start;
  foreach(var ev in game.currentLevel.levelEvents){
   if(ev==null||ev.bar!=bar||!ev.active)continue;
   var method=ev as RDLevelEditor.LevelEvent_CallCustomMethod;
   if(method==null||method.methodName!="RunTag(str:kick)")continue;
   double target=start+(ev.beat-1)*c.crotchet+scrConductor.calibration_i;
   jumps.Add(new Note{t=target,end=target,row=1});
  }
 }
 static bool autoPlay,autoActive;
 static void Scan(List<Beat> beats){
    foreach(Beat b in beats){
     if(b==null || b.row==null || b.dead) continue;
     if(b.bomb || b.unhittable || b.row.dead || b.player==RDPlayer.CPU){notes.Remove(b);continue;}
     double t=b.inputTime;
     if(!(t>now-1 && t<now+8))continue;
     Note n;
     if(!notes.TryGetValue(b,out n))notes[b]=n=new Note();
     n.p2=b.player==RDPlayer.P2;n.t=t;n.row=b.rowID+1;n.end=b.isHeldClap && b.releaseTime>t+.005 ? b.releaseTime:t;
    }
    expired.Clear();
    foreach(var p in notes)if(p.Value.end<now-.3 || (p.Value.t>now+.25 && p.Key.dead))expired.Add(p.Key);
    foreach(var b in expired)notes.Remove(b);
 }
 static void Box(float x,float y,float w,float h,Color c){
  GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
 }
 // This game ships a non-dynamic Alpha8 bitmap font. IMGUI's vector text
 // generator cannot measure it. Read the game's glyph metrics once per load.
 static Texture atlas;
 static Material ink;
 static GUIStyle backupStyle;
 struct Glyph {
  public Vector2 bl,br,tl,tr;
  public int left,top,width,height,advance;
 }
 static Glyph[] glyphs=new Glyph[128];
 static void PrepareType(){

  if(backupStyle==null){
   backupStyle=new GUIStyle();
   backupStyle.fontSize=16;backupStyle.normal.textColor=Color.white;
   backupStyle.alignment=TextAnchor.MiddleLeft;
  }
  if(!pixel){
   var pack=RDString.currentFontPack;
   if(pack.vectorFont!=null)backupStyle.font=pack.vectorFont.font;
   return;
  }
  if(atlas!=null&&ink!=null)return;
  var data=RDConstants.data;
  var fd=data==null?null:data.latinFontPack.pixelFont;
  if(fd==null||fd.font==null||fd.font.material==null)return;
  var face=fd.font;
  if(face.dynamic)return;
  for(int code=32;code<128;code++){
   CharacterInfo info;
   if(!face.GetCharacterInfo((char)code,out info,face.fontSize,FontStyle.Normal)){
    glyphs[code]=new Glyph();continue;
   }

   glyphs[code]=new Glyph{
    left=info.minX,top=info.maxY,width=info.maxX-info.minX,
    height=info.maxY-info.minY,advance=info.advance,
    bl=info.uvBottomLeft,br=info.uvBottomRight,tl=info.uvTopLeft,tr=info.uvTopRight
   };
  }
  if(glyphs['A'].advance>0){ink=face.material;atlas=ink.mainTexture;}
 }
 static int Measure(string text){
  int width=0;
  foreach(char ch in text){
   if(ch>=128||glyphs[ch].advance<=0)return -1;
   width+=glyphs[ch].advance;
  }
  return width;
 }
 static int PixelZoom(float scale,float width,int glyphWidth){
  int wanted=Mathf.Max(1,Mathf.RoundToInt(scale*2));
  int fits=Mathf.FloorToInt(width*scale/(glyphWidth+2));
  return Mathf.Max(1,Mathf.Min(wanted,fits));
 }
 static void Text(float x,float y,float w,string s,Color c,bool center=false){
  GUI.color=c;
  int width=pixel?Measure(s):0;
  if(!pixel||atlas==null||ink==null||width<1){backupStyle.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;backupStyle.fontSize=16;
   var content=new GUIContent(s);
   float length=backupStyle.CalcSize(content).x;
   if(length>w)backupStyle.fontSize=Mathf.Max(9,Mathf.FloorToInt(16*w/length));
   GUI.Label(new Rect(x,y,w,24),content,backupStyle);return;}
  var m=GUI.matrix;
  int z=PixelZoom(m.m00,w,width);
  float left=m.m03+x*m.m00;
  int pen=Mathf.RoundToInt(left+(center?(w*m.m00-width*z)*.5f:0));
  int baseline=Mathf.RoundToInt(m.m13+(y+12)*m.m11+2.5f*z);
  RenderLine(s,c,left+w*m.m00,pen,baseline,z,Screen.width,Screen.height);
 }
 static void Corner(Vector2 uv,float x,float y){
  GL.TexCoord2(uv.x,uv.y);GL.Vertex3(x,y,0);
 }
 static void RenderLine(string s,Color color,float right,int pen,int baseline,int z,int sw,int sh){
  // Use the original font shader for Alpha8. The packed glyphs do not all
  // have the same orientation, so address each corner separately.
  GL.PushMatrix();
  try{
   GL.LoadPixelMatrix(0,sw,sh,0);
   if(!ink.SetPass(0))return;
   GL.Begin(GL.QUADS);
   GL.Color(color);
   foreach(char ch in s){
    var g=glyphs[ch];
    if(pen+g.advance*z>right+1)break;
    if(ch!=' '){
     int x=pen+g.left*z,y=baseline-g.top*z,r=x+g.width*z,b=y+g.height*z;
     Corner(g.tl,x,y);Corner(g.tr,r,y);Corner(g.br,r,b);Corner(g.bl,x,b);
    }
    pen+=g.advance*z;
   }
   GL.End();
  }finally{GL.PopMatrix();}
 }
 public static void Draw(scnGame game){
  var color=GUI.color;var matrix=GUI.matrix;var depth=GUI.depth;
  try{
   if(game.paused&&!panel)return;
   var e=Event.current;
   string rank=PracticeOnly(game)?"NO RANK   ":"";
   if(!panel&&!visible){
    if(e.type!=EventType.Repaint)return;
    string notice=Time.realtimeSinceStartup<until?status:autoPlay?"AUTO   "+K(14)+" OFF":null;
    if(!string.IsNullOrEmpty(notice)){
     PrepareType();GUI.depth=-9999;Box(8,8,390,27,new Color(0,0,0,BackAlpha(1f)));
     Text(12,9,382,rank+notice,Color.yellow,true);
    }
    return;
   }
   if(!panel&&e.type!=EventType.Repaint)return;
   bool compact=tutorial||!showClock;
   PrepareType();
   float scale=Mathf.Min(Screen.width/850f,Screen.height/620f);
   if(scale<=0)return;
   GUI.depth=-9999;
   GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-740*scale)/2,bottom?Screen.height-(panel?331:compact?96:126)*scale:8,0),Quaternion.identity,new Vector3(scale,scale,1));
   Panel(e);if(e.type!=EventType.Repaint)return;
   var mint=new Color(.29f,1,.81f);var gold=new Color(1,.77f,.34f);var white=Color.white;
   Box(0,0,740,compact?86:116,new Color(.025f,.05f,.10f,BackAlpha(.92f)));
   if(!compact)DrawClock(mint,gold);
   string header=autoPlay?(beans&&bar<=2?"AUTO   PRESS TO START":"AUTO   "+K(14)+" OFF    BAR "+bar)
    :tutorial?"P1    TUTORIAL":beans&&bar<=2?"2-B1    PRESS TO START":Time.realtimeSinceStartup<until?status
    :(beans?"2-B1   BAR ":"P1   BAR ")+bar+(loop?"    LOOP "+a+"-"+(b-1):"")+"   "+K(0)+" TIMELINE";
   Text(12,1,425,rank+header,white);
   if(therapy){DrawStretch(game,mint,gold,white);return;}
   screen.Clear();
   if(beans)foreach(var j in jumps)if(j.end>=now-.23&&j.t<=now+2.5)screen.Add(j);
   foreach(var n in notes.Values)if(!n.p2&&n.end>=now-.23 && n.t<=now+2.5)screen.Add(n);
   screen.Sort((u,v)=>u.t.CompareTo(v.t));
   double next=double.MaxValue;string rows="";bool hold=false,up=false;
   foreach(var n in screen){
    bool release=n.t<now-.055;
    double target=release?n.end:n.t;
    if(target<now-.055 || target>next+.004)continue;
    if(target<next-.004){rows="";hold=up=false;next=target;}
    rows+=(rows==""?"":"+")+n.row;hold|=n.end>n.t;up|=release;
   }
   if(rows!="")Text(444,1,294,(beans?"JUMP":(up?"UP":hold?"HOLD":"TAP")+"   R"+rows)+"    "+Math.Max(0,Math.Round((next-now)*1000))+" ms",hold?gold:mint);
   Box(14,53,710,2,new Color(.25f,.31f,.4f));
   for(int i=1;i<=5;i++)Box(90+i*125,37,1,33,Color.gray);
   Box(89,28,3,55,white);Text(17,29,65,"NOW",white);
   foreach(var n in screen){
    float x=90+(float)(n.t-now)*250,y=90+(float)(n.end-now)*250;
    if(n.end>n.t){Box(Mathf.Max(12,x),49,Mathf.Min(y,724)-Mathf.Max(12,x),10,gold);if(y<724)Box(y-2,39,4,30,gold);}
    if(x>10)Box(x-4,38,8,32,n.end>n.t?gold:mint);
   }
  }catch(Exception ex){Error(ex);}finally{GUI.color=color;GUI.matrix=matrix;GUI.depth=depth;}
 }
}
