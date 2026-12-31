using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

public static partial class Coach {
 const int CategoryId=6200;
 const int ScoreIndex=7;
 enum ScoreMode { Normal, Automatic, Practice }
 static ScoreMode scoreMode=ScoreMode.Normal;
 const int TransparencyIndex=6;
 static int transparency=-1;
 static float BackAlpha(float original){
  return transparency<0?original:(100-transparency)/100f;
 }
 static bool showClock=true, pixel=true, loadedPrefs;
 static readonly string[] keys={"visible","bottom","progress","pixelFont","step","autoPlay","backgroundTransparency","scoreMode"};
 static readonly string[] zh={"节拍助手","显示节拍助手","提示条位置","关卡进度条","提示条字体","快进快退步长","全自动模式","背景透明度","成绩保存"};
 static readonly string[] en={"Beat Coach","Show overlay","Overlay position","Level progress","Overlay font","Seek distance","Autoplay","Background transparency","Score saving"};
 static readonly string[] helpZh={"节拍助手","显示音符、判定线和下一拍提示。F9 可切换，隐藏后仍可用 F2 打开练习面板。","将提示条放在屏幕上方或下方。F10 可切换。","显示当前时间、总时间和进度。教学阶段自动隐藏。","选择使用像素字体或者矢量字体来显示助手和练习面板的文本。","每次按 Page Up 或 Page Down 跳转的小节数。也可以在 F2 面板调整。","模拟玩家按下和松开。快捷键 ","调整提示条和练习面板的底色。0% 为不透明，100% 为完全透明。","正常结算按原规则计分。自动判断下，显示提示或进度条、打开面板、标记、代按、跳转或循环都会跳过评级。仅练习始终不计分。"};
 static readonly string[] helpEn={"Beat Coach","Toggle the overlay and next beat with F9. F2 still opens practice when hidden.","Move the overlay with F10.","Show elapsed time, duration and progress outside tutorials.","Change the font for the overlay and practice panel.","Bars per Page Up or Page Down press. Also adjustable in F2.","Simulate player presses and releases. Shortcut ","Adjust the overlay and practice panel backgrounds from opaque (0%) to transparent (100%).","Normal uses game scoring. Automatic skips ranking after hints, progress, panel use, markers, autoplay, seeks or loops. Practice only always skips ranking."};
 static string PrefPath { get {return Path.Combine(Directory.GetParent(Application.dataPath).FullName,"BeatCoach.ini");} }
 static int Value(int i){
  if(i==TransparencyIndex)return transparency;
  if(i==ScoreIndex)return (int)scoreMode;
  if(i==5)return autoPlay?1:0;
  if(i==4)return step;
  return (i==0?visible:i==1?bottom:i==2?showClock:pixel)?1:0;
 }
 static void Apply(int i,int n){
  if(i==TransparencyIndex){if(n==-1||(n>=0&&n<=100&&n%5==0))transparency=n;return;}
  if(i==4){if(n==1||n==2||n==4||n==8)step=n;return;}
  if(i==ScoreIndex){if(n>=0&&n<=2)scoreMode=(ScoreMode)n;return;}
  if(n!=0&&n!=1)return;
  bool on=n==1;
  switch(i){case 0:visible=on;break;case 1:bottom=on;break;case 2:showClock=on;break;case 3:pixel=on;break;case 5:autoPlay=on;break;}
 }
 static void LoadPrefs(){
  if(loadedPrefs)return;
  loadedPrefs=true;
  try{
   if(!File.Exists(PrefPath))return;
   var candidate=(KeyCode[])defaults.Clone();
   foreach(string line in File.ReadAllLines(PrefPath)){
    var pair=line.Split('=');int n;
    if(pair.Length==2&&pair[0].StartsWith("key.")){
     int i=Array.IndexOf(actions,pair[0].Substring(4));KeyCode k;
     if(i>=0&&Enum.TryParse(pair[1],out k)&&Supported(k))candidate[i]=k;
    }else if(pair.Length==2&&int.TryParse(pair[1],out n)){
     string name=pair[0].Trim();
     if(name=="saveScores")scoreMode=n==0?ScoreMode.Automatic:ScoreMode.Normal;
     else Apply(Array.IndexOf(keys,name),n);
    }
   }
   if(Array.IndexOf(candidate,candidate[14])<14){
    foreach(var k in allKeys)if(k>=KeyCode.F1&&k<=KeyCode.F12&&Supported(k)&&Array.IndexOf(candidate,k)<0){candidate[14]=k;break;}
   }
   if(new HashSet<KeyCode>(candidate).Count==candidate.Length)candidate.CopyTo(binds,0);
  }catch(Exception ex){Debug.LogWarning("BeatCoach read: "+ex.Message);}
 }
 static void SavePrefs(){
  try{
   var lines=new string[keys.Length+actions.Length];
   for(int i=0;i<keys.Length;i++)lines[i]=keys[i]+"="+Value(i);
   for(int i=0;i<actions.Length;i++)lines[keys.Length+i]="key."+actions[i]+"="+binds[i];
   File.WriteAllLines(PrefPath,lines);
  }catch(Exception ex){Debug.LogWarning("BeatCoach save: "+ex.Message);}
 }
 static bool Chinese {get{return RDString.language==SystemLanguage.ChineseSimplified||RDString.language==SystemLanguage.ChineseTraditional||RDString.language==SystemLanguage.Chinese;}}
 public static string CoachLabel(string key){
  if(key==null||!key.StartsWith("pauseMenu.",StringComparison.Ordinal))return null;
  bool detail=key.StartsWith("pauseMenu.levelDetail.",StringComparison.Ordinal);
  int offset=detail?22:10;
  if(key.Length!=offset+4||key[offset]!='6')return null;
  if(key[offset+1]=='3'&&key[offset+2]>='0'&&key[offset+2]<='1'&&key[offset+3]>='0'&&key[offset+3]<='9')return KeyLabel((key[offset+2]-'0')*10+key[offset+3]-'0',detail);
  if(key[offset+1]!='2'||key[offset+2]!='0')return null;
  int i=key[offset+3]-'0';
  if(i<0||i>=zh.Length)return null;
  if(i==4&&!detail)return RDString.Get("pauseMenu.ReducePixelFontUsage");
  var label=(detail?(Chinese?helpZh:helpEn):(Chinese?zh:en))[i];
  if(!detail)return label;
  if(i==6)return label+K(14);
  return label.Replace("F10","{0}").Replace("F9","{1}").Replace("F2","{2}").Replace("Page Up",K(8)).Replace("Page Down",K(9)).Replace("{0}",K(7)).Replace("{1}",K(6)).Replace("{2}",K(0));
 }
 static Sprite PulseIcon(){
  const int size=16;
  var tex=new Texture2D(size,size,TextureFormat.RGBA32,false);
  tex.filterMode=FilterMode.Point;
  var pixels=new Color[size*size];
  int[] line={7,7,7,7,9,13,13,7,2,2,6,9,7,7,7,7};
  for(int x=0;x<size;x++){
   int a=line[x],b=line[Math.Max(x-1,0)];
   for(int y=Math.Min(a,b);y<=Math.Max(a,b)+1;y++)pixels[y*size+x]=Color.white;
  }
  tex.SetPixels(pixels);tex.Apply(false,true);
  return Sprite.Create(tex,new Rect(0,0,size,size),new Vector2(.5f,.5f),100);
 }
 public static void RegisterSettings(PauseMenuData data){
  LoadPrefs();
  if(Array.Exists(data.contents,x=>(int)x.name==CategoryId))return;
  var list=new List<PauseMenuContentData>(data.contents);
  var pages=new List<PauseMenuModeData>(data.modes);
  var adv=pages.Find(x=>x.name==PauseModeName.AdvancedSettings);
  if(adv==null)return;
  var tab=new PauseMenuModeData{name=(PauseModeName)CategoryId,localizedText="pauseMenu.6200",categoryIcon=PulseIcon(),useLevelDetail=adv.useLevelDetail,defaultCategoryLocalizationKey="pauseMenu.6200"};
  var names=new List<PauseContentName>();
  list.Add(new PauseMenuContentData{name=(PauseContentName)CategoryId,valueType=PauseContentValueType.ModeChanger,icon=tab.categoryIcon});
  for(int i=0;i<keys.Length;i++){
   var row=new PauseMenuContentData{name=(PauseContentName)(CategoryId+i+1),valueType=(i==4||i==TransparencyIndex)?PauseContentValueType.String:PauseContentValueType.Bool,stringSelectablesValue=Choices(i)};
   list.Add(row);
   if(i==TransparencyIndex)names.Insert(2,row.name);else names.Add(row.name);
  }
  names.Add((PauseContentName)KeyTab);
  names.Add(PauseContentName.Back);
  tab.contentNames=names.ToArray();
  foreach(var page in pages){
   if(page.name!=PauseModeName.MainMenuSettings&&page.name!=PauseModeName.GameSettings)continue;
   var items=new List<PauseContentName>(page.contentNames);
   int back=items.IndexOf(PauseContentName.Back);
   items.Insert(back<0?items.Count:back,(PauseContentName)CategoryId);
   page.contentNames=items.ToArray();
  }
  pages.Add(tab);pages.Add(RegisterKeys(list,pages.Find(x=>x.name==PauseModeName.AdvancedAudioSettings)));
  data.contents=list.ToArray();data.modes=pages.ToArray();
 }
 static string[] Choices(int i){
  if(i==TransparencyIndex){
   var values=new string[22];
   values[0]=Chinese?"默认":"Default";
   for(int j=1;j<values.Length;j++)values[j]=((j-1)*5)+"%";
   return values;
  }
  if(i==ScoreIndex)return Chinese?new[]{"正常结算","自动判断","仅练习"}:new[]{"Normal","Automatic","Practice only"};
  if(i==4)return Chinese?new[]{"1 小节","2 小节","4 小节","8 小节"}:new[]{"1 bar","2 bars","4 bars","8 bars"};
  if(i==3)return new[]{RDString.Get("pauseMenu.ReducePixelFontUsage.normal"),RDString.Get("pauseMenu.ReducePixelFontUsage.pixel")};
  if(i==1)return Chinese?new[]{"上方","下方"}:new[]{"Top","Bottom"};
  return Chinese?new[]{"关","开"}:new[]{"Off","On"};
 }
 public static bool CoachRow(PauseModeContentArrows arrows,int direction){
  var row=arrows.contentData;
  if(BindingIndex(arrows)>=0&&BindingIndex(arrows)<binds.Length){
   if(direction!=0)Listen(arrows);else if(listening!=arrows)ShowKey(arrows);
   return true;
  }
  int i=(int)row.name-CategoryId-1;
  if(i<0||i>=keys.Length)return false;
  int n=Value(i);
  int index=i==TransparencyIndex?(n<0?0:n/5+1):i==4?(n==8?3:n==4?2:n==2?1:0):n;
  var options=Choices(i);
  row.stringSelectablesValue=options;
  row.currentIndex=index;
  if(i==ScoreIndex){
   // Use the native always-enabled arrows and cycle all three labels.
   row.currentIndex=(index+Math.Sign(direction)+options.Length)%options.Length;
  }else if(row.valueType==PauseContentValueType.Bool){
   // Native two-way toggles keep both arrows available at either value.
   row.falseText=options[0];row.trueText=options[1];
   if(direction!=0){
    bool isKey;
    row.ChangeValue(direction,false,out isKey);
   }
  }else{
   row.currentIndex=Mathf.Clamp(index+Math.Sign(direction),0,options.Length-1);
  }
  row.changedValue=index!=row.currentIndex;
  if(row.changedValue){
   Apply(i,i==TransparencyIndex?(row.currentIndex==0?-1:(row.currentIndex-1)*5):i==4?1<<row.currentIndex:row.currentIndex);
   SavePrefs();
  }
  arrows.SetValueText(options[row.currentIndex],false);
  return true;
 }
}
