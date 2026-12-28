// Test helper for mod updates. NEVER ship this. It opens a copy of a world in a separate save folder, exercises every
// item, projectile, NPC, shader and method of the mods named in modcheck.txt, takes screenshots and writes modcheck_report.txt.
// modcheck.txt: line 1 = mod names (comma separated), line 2 = steps out of: fx,jit,inv,use,proj,npc,special,idle
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.IO;
using Terraria.ModLoader;
using Terraria.UI;

namespace ModCheck;

public class ModCheck : Mod { }

public partial class Check : ModSystem
{
	public const BindingFlags F = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.FlattenHierarchy;
	static readonly List<string> log = new();
	static string[] names, steps;
	static List<Mod> mods;
	static HashSet<Assembly> code;
	static int menu, t;
	static bool started;
	static string context = "load", shot;
	static IEnumerator<int> run;
	static int wait;
	public static bool useItem, hoverSlots;
	static int hover;
	static readonly Dictionary<string, (int n, string ctx)> exc = new();
	[ThreadStatic] static bool busy;

	public static void L(string s) { log.Add(s); File.WriteAllLines(Path.Combine(Main.SavePath, "modcheck_report.txt"), log); }
	public static void Try(string n, Func<string> f) { try { L(n + ": " + f()); } catch (Exception e) { L(n + ": FAIL " + (e.InnerException ?? e)); } }
	public static object Get(object o, string n)
	{
		var ty = o as Type ?? o.GetType(); var tgt = o is Type ? null : o;
		for (var b = ty; b != null; b = b.BaseType) {
			if (b.GetField(n, F) is { } f) return f.GetValue(tgt);
			if (b.GetProperty(n, F) is { } p) return p.GetValue(tgt);
		}
		throw new Exception("no " + n + " in " + ty);
	}
	public static void Set(object o, string n, object v)
	{
		var ty = o as Type ?? o.GetType(); var tgt = o is Type ? null : o;
		for (var b = ty; b != null; b = b.BaseType) {
			if (b.GetField(n, F) is { } f) { f.SetValue(tgt, v); return; }
			if (b.GetProperty(n, F) is { } p) { p.SetValue(tgt, v); return; }
		}
		throw new Exception("no " + n + " in " + ty);
	}
	public static Type T(string mod, string type) => ModLoader.GetMod(mod).Code.GetTypes().First(x => x.Name == type || x.FullName == type);

