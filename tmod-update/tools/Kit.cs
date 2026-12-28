// kit.dll: the .NET part of modkit. Commands: dec | refs | list | unpack | publicize
using System; using System.IO; using System.IO.Compression; using System.Linq; using System.Text; using System.Collections.Generic; using Mono.Cecil;
static class Kit {
 static string T; // tModLoader folder
 static string Net => Directory.GetDirectories(T + @"\dotnet\shared\Microsoft.NETCore.App").OrderBy(x => x).Last();
 static IEnumerable<string> LibDirs() => Directory.GetFiles(T + @"\Libraries", "*.dll", SearchOption.AllDirectories).Select(Path.GetDirectoryName).Distinct().Where(d => !d.Contains("Native") && !d.Contains(@"\runtime")).Prepend(T).Append(Net);
 static int Main(string[] a) {
  T = a[0]; a = a.Skip(1).ToArray();
  switch (a[0]) {
   case "dec": Dec.Run(a.Skip(1).ToArray(), LibDirs()); return 0;
   case "refs": Refs(a[1], a.Skip(2)); return 0;
   case "list": { var l = Read(a[1], out var h); foreach (var e in l) Console.WriteLine(e.name + "\t" + e.len); Console.WriteLine(h); return 0; }
   case "unpack": { var l = Read(a[1], out var h); foreach (var e in l) { var p = Path.GetFullPath(Path.Combine(a[2], e.name)); if (!p.StartsWith(Path.GetFullPath(a[2]) + "\\")) continue; Directory.CreateDirectory(Path.GetDirectoryName(p)); File.WriteAllBytes(p, e.data()); } Console.WriteLine(h); return 0; }
   case "publicize": Publicize(a[1], a[2]); return 0; }
  return 1; }

 // .tmod: "TMOD", version, 20 byte hash, 256 byte signature, int length, name, version, file count, (name, length, stored length)*, data
 static List<(string name, int len, Func<byte[]> data)> Read(string f, out string head) {
  var d = File.ReadAllBytes(f); using var r = new BinaryReader(new MemoryStream(d)); r.ReadBytes(4); var tv = r.ReadString(); r.ReadBytes(276); r.ReadInt32(); var n = r.ReadString(); var v = r.ReadString(); int c = r.ReadInt32(); head = $"{n} v{v}, built for tModLoader {tv}, {c} files";
  var l = new List<(string, int, int)>(); for (int i = 0; i < c; i++) l.Add((r.ReadString(), r.ReadInt32(), r.ReadInt32())); int p = (int)r.BaseStream.Position; var o = new List<(string, int, Func<byte[]>)>();
  foreach (var (fn, len, st) in l) { int q = p; p += st; o.Add((fn, len, () => { if (len == st) return d.AsSpan(q, st).ToArray(); using var z = new DeflateStream(new MemoryStream(d, q, st), CompressionMode.Decompress); using var m = new MemoryStream(); z.CopyTo(m); return m.ToArray(); })); } return o; }

 // every type/member used by a compiled mod that no longer exists, plus overrides that no longer match
 static void Refs(string file, IEnumerable<string> extra) {
  var r = new DefaultAssemblyResolver(); foreach (var x in extra.Concat(LibDirs())) r.AddSearchDirectory(x); r.AddSearchDirectory(Path.GetDirectoryName(Path.GetFullPath(file)));
  var m = ModuleDefinition.ReadModule(file, new ReaderParameters { AssemblyResolver = r }); var bad = new Dictionary<string, List<string>>();
  IEnumerable<TypeDefinition> All(IEnumerable<TypeDefinition> q) => q.SelectMany(z => new[] { z }.Concat(All(z.NestedTypes)));
  void B(string k, string w) { if (!bad.TryGetValue(k, out var l)) bad[k] = l = new(); if (!l.Contains(w)) l.Add(w); }
  bool Ok(object o, out string n) { n = ""; try { switch (o) { case FieldReference f: n = "FIELD " + f.FullName; return f.Resolve() != null; case MethodReference me: n = "METHOD " + me.FullName; return me.DeclaringType is ArrayType || me.Resolve() != null; case TypeReference ty: n = "TYPE " + ty.FullName; return ty.IsGenericParameter || ty.Resolve() != null; } } catch (Exception e) { n += " !" + e.GetType().Name; return false; } return true; }
  foreach (var ty in All(m.Types)) { if (ty.BaseType != null && !Ok(ty.BaseType, out var n)) B(n, ty.FullName);
   foreach (var me in ty.Methods) {
    if (me.IsVirtual && !me.IsNewSlot) { var b = ty.BaseType?.Resolve(); bool f = false; while (b != null) { var bm = b.Methods.FirstOrDefault(z => z.IsVirtual && z.Name == me.Name && z.Parameters.Count == me.Parameters.Count && z.Parameters.Zip(me.Parameters).All(q => q.First.ParameterType.FullName == q.Second.ParameterType.FullName || q.First.ParameterType.ContainsGenericParameter)); if (bm != null) { f = true; if (bm.ReturnType.FullName != me.ReturnType.FullName && !bm.ReturnType.ContainsGenericParameter) B("OVERRIDE RETURN TYPE " + bm.FullName, me.FullName); if (bm.IsPublic && !me.IsPublic || bm.IsFinal) B("OVERRIDE ACCESS " + bm.FullName, me.FullName); break; } b = b.BaseType?.Resolve(); } if (!f && ty.BaseType?.Resolve() != null) B("OVERRIDE MISSING " + me.Name + "(" + string.Join(",", me.Parameters.Select(z => z.ParameterType.Name)) + ") in " + ty.BaseType.FullName, me.FullName); }
    if (!me.HasBody) continue; foreach (var v in me.Body.Variables) if (!Ok(v.VariableType is ByReferenceType br ? br.ElementType : v.VariableType, out var nv)) B(nv, me.FullName);
    foreach (var i in me.Body.Instructions) if (i.Operand is MemberReference mr && !Ok(mr, out var n2)) B(n2, me.FullName); } }
  Console.WriteLine("## " + Path.GetFileName(file) + ": " + bad.Count + " broken references"); foreach (var k in bad.OrderByDescending(z => z.Value.Count)) Console.WriteLine(k.Value.Count + "x " + k.Key + "   <- " + string.Join(" | ", k.Value.Take(2).Select(z => z.Length > 90 ? z[..90] : z))); }

