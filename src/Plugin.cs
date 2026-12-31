using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx;
using HarmonyLib;
using RDLevelEditor;

[assembly: AssemblyVersion("1.0.0.0")]

namespace BeatCoachMod {
 [BepInPlugin(Id,"Beat Coach","1.0.0")]
 [BepInProcess("Rhythm Doctor.exe")]
 public sealed class Plugin : BaseUnityPlugin {
  const string Id="local.rhythmdoctor.beatcoach";
  Harmony harmony;
  void Awake(){
   try{
    if(typeof(scnGame).Assembly.GetReferencedAssemblies().Any(x=>x.Name=="Coach"))
     throw new InvalidOperationException("Legacy BeatCoach detected. Restore the original Assembly-CSharp.dll before using this plugin.");
    var plan=Hooks.Plan().ToArray();
    harmony=new Harmony(Id);
    foreach(var p in plan)p.Apply(harmony);
    Logger.LogInfo("Beat Coach 1.0.0 loaded ("+plan.Length+" runtime patches).");
   }catch(Exception e){
    Logger.LogError(e);
    Unload();
   }
  }
  void Unload(){
   if(harmony!=null){harmony.UnpatchSelf();harmony=null;}
  }
  void OnDestroy(){Unload();}
 }

 public sealed class PatchSpec {
  public readonly MethodInfo target,patch;
  public readonly string kind;
  public PatchSpec(MethodInfo original,string method,string type){
   target=original;kind=type;
   patch=typeof(Hooks).GetMethod(method,BindingFlags.Static|BindingFlags.NonPublic);
   if(patch==null||target==null||target.GetMethodBody()==null)throw new MissingMethodException(method);
  }
  public void Apply(Harmony h){
   var m=new HarmonyMethod(patch);
   h.Patch(target,kind=="prefix"?m:null,kind=="postfix"?m:null,kind=="il"?m:null);
  }
 }

 public static class Hooks {
  const BindingFlags Declared=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance|BindingFlags.DeclaredOnly;
  static PatchSpec Hook(Type t,string name,string method,string kind="prefix"){
   var matches=t.GetMethods(Declared).Where(x=>x.Name==name).ToArray();
   if(matches.Length!=1)throw new MissingMethodException(t.FullName,name);
   return new PatchSpec(matches[0],method,kind);
  }
  static PatchSpec Iterator(Type t,string name,string method){
   var state=t.GetNestedTypes(Declared).Single(x=>x.Name.StartsWith("<"+name+">d__",StringComparison.Ordinal));
   return Hook(state,"MoveNext",method,"il");
  }
  public static IEnumerable<PatchSpec> Plan(){
   yield return Hook(typeof(scnGame),"Update","Tick");
   yield return Hook(typeof(scnGame),"OnGUI","Draw");
   yield return Hook(typeof(RDInput),"Update","InputEnd","postfix");
   yield return Hook(typeof(scrConductor),"ScrubToNextBar","Scrub","il");
   yield return Hook(typeof(LevelEvent_FloatingText),"<Run>b__18_0","Floating");
   yield return Hook(typeof(LevelEvent_ShowDialogue),"<Run>b__36_0","Dialogue");
   yield return Iterator(typeof(scnGame),"StartTheGame","StartGame");
   yield return Hook(typeof(scnBase),"OnGUI","Preview");
   yield return Hook(typeof(scnLevelSelect),"Update","Guide","il");
   yield return Hook(typeof(Rankscreen),"AdvanceGameover","Rank");
   yield return Hook(typeof(scnGame),"IncrementLevelTries","Tries");
   yield return Hook(typeof(scnGame),"FailLevel","Fail");
   yield return new PatchSpec(typeof(Persistence).GetMethod("SetLevelRank",Declared,null,
    new[]{typeof(string),typeof(Rank),typeof(bool),typeof(bool)},null),"SaveRank","prefix");
   yield return Hook(typeof(PauseMenuData),"Initialize","Settings");
   yield return Hook(typeof(PauseMenuContentData),"get_targetMode","Mode");
   yield return Hook(typeof(RDString),"Get","LabelText");
   yield return Hook(typeof(PauseModeContentArrows),"UpdateValue","Rows","il");
   yield return Hook(typeof(PauseModeContentArrows),"ChangeContentValue","Rows","il");
   yield return Hook(typeof(PauseMenuMode),"SelectContent","Select");
   yield return Iterator(typeof(PauseMenuMode),"SelectContent","Selection");
  }
  static void Tick(scnGame __instance){Coach.Tick(__instance);}
  static void Draw(scnGame __instance){Coach.Draw(__instance);}
  static void Preview(){Coach.DrawPreview();}
  static void InputEnd(){Coach.FilterInput();Coach.PlayerInput();}
  static bool Floating(LevelEvent_FloatingText __instance){return !Coach.StaleText(__instance);}
  static bool Dialogue(){return !Coach.SkipSeekDialogue();}
  static bool Rank(){return !Coach.PracticeEnd();}
  static bool Tries(){return !Coach.SkipTry();}
  static bool Fail(){return !Coach.RetryLoop();}
  static bool SaveRank(string __0,ref bool __result){
   if(!Coach.ProtectRank(__0))return true;
   __result=false;return false;
  }
  static void Settings(PauseMenuData __instance){Coach.RegisterSettings(__instance);}
  static bool Mode(PauseMenuContentData __instance,ref PauseModeName __result){
   int id=(int)__instance.name;
   if(id!=6200&&id!=6300)return true;
   __result=(PauseModeName)id;return false;
  }
  static bool LabelText(string __0,ref string __result){
   string value=Coach.CoachLabel(__0);
   if(value==null)return true;
   __result=value;return false;
  }
  static bool Select(PauseMenuMode __instance,int __0,ref IEnumerator __result){
   var result=Coach.SelectBinding(__instance,__0);
   if(result==null)return true;
   __result=result;return false;
  }