	public override void Load()
	{
		if (Main.dedServ) return;
		var cfg = File.ReadAllLines(Path.Combine(Main.SavePath, "modcheck.txt"));
		names = cfg[0].Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
		steps = cfg[1].Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
		AppDomain.CurrentDomain.FirstChanceException += (_, e) => {
			if (busy) return;
			busy = true;
			try {
				var frames = new StackTrace(1, false).GetFrames().Select(q => q.GetMethod()).Where(q => q != null).ToList();
				if (code == null) return;
				var hit = frames.FirstOrDefault(q => q.DeclaringType != null && code.Contains(q.DeclaringType.Assembly));
				if (hit == null) return;
				string k = e.Exception.GetType().Name + ": " + e.Exception.Message.Split('\n')[0] + " @ " + string.Join(" < ", frames.Where(q => q.DeclaringType?.Namespace?.StartsWith("System") != true && q.DeclaringType?.Assembly != typeof(Check).Assembly).Take(6).Select(q => (q.DeclaringType?.Name ?? "") + "." + q.Name));
				lock (exc) exc[k] = exc.TryGetValue(k, out var o) ? (o.n + 1, o.ctx) : (1, context);
			}
			catch { }
			finally { busy = false; }
		};
		Main.OnPostDraw += TakeShot;
		// single player pauses while its window is in the background; several test windows run side by side
		On_Main.DoUpdate += (On_Main.orig_DoUpdate o, Main self, ref GameTime gt) => { uint before = Main.GameUpdateCount; double acc = Main.UpdateTimeAccumulator; o(self, ref gt); if (Main.gamePaused && !Main.gameMenu && t > 60 && Main.UpdateTimeAccumulator < acc + 1E-9) PostUpdateEverything(); }; // a window that pauses the game must not stop the test
		On_FocusHelper.UpdateFocus += (On_FocusHelper.orig_UpdateFocus o, out bool pause) => { o(out pause); pause = false; FocusHelper.IsSelectedApplication = true; };
		On_Main.CanPauseGame += _ => false;
		int draws = 0, updates = 0; On_Main.DoDraw += (o, s, g) => { draws++; o(s, g); }; On_Main.DoUpdate += (On_Main.orig_DoUpdate o, Main s, ref GameTime g) => { updates++; o(s, ref g); };
		new System.Threading.Thread(() => { int last = -1; while (true) { System.Threading.Thread.Sleep(8000); if (started && t == last) File.AppendAllText(Path.Combine(Main.SavePath, "modcheck_stuck.txt"), $"{DateTime.Now:T} no world update for 8 s: ticks {t}, draws {draws}, updates {updates}, menu {Main.gameMenu} mode {Main.menuMode}, paused {Main.gamePaused}, active {Main.instance.IsActive}, focus {FocusHelper.IsSelectedApplication}, inFancyUI {Main.inFancyUI}, step {context}\n"); last = t; } }) { IsBackground = true }.Start();
		On_Main.DrawMenu += (orig, self, gt) => {
			orig(self, gt);
			Main.musicVolume = Main.soundVolume = Main.ambientVolume = 0f;
			if (Main.menuMode != 0 || (bool)Get(typeof(ModLoader), "isLoading")) { return; }
			if (++menu == 30 && steps.Contains("fx")) Try("shaders", Fx);
			if (menu == 60 && !started) { started = true; Try("start", Start); }
		};
		On_Main.DrawInventory += (orig, self) => {
			orig(self);
			if (!hoverSlots) return;
			int slot = 10 + hover++ % 40;
			var inv = Main.LocalPlayer.inventory;
			if (!inv[slot].IsAir) ItemSlot.MouseHover(inv, ItemSlot.Context.InventoryItem, slot);
		};
	}
	public override void PostSetupContent() { if (Main.dedServ) return; mods = names.Select(ModLoader.GetMod).ToList(); code = mods.Select(m => m.Code).ToHashSet(); }

	static string Start()
	{
		L("mods: " + string.Join(", ", ModLoader.Mods.Select(m => m.Name + " " + m.Version)));
		if (Terraria.Social.SocialAPI.Cloud != null) Terraria.Social.SocialAPI.Cloud.EnabledByDefault = false;
		var mine = Path.Combine(Main.SavePath, "Players", "Copy.plr"); // a copy of a real character, if one was put there
		if (!File.Exists(mine)) mine = PlayerFileData.CreateAndSave(new Player { name = "Probe" }).Path;
		Main.SelectPlayer(Player.LoadPlayer(mine, false));
		Main.ActiveWorldFileData = WorldFile.GetAllMetadata(Path.Combine(Main.SavePath, "Worlds", "Copy.wld"), false);
		WorldGen.playWorld();
		return "ok";
	}

	// Every compiled shader x every pass x every blend mode. Shaders made for a custom vertex buffer fail here without being broken.
	static string Fx()
	{
		var g = Main.instance.GraphicsDevice; var sb = Main.spriteBatch; var bad = new List<string>(); int ok = 0;
		using var rt = new RenderTarget2D(g, 64, 64, false, g.PresentationParameters.BackBufferFormat, DepthFormat.None);
		using var px = new Texture2D(g, 1, 1); px.SetData(new[] { Color.White });
		var old = g.GetRenderTargets();
		foreach (var m in mods) foreach (var file in m.GetFileNames()) {
			string ext = Path.GetExtension(file);
			if (ext != ".fxc" && (ext != ".xnb" || !Encoding.Latin1.GetString(m.GetFileBytes(file)).Contains("EffectReader"))) continue;
			string n = m.Name + "/" + file[..^4]; Effect e;
			try { e = ModContent.Request<Effect>(n, ReLogic.Content.AssetRequestMode.ImmediateLoad).Value; } catch (Exception x) { bad.Add(n + " LOAD " + x.Message.Split('\n')[0]); continue; }
			foreach (var tech in e.Techniques) { e.CurrentTechnique = tech; foreach (var pass in tech.Passes) foreach (var (bn, bs) in new[] { ("alpha", BlendState.AlphaBlend), ("nonpre", BlendState.NonPremultiplied), ("add", BlendState.Additive), ("opaque", BlendState.Opaque) }) {
				g.SetRenderTarget(rt); sb.Begin(SpriteSortMode.Immediate, bs);
				try { for (int i = 1; i < 4; i++) g.Textures[i] = px; pass.Apply(); sb.Draw(px, new Rectangle(0, 0, 64, 64), Color.White); ok++; } catch (Exception x) { if (bn == "alpha") bad.Add(n + ":" + pass.Name + " " + x.Message.Split('\n')[0]); }
				try { sb.End(); } catch { }
			} }
		}
		g.SetRenderTargets(old);
		return ok + " ok, " + bad.Count + " bad\n  " + string.Join("\n  ", bad.Take(80));
	}

