❰ [Back to development](DEVELOPMENT.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Video decoders</h1>

</div>

A game can show [the engine's intro](../man/Exporting.md#show-the-engines-intro) when it starts. For that it needs two libraries that .NET does not have: [dav1d](https://code.videolan.org/videolan/dav1d) decodes the pictures and [Opus](https://opus-codec.org) the sound. We build both from their source once and publish the result as a release of the engine, so that people who make games need no extra programs. This page is for whoever publishes them.

| CONTENTS |
|---|
| [What belongs together](#what-belongs-together) |
| [Publish the package for Windows](#publish-the-package-for-windows) |
| [Add the package for the Mac](#add-the-package-for-the-mac) |
| [Take a new version](#take-a-new-version) |

***

## What belongs together

| Part | Where |
|---|---|
| The exact versions, with addresses and checksums | `VideoDecoderSources.cs` in `tools/Shvlchck.Cli/Videos` |
| How they are built | `VideoDecoderBuilder.cs`, run by `decoders --build` |
| The name of the release and the checksums of its packages | `VideoDecoderPackage.cs` |
| GitHub builds the packages for both systems | `.github/workflows/video-decoders.yml` |

A package has both libraries in two forms, one for exported games and one for development, and both licenses. `decoders` and `export` download it and use it only if its checksum is the one in `VideoDecoderPackage.cs`. So a package that was built again, with the same source, is another file and needs another checksum.

| Package | Checksum in the engine | Published |
|---|---|---|
| `video-decoders-1-win-x64.zip` | Yes, of the file that was built on 2026-12-30 | Not yet |
| `video-decoders-1-osx-arm64.zip` | Not yet. GitHub has to build it first | Not yet |

Until a package is published, `decoders --build` builds the libraries on your own computer. It downloads all tools that it needs into `artifacts/` and installs nothing. On Windows it needs the C++ tools that exports need too. On a Mac it needs CMake, and Python 3.10 or newer.

## Publish the package for Windows

The file is `artifacts/for-release/video-decoders-1-win-x64.zip` on the computer where it was built. Take exactly this one.

1. Open [a new release](https://github.com/SHVLCHCK/SHVLCHCK_ENGN/releases/new).
2. At **Choose a tag**, type `video-decoders-1` and choose **Create new tag**.
3. As the title, write `Video decoders 1`.
4. Drag the zip into the box for files, and wait until it is there.
5. Take the tick away from **Set as the latest release**, because this is not a version of the engine.
6. Press **Publish release**.

To see that it works, move the folder `artifacts/native/video-decoders` somewhere else and run this. It should download the package:

```sh
dotnet run --project tools/Shvlchck.Cli -- decoders
```

## Add the package for the Mac

1. On GitHub, open **Actions** and then the newest run of **Video decoders**. It starts by itself when a push to `development` changes how the decoders are built.
2. At the bottom of the page, download `video-decoders-1-osx-arm64.zip`.
3. In the log of **osx-arm64**, the last line of **Build the decoders** has the SHA-256. Write it into `MacOS` in `VideoDecoderPackage.cs`.
4. Open the release `video-decoders-1`, choose **Edit**, and add the zip.

If your browser unpacks downloads by itself, turn that off for this file, because a zip that was packed again has another checksum.

## Take a new version

1. Change the address and the checksum in `VideoDecoderSources.cs`. Take the checksum from the website of the makers.
2. Raise the number in `VideoDecoderPackage.Version`, because packages that people already have must stay as they are.
3. Run `decoders --build`, and the tests in `tests/Shvlchck.Videos.Tests`.
4. Write the new checksum of your package into `VideoDecoderPackage.cs`, and publish it under the new name.
5. Bring [the notices](../NOTICES.md) up to date.

***

❰ [Back to development](DEVELOPMENT.md)
