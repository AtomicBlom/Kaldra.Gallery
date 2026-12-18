# Metal against the goldens

How the Metal backend is held to the gallery's golden images, why it is compared with the committed Vulkan baselines
rather than with a Vulkan render, and what diverges today.

## Why the baselines

`GalleryParityTests` renders each demo on Vulkan and on DirectX 12 in one process, on one GPU, and diffs the two
frames. Metal can't join it: the backend registers only on an Apple system, and a Mac has no Vulkan. So
`GalleryGoldenTests.Metal_renders_match_the_Vulkan_baselines` renders each tracked demo on Metal and diffs it with the
committed baselines under `Kaldra.Gallery.Tests/Goldens/`, which are Vulkan captures.

That compares across GPUs as well as across APIs. The baselines are GPU-specific (`CLAUDE.md`): they are one machine's
Vulkan captures, and another GPU's rasterization and filtering differ from them along edges even on Vulkan. So:

- A difference here can be the GPU's rather than Metal's. Before putting one down to Metal, check whether Vulkan on a
  GPU other than the baselines' misses the same baseline.
- Regenerating the baselines (`tools/golden.ps1 -Update`) on another machine moves Metal's results too. Measure the
  table below again when that happens.

## The bar

The golden test's own: a pixel fails if **any** channel differs by more than 4/255, and the frame fails if more than
**0.5%** of its pixels do (`ImageComparison.Compare`). It is not loosened for Metal. A demo Metal doesn't match is
excluded **by name, with its numbers written down** (`MetalExcluded`), as [WebGPU's](webgpu-parity.md) are: a looser
bar would hide these getting worse and stop the rest from catching anything.

The excluded demos are still rendered and diffed. Each run prints their numbers beside the ones written down
(`[golden] Metal, excluded: …`), so a run shows whether they have moved, and says when one matches its baseline and
can come back.

## What diverges today

Metal measured on the GitHub-hosted Mac `metal.yml` runs on (the `xcode-27-arm64` image); Vulkan on an RTX 2080 Ti on
Windows. Both from the same sources (engine 52ea2d4, Vysara 78d110b), against the baselines as of 8fb3700.

| Demo | Metal | Vulkan, RTX 2080 Ti | |
|---|---|---|---|
| `Bloom`, `Particles`, `PixelArt`, `StylizedReference`, `VectorPrims`, `InWorldUI`, `VectorUI` | Pass | Pass | Enforced |
| `FullReference` | maxDiff 9, mean 0.229, 0.74% | maxDiff 9, mean 0.237, 0.74% | Excluded |
| `UIInteractive` | maxDiff 255, mean 16.232, 18.97% | maxDiff 255, mean 16.250, 18.97% | Excluded |
| `UIGroupOpacity` | maxDiff 188, mean 8.018, 14.22% | maxDiff 188, mean 7.992, 14.22% | Excluded |
| `UILiveTexture` | maxDiff 255, mean 76.655, 97.27% | maxDiff 255, mean 76.670, 97.27% | Excluded |

Vulkan on a second GPU misses each of the four baselines by as much as Metal does, so none of them is Metal's.

- **The three UI baselines are stale** on every backend. They come back once the baselines are regenerated, which is a
  change of its own.
- **FullReference** differs in thin lines along silhouettes and soft bands along large lighting edges: rasterization
  and filtering, which its baseline holds from its own GPU. It stays out while the baselines come from a GPU that draws
  those differently.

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