  // Match semantic boundaries in the original methods. Fail closed on layout changes.
  static bool Member(CodeInstruction c,string name){
   var member=c.operand as MemberInfo;
   return member!=null&&member.Name==name;
  }
  static int Find(List<CodeInstruction> code,string name){
   int i=code.FindIndex(x=>Member(x,name));
   if(i<0)throw new MissingMemberException(name);
   return i;
  }
  static void Check(bool ok,string name){
   if(!ok)throw new InvalidOperationException("Unsupported Rhythm Doctor method layout: "+name);
  }
  static CodeInstruction Call(string name){
   return new CodeInstruction(OpCodes.Call,typeof(Coach).GetMethod(name));
  }
  static Label Mark(List<CodeInstruction> c,int index,ILGenerator generator){
   Label dest=generator.DefineLabel();c[index].labels.Add(dest);return dest;
  }
  static IEnumerable<CodeInstruction> Scrub(IEnumerable<CodeInstruction> instructions){
   int edits=0;CodeInstruction prior=null;
   foreach(var ins in instructions){
    if(prior!=null&&prior.opcode==OpCodes.Conv_R8&&(Member(ins,"MoveBackTimedActions")||Member(ins,"MoveBackBeats"))){
     edits++;yield return Call("Remaining");
    }
    yield return ins;prior=ins;
   }
   Check(edits==2,"ScrubToNextBar");
  }
  static IEnumerable<CodeInstruction> StartGame(IEnumerable<CodeInstruction> instructions){
   var c=instructions.ToList();
   int at=c.FindIndex(i=>i.opcode==OpCodes.Stsfld&&Member(i,"lastBarDiedAt"))+1;
   Check(at>0&&c[at].opcode==OpCodes.Ldloc_1,"StartTheGame");
   c.InsertRange(at,new[]{new CodeInstruction(OpCodes.Ldloc_1),Call("OnStart")});return c;
  }
  static IEnumerable<CodeInstruction> Guide(IEnumerable<CodeInstruction> instructions,ILGenerator generator){
   var c=instructions.ToList();
   int at=c.FindIndex(i=>i.opcode==OpCodes.Call&&Member(i,"Update")&&((MethodInfo)i.operand).DeclaringType==typeof(scnBase))+1;
   Check(at>0,"scnLevelSelect.Update");
   var next=Mark(c,at,generator);
   c.InsertRange(at,new[]{new CodeInstruction(OpCodes.Ldarg_0),Call("GuideUpdate"),new CodeInstruction(OpCodes.Brfalse,next),new CodeInstruction(OpCodes.Ret)});
   return c;
  }
  static IEnumerable<CodeInstruction> Rows(IEnumerable<CodeInstruction> instructions,ILGenerator generator,MethodBase original){
   var c=instructions.ToList();
   bool change=original.Name=="ChangeContentValue";
   int at=change?Find(c,"PlayGlitchAnimation")+2:0;
   int end=change?Find(c,"get_CurrentCategory")-3:Find(c,"CheckCJKText")-2;
   Check(end>at&&c[at].opcode==OpCodes.Ldarg_0&&c[end].opcode==OpCodes.Ldarg_0&&
    Member(c[end+1],change?"pauseMenu":"valueText"),original.Name);
   var first=new CodeInstruction(OpCodes.Ldarg_0);
   c[at].MoveLabelsTo(first);
   c.InsertRange(at,new[]{first,new CodeInstruction(change?OpCodes.Ldarg_1:OpCodes.Ldc_I4_0),
    Call("CoachRow"),new CodeInstruction(OpCodes.Brtrue,Mark(c,end,generator))});
   return c;
  }
  // Reuse the native submenu coroutine, including the selection animation and back navigation.
  static IEnumerable<CodeInstruction> Selection(IEnumerable<CodeInstruction> instructions,ILGenerator generator){
   var c=instructions.ToList();
   int at=Enumerable.Range(2,c.Count-4).First(i=>Member(c[i-2],"<selectedContentName>5__2")&&
    c[i-1].IsStloc()&&c[i].IsLdloc()&&c[i+1].LoadsConstant(60));
   int change=Enumerable.Range(3,c.Count-4).First(i=>Member(c[i+1],"ChangeMode")&&
    c[i-1].LoadsConstant((int)PauseModeName.AdvancedAudioSettings)&&Member(c[i-2],"parentPauseMenu"));
   int finish=Enumerable.Range(at,c.Count-at-2).First(i=>c[i].opcode==OpCodes.Ldloc_1&&Member(c[i+1],"parentPauseMenu")&&Member(c[i+2],"showing"));
   Check(change<finish&&c[change].LoadsConstant(0),"SelectContent");
   Label reset=generator.DefineLabel(),native=Mark(c,at,generator);
   var testReset=c[at].Clone();testReset.labels.Add(reset);
   c.InsertRange(at,new[]{
    c[at].Clone(),new CodeInstruction(OpCodes.Ldc_I4,6300),new CodeInstruction(OpCodes.Bne_Un,reset),
    new CodeInstruction(OpCodes.Ldarg_0),new CodeInstruction(OpCodes.Ldloc_1),c[change-2].Clone(),
    new CodeInstruction(OpCodes.Ldc_I4,6300),new CodeInstruction(OpCodes.Br,Mark(c,change,generator)),
    testReset,new CodeInstruction(OpCodes.Ldc_I4,6316),new CodeInstruction(OpCodes.Bne_Un,native),
    new CodeInstruction(OpCodes.Ldloc_1),Call("RestoreKeys"),new CodeInstruction(OpCodes.Br,Mark(c,finish,generator))
   });return c;
  }
 }
}
