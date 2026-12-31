using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Linq;
using HarmonyLib;
using BeatCoachMod;
class Verify {
 static string[] paths;
 static Assembly Resolve(object sender,ResolveEventArgs args){
  string dll=new AssemblyName(args.Name).Name+".dll";
  foreach(string root in paths){
   string file=System.IO.Path.Combine(root,dll);
   if(System.IO.File.Exists(file))return Assembly.LoadFrom(file);
  }
  return null;
 }
 static int Main(string[] args){
  paths=args;
  AppDomain.CurrentDomain.AssemblyResolve+=Resolve;
  try{Run();return 0;}catch(Exception e){Console.WriteLine(e);return 1;}
 }
 static void Run(){
  var specs=Hooks.Plan().ToArray();
  if(specs.Length!=20)throw new Exception("patch count");
  foreach(var s in specs){
   Console.Write(s.kind+" "+s.target.DeclaringType.Name+"."+s.target.Name+" ");
   if(s.target.Module.Assembly.GetReferencedAssemblies().Any(r=>r.Name=="Coach"))throw new Exception("legacy assembly");
   if(s.kind=="il"){
    ILGenerator il;
    var src=PatchProcessor.GetOriginalInstructions(s.target,out il);
    var values=s.patch.GetParameters().Select(p=>p.ParameterType==typeof(ILGenerator)?(object)il:p.ParameterType==typeof(MethodBase)?(object)s.target:src).ToArray();
    var result=((IEnumerable<CodeInstruction>)s.patch.Invoke(null,values)).ToList();
    var labels=result.SelectMany(x=>x.labels).ToList();
    var refs=result.SelectMany(x=>x.operand is Label?new[]{(Label)x.operand}:x.operand as Label[]??new Label[0]);
    if(refs.Any(l=>labels.Count(z=>z.Equals(l))!=1))throw new Exception("Bad target");
    var added=result.Where(x=>x.operand is MethodInfo&&((MethodInfo)x.operand).DeclaringType==typeof(Coach)).Select(x=>((MethodInfo)x.operand).Name).ToArray();
    if(added.Length==0)throw new Exception("No edits");
    Console.Write(string.Join(",",added));
   }else{
    foreach(var p in s.patch.GetParameters()){
     Type expected=p.Name=="__instance"?s.target.DeclaringType:p.Name=="__result"?s.target.ReturnType.MakeByRefType():s.target.GetParameters()[int.Parse(p.Name.Substring(2))].ParameterType;
     if(p.ParameterType!=expected)throw new Exception("Signature mismatch "+p);
    }
   }
   Console.WriteLine(" OK");
  }
 }
}
