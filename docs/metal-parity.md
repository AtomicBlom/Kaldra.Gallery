# Metal against the goldens

How the Metal backend is held to the gallery's golden images, and why it is compared with the committed Vulkan
baselines rather than with a Vulkan render.

## Why the baselines

`GalleryParityTests` renders each demo on Vulkan and on DirectX 12 in one process, on one GPU, and diffs the two
frames. Metal can't join it: the backend registers only on an Apple system, and a Mac has no Vulkan. So
`GalleryGoldenTests.Metal_renders_match_the_Vulkan_baselines` renders each tracked demo on Metal and diffs it with the
committed baselines under `Kaldra.Gallery.Tests/Goldens/`, which are Vulkan captures.

That compares across GPUs as well as across APIs. The baselines are GPU-specific (`CLAUDE.md`): they are one machine's
Vulkan captures, and another GPU's rasterization and filtering differ from them along edges even on Vulkan. So:

- A difference here can be the GPU's rather than Metal's. Before putting one down to Metal, check whether Vulkan on a
  GPU other than the baselines' misses the same baseline.
- Regenerating the baselines (`tools/golden.ps1 -Update`) on another machine moves Metal's results too.

## The bar

The golden test's own: a pixel fails if **any** channel differs by more than 4/255, and the frame fails if more than
**0.5%** of its pixels do (`ImageComparison.Compare`). It is not loosened for Metal. A demo Metal doesn't match is
excluded **by name** (`MetalExcluded`), as [WebGPU's](webgpu-parity.md) are, rather than the bar widened, which would
hide it getting worse and stop the rest from catching anything. Each exclusion names a GitHub issue, which records its
numbers and what is known of why, and closes when the demo comes back.

The excluded demos are still rendered and diffed. Each run prints their numbers beside their issue
(`[golden] Metal, excluded: …`), so a run shows whether they have moved, and says when one matches its baseline and
can come back.

## Running it

On a Mac, with .NET 11 and a macOS build of slangc (Slang.Sdk carries slangc for Windows alone):

```
dotnet build Kaldra.Gallery.Tests -c Release -p:SlangCompiler=/path/to/slangc -p:KaldraEmitDxil=false
dotnet run --project Kaldra.Gallery.Tests -c Release --no-build -- --treenode-filter "/*/*/GalleryGoldenTests/*"
```

DXIL is off because it is signed with a Windows-only DXC, and DirectX 12 never registers on a Mac. Set
`KALDRA_GOLDEN_KEEP` to a directory to keep each capture there as `<backend>-<demo>.png`. Anywhere else the test
skips.

## In CI

`.github/workflows/metal.yml`, on a GitHub-hosted Mac, on every pull request and every push to master. It builds
against the engine's and Vysara's default branches, as the other workflows do; a run by hand can name another branch,
tag or commit of either. It runs the whole suite, so every GPU test that runs over `Backends.Available` runs on Metal,
and keeps the captures and the test report as the `gallery-metal` artifact.
