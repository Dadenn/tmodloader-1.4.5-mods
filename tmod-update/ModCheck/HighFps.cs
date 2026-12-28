using System; using System.Collections.Generic; using System.Diagnostics; using System.Linq; using Microsoft.Xna.Framework; using Terraria; using Terraria.ID; using Terraria.Enums; using Terraria.ModLoader; using Terraria.Graphics.Light;
namespace ModCheck;
public partial class Check {
 struct Fr { public double t; public Vector2 pr, pl, it, dust; public uint tick; public float light; }
 static readonly List<Fr> fr = new(); static bool rec; static int rp, ri, rd; static Point rl; static readonly Stopwatch sw = Stopwatch.StartNew();
 static void Rec(GameTime _) { if (rec) fr.Add(new Fr { t = sw.Elapsed.TotalSeconds, pr = Main.projectile[rp].position, pl = Main.LocalPlayer.position, it = Main.item[ri].position, dust = Main.dust[rd].position, tick = Main.GameUpdateCount, light = Lighting.GetSubLight(new Vector2(rl.X * 16 + 8, rl.Y * 16 + 8)).X }); }
 static string Smooth(Func<Fr, Vector2> f, float perTick) { var a = fr.ToList(); int still = 0, n = 0; double worst = 0; for (int i = 1; i < a.Count; i++) { var d = (f(a[i]) - f(a[i - 1])).X; n++; if (Math.Abs(d) < 0.001) still++; worst = Math.Max(worst, Math.Abs(d - perTick * 60 * (a[i].t - a[i - 1].t))); } return n + " frames, " + still + " frames without movement, worst error " + worst.ToString("0.0") + "px"; }
 static string Rate() { var a = fr.ToList(); double s = a[^1].t - a[0].t; return "fps " + ((a.Count - 1) / s).ToString("0") + ", world ticks/s " + ((a[^1].tick - a[0].tick) / s).ToString("0"); }
 static IEnumerable<int> HighFps(Player p) {
  context = "highfps"; var ct = T("HighFPSSupport", "Config"); var c = Get(ct, "instance"); void Cfg(string n, object v) { Set(c, n, v); Call(c, "OnChanged"); }
  Main.OnPreDraw += Rec; var home = p.position; Main.dayTime = true;
  int gx = (int)p.Center.X / 16, gy = 120; for (int x = gx - 60; x < gx + 200; x++) for (int y = gy - 30; y < gy + 6; y++) { Main.tile[x, y].ClearEverything(); if (y >= gy) { var tl = Main.tile[x, y]; tl.HasTile = true; tl.TileType = TileID.Stone; } }
  p.Teleport(new Vector2(gx * 16, gy * 16 - 60), -1); yield return 60;
  foreach (var (on, name) in new[] { (false, "smoothing off"), (true, "smoothing on") }) {
   Cfg("motionInterpolation", on); Main.FrameSkipMode = FrameSkipMode.Off; yield return 30;
   rp = Projectile.NewProjectile(null, p.Center + new Vector2(-300, -200), new Vector2(3, 0), ProjectileID.WoodenArrowFriendly, 1, 0, p.whoAmI); Main.projectile[rp].aiStyle = 0; Main.projectile[rp].tileCollide = false; Main.projectile[rp].timeLeft = 600;
   ri = Item.NewItem(null, p.Center + new Vector2(200, -300), ItemID.Wood, 1); rd = Dust.NewDust(p.Center + new Vector2(-200, -150), 1, 1, DustID.Torch); Main.dust[rd].velocity = new Vector2(2, 0); Main.dust[rd].noGravity = true; Main.dust[rd].scale = 3; Main.dust[rd].fadeIn = 3;
   yield return 5; fr.Clear(); rec = true; for (int i = 0; i < 90; i++) { p.velocity = new Vector2(2.5f, 0); yield return 1; } rec = false;
   Try(name, () => Rate() + "\n   projectile: " + Smooth(q => q.pr, 3) + "\n   player: " + Smooth(q => q.pl, 2.5f) + "\n   item y moves on " + fr.Zip(fr.Skip(1)).Count(q => q.First.it.Y != q.Second.it.Y) + " of " + fr.Count + ", dust moves on " + fr.Zip(fr.Skip(1)).Count(q => q.First.dust.X != q.Second.dust.X)); Main.projectile[rp].active = false; }
  shot = "hf_play"; yield return 3;
  Main.FrameSkipMode = FrameSkipMode.On; yield return 10; Try("smoothing switches Frame Skip off", () => OK(Main.FrameSkipMode == FrameSkipMode.Off, "" + Main.FrameSkipMode));
  foreach (int lim in new[] { 90, 120 }) { Cfg("fpsLimit", lim); Cfg("limitFPS", true); yield return 40; fr.Clear(); rec = true; yield return 90; rec = false; Try("fps limit " + lim, Rate); } Cfg("limitFPS", false);
  foreach (int tr in new[] { 30, 120, 60 }) { Cfg("allowTickRateModification", tr != 60); Cfg("tickRate", tr); yield return 30; fr.Clear(); rec = true; yield return 90; rec = false; Try("tick rate " + tr, Rate); }
  foreach (LightMode m in new[] { LightMode.Color, LightMode.White, LightMode.Retro, LightMode.Trippy }) { Main.dayTime = false; Main.time = 16000; Lighting.Mode = m; rl = new Point((int)p.Center.X / 16 + 8, (int)p.Center.Y / 16 - 6); for (int i = 0; i < 40; i++) { Lighting.AddLight(rl.X, rl.Y, 1f, 0.8f, 0.5f); yield return 1; } fr.Clear(); rec = true; for (int i = 0; i < 60; i++) { Lighting.AddLight(rl.X, rl.Y, 1f, 0.8f, 0.5f); yield return 1; } rec = false; Try("light " + m, () => { float a = fr.Min(q => q.light), b = fr.Max(q => q.light); return OK(a > 0.6f, "min " + a + " max " + b); }); for (int i = 0; i < 20; i++) yield return 1; fr.Clear(); rec = true; yield return 5; rec = false; Try("  light goes away", () => OK(fr[^1].light < 0.5f, "" + fr[^1].light)); }
  Lighting.Mode = LightMode.Color; Main.raining = true; Main.maxRaining = Main.cloudAlpha = 0.9f; Main.rainTime = 9999; Main.dayTime = true; yield return 90; shot = "hf_rain"; yield return 3; Main.raining = false; Main.cloudAlpha = Main.maxRaining = 0;
  Main.playerInventory = true; for (int i = 0; i < 10; i++) p.inventory[20 + i] = new Item(ItemID.Wood, 999); yield return 40; shot = "hf_inv"; yield return 3; Main.playerInventory = false;
  Main.OnPreDraw -= Rec; p.Teleport(home, -1); yield return 20;
 }
}