	// Compiles every method, which finds each call to a game method or field that no longer exists.
	static string Jit(Mod mod)
	{
		int n = 0; var bad = new List<string>(); const BindingFlags f = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;
		foreach (var ty in mod.Code.GetTypes()) {
			if (ty.ContainsGenericParameters) continue;
			foreach (var m in ty.GetMethods(f).Cast<MethodBase>().Concat(ty.GetConstructors(f))) {
				if (m.IsAbstract || m.ContainsGenericParameters || m.GetMethodBody() == null) continue;
				n++;
				try { RuntimeHelpers.PrepareMethod(m.MethodHandle); } catch (Exception e) { bad.Add(ty.FullName + "." + m.Name + ": " + e.Message.Split('\n')[0]); }
			}
		}
		return (bad.Count == 0 ? "PASS " : "FAIL ") + n + " methods, " + bad.Count + " bad " + string.Join("; ", bad.Take(25));
	}

	static IEnumerable<int> Run()
	{
		var p = Main.LocalPlayer;
		L("in world"); yield return 20; Main.dayTime = true; Main.time = 27000;
		p.GetType(); var home = p.position;
		foreach (string step in steps) {
			string s = step.Split((char)58)[0]; int part = 0, of = 1; if (step.Contains(":")) { var q = step.Split((char)58)[1].Split((char)47); part = int.Parse(q[0]); of = int.Parse(q[1]); }
			context = s;
			if (s == "jit") foreach (var m in mods) { Try("jit " + m.Name, () => Jit(m)); yield return 1; }
			if (s == "inv") {
				var items = mods.SelectMany(m => m.GetContent<ModItem>()).ToList(); L("items: " + items.Count);
				for (int i = 0; i < items.Count; i += 40) {
					Main.playerInventory = true; hoverSlots = true; hover = 0;
					for (int k = 0; k < 40; k++) p.inventory[10 + k] = i + k < items.Count ? new Item(items[i + k].Type) : new Item();
					yield return 44; shot = "inv" + i / 40; yield return 3;
				}
				for (int k = 0; k < 50; k++) p.inventory[k] = new Item();
				hoverSlots = false; Main.playerInventory = false; yield return 2;
			}
			if (s is "use" or "useheavy") {
				int c = 0;
				foreach (var it in mods.SelectMany(m => m.GetContent<ModItem>()).Where(q => q.Item.useStyle != 0 && Heavy(q.Name) == (s == "useheavy")).Where((_, i) => i % of == part).ToList()) {
					context = "use " + it.Name; p.inventory[0] = new Item(it.Type) { stack = 1 }; p.selectedItemState.Select(0); p.position = home; p.velocity = Vector2.Zero; p.itemAnimation = p.itemTime = 0;
					useItem = true; yield return 32; if (c++ % 4 == 0) { shot = "use_" + it.Name; } yield return 3; useItem = false; yield return 3;
					Clear();
				}
				p.inventory[0] = new Item(); L("used " + c + " items"); p.position = home;
			}
			if (s is "proj" or "projheavy") {
				int c = 0;
				foreach (var pr in mods.SelectMany(m => m.GetContent<ModProjectile>()).Where(q => Heavy(q.Name) == (s == "projheavy")).Where((_, i) => i % of == part).ToList()) {
					context = "proj " + pr.Name; c++;
					Projectile.NewProjectile(null, p.Center + new Vector2(-120, -140), new Vector2(3, 0), pr.Type, 10, 1f, Main.myPlayer);
					yield return 18; if (c % 5 == 0) shot = "proj_" + pr.Name; yield return 3; Clear();
				}
				L("spawned " + c + " projectiles"); p.position = home;
			}
			if (s == "npc") foreach (var n in mods.SelectMany(m => m.GetContent<ModNPC>()).Where((_, i) => i % of == part).ToList()) {
				context = "npc " + n.Name; int id = -1;
				Try("npc " + n.Name, () => { id = NPC.NewNPC(null, (int)p.Center.X + 200, (int)p.Center.Y - 80, n.Type); Main.npc[id].target = Main.myPlayer; return "spawned " + n.NPC.FullName; });
				for (int k = 0; k < 4; k++) { yield return 90; shot = "npc_" + n.Name + k; yield return 2; }
				L("  after 6 s: active " + Main.npc[id].active + " type ok " + (Main.npc[id].type == n.Type)); Clear(); p.position = home; yield return 5; Main.dayTime = !Main.dayTime; Main.time = 5000;
			}
			if (s == "all") foreach (int w in Together()) yield return w;
			if (s == "special") foreach (int w in Special()) yield return w;
			if (s == "new") foreach (int w in NewItems()) yield return w;
			if (s == "newuse") foreach (int w in NewUse(part, of)) yield return w;
			if (s == "bags") foreach (int w in Bags()) yield return w;
			if (s == "mine") foreach (int w in Mine(part, of)) yield return w;
			if (s == "boss") foreach (int w in Bosses(part, of)) yield return w;
			if (s == "events") foreach (int w in Events()) yield return w;
			if (s == "reload") foreach (int w in Reload()) yield return w;
			if (s == "counter") foreach (int w in Counter()) yield return w;
			if (s == "fargo") foreach (int w in FargoRecipes()) yield return w;
			if (s == "idle") yield return 300;
		}
		context = "end"; Exceptions(true);
		L("finished"); yield return 5; Process.GetCurrentProcess().Kill();
	}
	static void Exceptions(bool final) { lock (exc) { string s = "exceptions touching the mods: " + exc.Count + "\n  " + string.Join("\n  ", exc.OrderByDescending(q => q.Value.n).Take(80).Select(q => q.Value.n + "x [" + q.Value.ctx + "] " + q.Key)); if (final) L(s); else File.WriteAllText(Path.Combine(Main.SavePath, "modcheck_exceptions.txt"), s + "\n(so far, at step " + context + ")\n"); } }
	static bool Heavy(string n) => n.Contains("Supreme") || n.Contains("Nuke"); // change the whole world at once, need much more time
	static void Clear() { foreach (var q in Main.projectile) q.active = false; foreach (var q in Main.npc) if (!q.townNPC) q.active = false; }

