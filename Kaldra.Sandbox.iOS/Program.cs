using BinaryVibrance.Kaldra.Core.Hosting;

using Foundation;

using Kaldra.Gallery.Hosting;

// The gallery's iOS entry point: runs GalleryApp, reading its models and textures from the app bundle. UIKit takes the
// process from here and never gives it back.
KaldraApplication.Run(new GalleryApp(ReadAsset), args);

// Called from the demos' loading threads as well as the main one; a bundle's files may be read from any thread.
static byte[] ReadAsset(string name) =>
	File.ReadAllBytes(Path.Combine(NSBundle.MainBundle.ResourcePath!, "GalleryAssets", name));
