using System;
using System.Collections.Generic;
using UnityEngine;

public static partial class Coach {
 const int KeyTab=6300;
 static readonly string[] actions={"panel","reset","jump","markA","markB","loop","overlay","position","rewind","forward","earlierA","laterA","earlierB","laterB","autoPlay"};
 static readonly string[] titlesZh={"助手快捷键","打开或关闭练习面板","退出练习并重新开始","跳到起点 A","设置起点 A","设置终点 B","开始或停止循环","显示或隐藏助手","切换提示条位置","快退","快进","起点 A 提前","起点 A 推迟","终点 B 提前","终点 B 推迟","切换全自动模式","恢复默认快捷键"};
 static readonly string[] titlesEn={"Coach keys","Practice panel","Reset practice","Jump to A","Set start A","Set end B","Toggle loop","Show overlay","Move overlay","Rewind","Forward","Earlier A","Later A","Earlier B","Later B","Toggle autoplay","Reset all keys"};
 static readonly KeyCode[] defaults={KeyCode.F2,KeyCode.F3,KeyCode.F4,KeyCode.F5,KeyCode.F6,KeyCode.F7,KeyCode.F9,KeyCode.F10,KeyCode.PageUp,KeyCode.PageDown,KeyCode.LeftBracket,KeyCode.RightBracket,KeyCode.Comma,KeyCode.Period,KeyCode.F1};
 static readonly KeyCode[] binds=(KeyCode[])defaults.Clone();
 static readonly int[] commands={8,3,4,5,6,7,0,0,Back,Forward};
 static readonly KeyCode[] allKeys=(KeyCode[])Enum.GetValues(typeof(KeyCode));
 static string ShortKey(KeyCode k){
  switch(k){
   case KeyCode.LeftBracket:return "[";
   case KeyCode.RightBracket:return "]";
   case KeyCode.Period:return ".";
   case KeyCode.Comma:return ",";
   case KeyCode.PageUp:return "PgUp";
   case KeyCode.PageDown:return "PgDn";
   case KeyCode.BackQuote:return "`";
   case KeyCode.Minus:return "-";
   case KeyCode.Equals:return "=";
   case KeyCode.Slash:return "/";
   case KeyCode.Backslash:return "\\";
   case KeyCode.Quote:return "'";
   case KeyCode.Semicolon:return ";";
   case KeyCode.Insert:return "Ins";
   case KeyCode.Delete:return "Del";
  }
  if(k>=KeyCode.Alpha0&&k<=KeyCode.Alpha9)return ((int)k-(int)KeyCode.Alpha0).ToString();
  if(k>=KeyCode.Keypad0&&k<=KeyCode.Keypad9)return "Num"+((int)k-(int)KeyCode.Keypad0);
  return k.ToString();
 }
 static string K(int i){return ShortKey(binds[i]);}
 static bool Supported(KeyCode k){
  if(k==KeyCode.F8)return false;
  return k>=KeyCode.F1&&k<=KeyCode.F15 || k>=KeyCode.A&&k<=KeyCode.Z ||
    k>=KeyCode.Alpha0&&k<=KeyCode.Alpha9 || k>=KeyCode.Keypad0&&k<=KeyCode.Keypad9 ||
    k>=KeyCode.Insert&&k<=KeyCode.PageDown || k==KeyCode.Delete ||
    k==KeyCode.LeftBracket||k==KeyCode.RightBracket||k==KeyCode.Slash||k==KeyCode.Backslash||
    k==KeyCode.Minus||k==KeyCode.Equals||k==KeyCode.BackQuote||k==KeyCode.Semicolon||
    k==KeyCode.Quote||k==KeyCode.Period||k==KeyCode.Comma;
 }
 static string KeyLabel(int n,bool detail){
  if(n<0||n>=titlesZh.Length)return null;
  if(detail&&n==0)return Chinese?"设置节拍助手和练习面板的快捷键。":"Change shortcuts for Beat Coach and the practice panel.";
  if(!detail)return (Chinese?titlesZh:titlesEn)[n];
  if(n==titlesZh.Length-1)return Chinese?"将本菜单内的快捷键恢复为默认键位。":"Restore the default shortcuts in this menu.";
  return (n>10&&n<=14?(Chinese?"仅练习面板。":"Panel only. "):"")+(Chinese?"按确认或左右键，再按新键。Esc 取消。默认键 ":"Confirm or use left/right, then press a new key. Esc cancels. Default ")+ShortKey(defaults[n-1]);
 }
 static Sprite KeyboardIcon(){
  var tex=new Texture2D(16,16,TextureFormat.RGBA32,false);
  tex.filterMode=FilterMode.Point;
  var px=new Color[256];
  for(int y=2;y<=13;y++)for(int x=0;x<16;x++)
   if(x==0||x==15||y==2||y==13||(y==4&&x>=4&&x<=11)||(y>=6&&y<=10&&y!=8&&x>=2&&x<=13&&(x-2)%3!=2))px[y*16+x]=Color.white;
  tex.SetPixels(px);tex.Apply(false,true);
  return Sprite.Create(tex,new Rect(0,0,16,16),new Vector2(.5f,.5f),100);
 }
 static PauseMenuModeData RegisterKeys(List<PauseMenuContentData> list,PauseMenuModeData template){
  var entry=list.Find(x=>x.name==PauseContentName.AdvancedAudioSettings);
  var reset=list.Find(x=>x.name==PauseContentName.RestoreDefaultSettings);
  var tab=new PauseMenuModeData{name=(PauseModeName)KeyTab,localizedText="pauseMenu.6300",useCategories=false,useLevelDetail=template.useLevelDetail,defaultCategoryLocalizationKey="pauseMenu.6300"};
  list.Add(new PauseMenuContentData{name=(PauseContentName)KeyTab,valueType=PauseContentValueType.ModeChanger,icon=KeyboardIcon(),iconSize=entry.iconSize,needsConfirmation=entry.needsConfirmation});
  var names=new List<PauseContentName>();
  for(int i=1;i<=binds.Length;i++){
   var row=new PauseMenuContentData{name=(PauseContentName)(KeyTab+i),valueType=PauseContentValueType.String,stringSelectablesValue=new[]{"","",""},currentIndex=1};
   list.Add(row);names.Add(row.name);
  }
  var button=new PauseMenuContentData{name=(PauseContentName)(KeyTab+16),valueType=PauseContentValueType.None,icon=reset.icon,iconSize=reset.iconSize,needsConfirmation=reset.needsConfirmation};
  list.Add(button);names.Add(button.name);
  names.Add(PauseContentName.Back);tab.contentNames=names.ToArray();return tab;
 }
 static PauseModeContentArrows listening;
 static int listenFrame,quietFrame=-1;
 static float listenUntil;
 static int BindingIndex(PauseModeContentArrows row){return (int)row.contentData.name-KeyTab-1;}
 static void ShowKey(PauseModeContentArrows row){
  int i=BindingIndex(row);
  row.contentData.currentIndex=1;
  row.SetValueText(K(i),false);
 }
 static void Listen(PauseModeContentArrows row){
  if(listening!=null)ShowKey(listening);
  listening=row;listenFrame=Time.frameCount;listenUntil=Time.realtimeSinceStartup+12;
  row.SetValueText((Chinese?"请按新键":"Press key"),false);
 }
 static System.Collections.IEnumerator EmptySelection(){yield break;}
 public static System.Collections.IEnumerator SelectBinding(PauseMenuMode mode,int index){
  if(mode.categories==null||mode.categories.Count==0||(int)mode.CurrentCategory.modeName!=KeyTab)return null;
  if(index<0)index=mode.CurrentContentIndex;
  if(index<0||index>=mode.contentsDataList.Count)return null;
  PauseModeContentArrows row;
  if(!mode.contentArrowsDict.TryGetValue(mode.contentsDataList[index].name,out row))return null;
  Listen(row);return EmptySelection();
 }
 public static void RestoreKeys(PauseMenuMode mode){
  if((int)mode.CurrentCategory.modeName!=KeyTab)return;
  listening=null;
  defaults.CopyTo(binds,0);
  foreach(var row in mode.contentArrowsDict.Values)
   if(BindingIndex(row)>=0&&BindingIndex(row)<binds.Length)ShowKey(row);
  SavePrefs();
 }
 static void AcceptKey(KeyCode k){
  var row=listening;
  int i=BindingIndex(row);
  if(k!=KeyCode.Escape){
    if(!Supported(k)){row.SetValueText(Chinese?"换一个键":"Try another",false);return;}
    int old=Array.IndexOf(binds,k);
    if(old>=0&&old!=i){row.SetValueText(Chinese?"已占用":"In use",false);return;}
    binds[i]=k;
   SavePrefs();
  }
  ShowKey(row);listening=null;quietFrame=Time.frameCount+1;
 }
 static bool CaptureKey(){
  if(listening==null)return Time.frameCount<=quietFrame;
  if(!listening.gameObject.activeInHierarchy||listening.pauseMenu.canvasGroup.alpha<.5f||!Application.isFocused||Time.realtimeSinceStartup>listenUntil){AcceptKey(KeyCode.Escape);return true;}
  if(Time.frameCount>listenFrame&&Input.anyKeyDown){
   foreach(var key in allKeys)if(key>KeyCode.None&&key<KeyCode.Mouse0&&Input.GetKeyDown(key)){AcceptKey(key);break;}
  }
  return true;
 }
}
