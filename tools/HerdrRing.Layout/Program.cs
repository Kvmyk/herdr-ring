using HerdrRing.Layout;

// Writes the ready-made ring into the plugin package. Run from the repository root after changing the ring.
var path = args.Length > 0 ? args[0] : Path.Combine("src", "HerdrRingPlugin", "package", "profiles", "DefaultProfile72.lp5");
ProfileLayout.Write(path);
Console.WriteLine($"Wrote {path}");