	public override void PostUpdateEverything()
	{
		if (Main.dedServ) return;
		var p = Main.LocalPlayer; p.statLife = p.statLifeMax2; p.statMana = p.statManaMax2; p.immune = true; p.immuneTime = 60; p.dead = false;
		run ??= Run().GetEnumerator(); if (++t % 120 == 0) Exceptions(false);
		if (wait-- > 0) return;
		try { wait = run.MoveNext() ? run.Current - 1 : 9999; } catch (Exception e) { L("STEP FAIL [" + context + "] " + e); wait = 1; run = Rest(run); }
	}
	static IEnumerator<int> Rest(IEnumerator<int> _) { lock (exc) L("exceptions so far: " + string.Join("\n  ", exc.Take(40).Select(q => q.Value.n + "x [" + q.Value.ctx + "] " + q.Key))); yield return 5; Process.GetCurrentProcess().Kill(); }

	static void TakeShot(GameTime _)
	{
		if (shot == null || Main.gameMenu) return;
		string n = shot; shot = null;
		try {
			var g = Main.instance.GraphicsDevice; int w = g.PresentationParameters.BackBufferWidth, h = g.PresentationParameters.BackBufferHeight;
			var c = new Color[w * h]; g.GetBackBufferData(c); for (int i = 0; i < c.Length; i++) c[i].A = 255;
			using var x = new Texture2D(g, w, h); x.SetData(c);
			using var f = File.Create(Path.Combine(Main.SavePath, "shot_" + n + ".png")); x.SaveAsPng(f, w, h);
		}
		catch (Exception e) { L("screenshot " + n + ": " + e.Message); }
	}
}

public class CheckPlayer : ModPlayer
{
	public override void SetControls()
	{
		if (!Check.useItem) return;
		Player.controlUseItem = true; Main.mouseX = Main.screenWidth / 2 + 220; Main.mouseY = Main.screenHeight / 2 - 60;
	}
}