 // reference copy with everything public, for mods that touch private game members
 static readonly HashSet<string> Skip = new() { "Terraria.WorldBuilding.GenPass.ApplyPass", "Terraria.WorldBuilding.GenPass.Enabled", "Terraria.Main.OnResolutionChanged", "Terraria.Main.OnTickForThirdPartySoftwareOnly", "Terraria.ModLoader.ModType`2.CloneNewInstances", "Terraria.ModLoader.ModType.InitTemplateInstance", "Terraria.ModLoader.ModType.Register", "Terraria.ModLoader.ModType.ValidateType", "Terraria.UI.UIElement.DrawChildren", "Terraria.UI.UIElement.DrawSelf" };
 static void Publicize(string i, string o) {
  var r = new DefaultAssemblyResolver(); foreach (var d in LibDirs()) r.AddSearchDirectory(d); var m = ModuleDefinition.ReadModule(i, new ReaderParameters { AssemblyResolver = r });
  static IEnumerable<TypeDefinition> All(TypeDefinition t) { yield return t; foreach (var n in t.NestedTypes) foreach (var x in All(n)) yield return x; }
  foreach (var t in m.Types.SelectMany(All)) { if (t.Name.StartsWith("<")) continue; if (t.IsNested) t.IsNestedPublic = true; else t.IsPublic = true; var ev = t.Events.Select(e => e.Name).ToHashSet();
   foreach (var f in t.Fields) if (!f.Name.StartsWith("<") && !ev.Contains(f.Name) && !Skip.Contains(t.FullName + "." + f.Name)) f.IsPublic = true;
   foreach (var d in t.Methods) { if (d.Name.StartsWith("<") || d.IsConstructor && d.IsStatic || d.HasOverrides && d.IsPrivate) continue; var n = d.Name; if ((d.IsGetter || d.IsSetter || d.IsAddOn || d.IsRemoveOn) && n.IndexOf('_') > 0) n = n[(n.IndexOf('_') + 1)..]; if (d.IsVirtual && !d.IsPublic && !d.IsNewSlot && !d.IsAssembly && Overrides(d)) continue; if (!Skip.Contains(t.FullName + "." + n)) d.IsPublic = true; } }
  m.Write(o); Console.WriteLine("public copy: " + o); }
 static bool Overrides(MethodDefinition d) => Skip.Any(s => s.EndsWith("." + d.Name)); // an override must keep the access of the method it overrides
}
static class Dec {
 public static void Run(string[] a, IEnumerable<string> dirs) { // <dll> <out|-> [Type[::Method] ...]
  var s = new ICSharpCode.Decompiler.DecompilerSettings(ICSharpCode.Decompiler.CSharp.LanguageVersion.Latest) { ThrowOnAssemblyResolveErrors = false }; var r = new ICSharpCode.Decompiler.Metadata.UniversalAssemblyResolver(a[0], false, ".NETCoreApp,Version=v10.0"); foreach (var d in dirs) r.AddSearchDirectory(d);
  var x = new ICSharpCode.Decompiler.CSharp.CSharpDecompiler(a[0], r, s); var o = a[1] == "-" ? Console.Out : new StreamWriter(a[1]);
  if (a.Length == 2) { // whole module: one decompiler per thread, types written in their original order
   var types = x.TypeSystem.MainModule.TopLevelTypeDefinitions.Select(y => y.FullTypeName).ToArray(); var text = new string[types.Length];
   System.Threading.Tasks.Parallel.For(0, types.Length, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, () => new ICSharpCode.Decompiler.CSharp.CSharpDecompiler(a[0], r, s), (i, _, d) => { try { text[i] = d.DecompileTypeAsString(types[i]); } catch (Exception e) { text[i] = "// could not decompile " + types[i] + ": " + e.Message; } return d; }, _ => { });
   foreach (var t in text) o.WriteLine(t); } else foreach (var q in a.Skip(2)) { var p = q.Split("::"); var ty = x.TypeSystem.MainModule.TypeDefinitions.FirstOrDefault(y => y.ReflectionName == p[0] || y.FullName == p[0]); if (ty == null) { o.WriteLine("// no type " + q); continue; } if (p.Length == 1) o.WriteLine(x.DecompileTypeAsString(ty.FullTypeName)); else foreach (var m in ty.Members.Where(y => y.Name == p[1])) o.WriteLine(x.DecompileAsString(m.MetadataToken)); } o.Flush(); }
}
