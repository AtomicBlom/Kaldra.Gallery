using BinaryVibrance.Kaldra.Core.Hosting;
using Kaldra.Gallery.Demos;

namespace Kaldra.Gallery;

/// <summary>
/// The demo roster shared by every host: the ordered set of <see cref="IDemo"/>s the desktop sandbox and the
/// in-process tests both draw from. Keeping the roster here (not in a host) is what lets the sandbox exe and the test
/// project run the exact same gallery, so a demo can never render in one and not the other. A UI demo's own page comes
/// with the demo (<see cref="IDemo.OverlayContent"/>), so every host shows the same tree.
/// </summary>
internal static class DemoGallery
{
	/// <summary>
	/// Register every demo's techniques (idempotent across demos that share one) and return those that came up —
	/// skipping any whose shaders don't cross-compile on this backend/toolchain (e.g. a fragment stage with no
	/// DirectX12 DXIL on some RID): <see cref="IDemo.DefineTechniques"/> throws <see cref="NotSupportedException"/>
	/// for the missing stage, so that demo is dropped from the gallery rather than crashing the whole harness (the
	/// same spirit as the SetGraph-time capability guards). Eager and cheap — no async asset I/O; each demo's
	/// actual preload + graph build happens lazily, the first time it is viewed.
	/// </summary>
	public static IReadOnlyList<IDemo> Build(IEngine engine)
	{
		IDemo[] all =
		[
			new SpikeDemo(),
			new CubeLightingDemo(),
			new UIInteractiveDemo(),
			new UIGroupOpacityDemo(),
			new VectorPrimsDemo(),
			new VectorUIDemo(),
			new UILiveTextureDemo(),
			new ShadowsDemo(),
			new SsaoDemo(),
			new TonemappingDemo(),
			new BloomDemo(),
			new ParticlesDemo(),
			new StorageScatterDemo(),
			new MsaaDemo(),
			new HighlightingDemo(),
			new InstancingDemo(),
			new InstancingDemo(uploadOnce: true),
			new ScaleDemo(),
			new SpritesDemo(),
			new Lighting2DDemo(),
			new SpriteAnimationDemo(),
			new TilemapDemo(),
			new ParallaxDemo(),
			new Debug2DDemo(),
			new PixelArtDemo(),
			new FullReferenceDemo(),
			new NormalMappingDemo(),
			new GltfDemo(),
			new MaterialParametersDemo(),
			new InWorldUIDemo(),
			new SkinningDemo(),
			new CascadedShadowsDemo(),
			new SkyDayNightDemo(),
			new FoliageDemo(),
			new ToonDemo(),
			new StylizedDemo(),
			new NightGladeDemo(),
			new RuinsDemo(),
			new PixelArtCastleDemo(),
		];

		var live = new List<IDemo>();
		foreach (var demo in all)
		{
			try
			{
				demo.DefineTechniques(engine);
				live.Add(demo);
			}
			catch (ShaderAssetMissingException ex)
			{
				Console.WriteLine($"[kaldra] skipping demo '{demo.Name}' — {ex.Message}");
			}
		}
		return live;
	}

	/// <summary>
	/// The index of the demo a <c>--demo</c> value names, or -1 (having said why on standard error) when it names none:
	/// a 0-based index wins; then an exact case-insensitive name, so "Bloom" picks "Bloom" even if another name contains
	/// it; then a unique case-insensitive substring. An ambiguous or unmatched value lists the demos. Null is the first.
	/// </summary>
	internal static int ResolveDemoIndex(IReadOnlyList<IDemo> demos, string? query)
	{
		if (query is null)
			return 0;

		// An explicit numeric index wins, bounds-checked.
		if (int.TryParse(query, out var index))
		{
			if (index >= 0 && index < demos.Count)
				return index;
			Console.Error.WriteLine($"[kaldra] --demo index {index} is out of range (0..{demos.Count - 1}).");
			return -1;
		}

		// Exact name beats substring, so an exactly-typed name is never ambiguous against a longer one.
		for (var i = 0; i < demos.Count; i++)
			if (string.Equals(demos[i].Name, query, StringComparison.OrdinalIgnoreCase))
				return i;

		// Otherwise a unique case-insensitive substring match.
		var matches = new List<int>();
		for (var i = 0; i < demos.Count; i++)
			if (demos[i].Name.Contains(query, StringComparison.OrdinalIgnoreCase))
				matches.Add(i);

		if (matches.Count == 1)
			return matches[0];
		if (matches.Count == 0)
			Console.Error.WriteLine($"[kaldra] --demo '{query}' matched no demo. Available: {string.Join(", ", demos.Select(d => d.Name))}.");
		else
			Console.Error.WriteLine($"[kaldra] --demo '{query}' is ambiguous — matched: {string.Join(", ", matches.Select(i => demos[i].Name))}. Be more specific.");
		return -1;
	}
}
