using BinaryVibrance.Kaldra.Backend.DirectX12;
using BinaryVibrance.Kaldra.Backend.Vulkan;
using BinaryVibrance.Kaldra.Core.Hosting;
using Kaldra.Gallery.Demos;

namespace BinaryVibrance.Kaldra.Tests;

/// <summary>
/// In-process golden-image regression: renders the tracked <see cref="DemoGallery"/> demos offscreen (no window,
/// no capture tooling) and diffs each against a committed baseline under <c>Goldens/</c>. GPU-gated — SKIPPED when
/// no Vulkan backend is usable on this box (the baselines are Vulkan captures; DirectX12 is covered by
/// <see cref="GalleryParityTests"/>). Set <c>KALDRA_GOLDEN_UPDATE</c> to regenerate the committed baselines from a
/// fresh render instead of comparing (the in-process replacement for <c>tools/golden.ps1 -Update</c>).
/// </summary>
[NotInParallel] // one GPU engine at a time
public class GalleryGoldenTests
{
	// A captured frame may differ from its baseline by a hair (driver rounding); a real regression moves many
	// pixels. Flag a pixel if any channel differs by > 4/255, and fail only if > 0.5% of pixels are flagged.
	private const int PerChannelTolerance = 4;
	private const double MaxFailedFraction = 0.005;

	[Test]
	public void Golden_demos_match_committed_baselines()
	{
		var vulkan = Backends.Available.FirstOrDefault(e => e.Name == "Vulkan")
			?? throw new TUnit.Core.Exceptions.SkipTestException("No Vulkan backend is available on this box — the golden baselines are Vulkan captures.");

		if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("KALDRA_GOLDEN_UPDATE")))
		{
			Directory.CreateDirectory(SourceGoldensDir);
			foreach (var (name, factory) in TrackedDemos.All)
			{
				// Regenerate the committed baseline in the source tree (RequestCapture is the PNG encoder).
				var srcPath = Path.Combine(SourceGoldensDir, name + ".png");
				if (!GalleryCapture.TryRender(vulkan, factory, srcPath))
					throw new InvalidOperationException($"{name}: did not render on Vulkan (techniques unsupported?).");
				Console.WriteLine($"[golden] regenerated {srcPath}");
			}
			throw new TUnit.Core.Exceptions.SkipTestException($"KALDRA_GOLDEN_UPDATE set — regenerated {TrackedDemos.All.Length} baselines in {SourceGoldensDir} instead of comparing.");
		}

		var failures = CompareWithBaselines(vulkan);
		failures.ShouldBeEmpty("Gallery golden-image regressions detected:\n  " + string.Join("\n  ", failures));
	}

	/// <summary>
	/// Metal against the same baselines, so it holds to Vulkan's pictures by the same tolerance as DirectX 12 does in
	/// <see cref="GalleryParityTests"/>. A Mac has no Vulkan to compare with directly; the baselines are its captures.
	/// </summary>
	[Test]
	public void Metal_renders_match_the_Vulkan_baselines()
	{
		var metal = Backends.Available.FirstOrDefault(e => e.Name == "Metal")
			?? throw new TUnit.Core.Exceptions.SkipTestException("No Metal backend is available on this box: it runs on an Apple system.");

		var failures = CompareWithBaselines(metal);
		failures.ShouldBeEmpty("Metal renders that differ from the Vulkan baselines:\n  " + string.Join("\n  ", failures));
	}

	// Render each tracked demo on the backend and diff it against its committed baseline; one line per demo that differs.
	private static List<string> CompareWithBaselines(IRenderBackend backend)
	{
		var failures = new List<string>();
		foreach (var (name, factory) in TrackedDemos.All)
		{
			var baselinePath = Path.Combine(OutputGoldensDir, name + ".png");
			if (!File.Exists(baselinePath))
			{
				failures.Add($"{name}: no committed baseline (looked in {baselinePath})");
				continue;
			}

			var capturePath = Path.Combine(Path.GetTempPath(), $"kaldra-golden-{backend.Name}-{name}-{Guid.NewGuid():N}.png");
			try
			{
				if (!GalleryCapture.TryRender(backend, factory, capturePath))
				{
					failures.Add($"{name}: did not render on {backend.Name} (techniques unsupported?)");
					continue;
				}

				var (bw, bh, baseline) = PngReader.Read(baselinePath);
				var (cw, ch, capture) = PngReader.Read(capturePath);
				if (bw != cw || bh != ch)
				{
					failures.Add($"{name}: size {cw}x{ch} != baseline {bw}x{bh}");
					continue;
				}

				var diff = ImageComparison.Compare(bw, bh, baseline, capture, PerChannelTolerance);
				if (diff.FailedFraction > MaxFailedFraction)
					failures.Add($"{name}: {diff}");
			}
			catch (Exception e) when (e is not TUnit.Core.Exceptions.SkipTestException)
			{
				failures.Add($"{name}: threw {e.GetType().Name}: {e.Message}");
			}
			finally
			{
				KeepForInspection(backend, name, capturePath);
				if (File.Exists(capturePath))
					File.Delete(capturePath);
			}
		}
		return failures;
	}

	// With KALDRA_GOLDEN_KEEP set to a directory, each capture is copied there as <backend>-<demo>.png, for a CI run to keep.
	private static void KeepForInspection(IRenderBackend backend, string name, string capturePath)
	{
		var keep = Environment.GetEnvironmentVariable("KALDRA_GOLDEN_KEEP");
		if (string.IsNullOrEmpty(keep) || !File.Exists(capturePath))
			return;
		Directory.CreateDirectory(keep);
		File.Copy(capturePath, Path.Combine(keep, $"{backend.Name}-{name}.png"), overwrite: true);
	}

	// Committed baselines, copied beside the test assembly as Content — compared against here.
	private static string OutputGoldensDir => Path.Combine(AppContext.BaseDirectory, "Goldens");

	// The source-tree Goldens/ (bin/<config>/net11.0 → up three → the project dir), where UPDATE writes so a
	// regenerated baseline is what gets committed and re-copied to the output on the next build.
	private static string SourceGoldensDir => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Goldens"));
}
