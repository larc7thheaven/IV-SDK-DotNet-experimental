<p align="center">
  <img width="200" src="https://user-images.githubusercontent.com/39125931/197342023-e20e0ed9-6082-4635-8b8b-57581fba79ee.png">
</p>

#
IV-SDK .NET is a .NET wrapper created by [ItsClonkAndre](https://github.com/ClonkAndre) for the original [IV-SDK](https://github.com/Zolika1351/iv-sdk) by [Zolika1351](https://github.com/Zolika1351).  
It allows you to create and run scripts for *Grand Theft Auto IV* using any .NET-supported language.

⚡ Build powerful GTA IV mods with the full flexibility of .NET!

## Limitations
- Works on GTA IV version 1.0.7.0 and 1.0.8.0, and (unofficial support) on Complete Edition 1.2.0.59 – see [Complete Edition support](Documentation/CompleteEdition.md)
- Not everything from IV-SDK was ported over to IV-SDK .NET yet. More things will be ported/added over time.

Feel free to contribute to this project to get rid of some limitations.  

## How to Install
Check out the [Installation Guide](https://github.com/ClonkAndre/IV-SDK-DotNet/blob/main/Documentation/Installation.md) in the documentation.  

## Documentation
[Check it out](https://github.com/ClonkAndre/IV-SDK-DotNet/blob/main/Documentation/Home.md)  

## Building
You need Visual Studio 2022 with the C++/CLI and .NET Framework 4.7.2 tools, and the
[DirectX SDK (June 2010)](https://www.microsoft.com/en-us/download/details.aspx?id=6812), which sets `DXSDK_DIR`.

1. Download the [1.9.1 release](https://github.com/ClonkAndre/IV-SDK-DotNet/releases/tag/1.9.1) and unpack it. The Manager needs the `ScriptHookDotNet.dll` in its `IVSDKDotNet\bin` folder to compile.
2. Get the NuGet packages: `nuget restore IVSDKDotNet.sln`
3. Build, with the path of the folder from step 1:
   `msbuild IVSDKDotNet.CI.slnf /p:Configuration=Release /p:Platform=x86 /p:ScriptHookDotNetDir=C:\path\to\IVSDKDotNet\bin`

Add `/DIVSDK_CLASSIC` to the `CL` environment variable to build for 1.0.7.0 and 1.0.8.0 instead of the Complete Edition.
The [build workflow](.github/workflows/build.yml) has every step, including how the package is put together.

| Project | What it is |
| --- | --- |
| `IVSDKDotNet` | The ASI mod the game loads |
| `IVSDKDotNetWrapper` | The .NET API that scripts and plugins use |
| `Manager` | Loads and runs scripts and plugins, and draws the manager window and console |
| `TestScript` | An example script with in-game experiments (not an automated test) |
| `TestPlugin` | An example plugin (not an automated test) |
| `Manager.Tests`, `NativeTests` | The automated tests |

## Other Links
IV-SDK .NET on [GTAForums](https://gtaforums.com/topic/986510-iv-sdk-net)

## Support
If you want to support me or this project, you can do that via [Patreon](https://www.patreon.com/itsclonkandre?fan_landing=true) or [Ko-fi](https://ko-fi.com/itsclonkandre).

## Credits
[Dear ImGui](https://github.com/ocornut/imgui) by [ocornut](https://github.com/ocornut).  
Thanks to [akifle47](https://github.com/akifle47) for the [InGameTimecycEditor](https://github.com/akifle47/InGameTimecycEditor) which helped me implement Dear ImGui into this project!  
[Riptide](https://github.com/RiptideNetworking/Riptide) by [Tom Weiland](https://github.com/tom-weiland) for the connections of the remote API.

## How to Contribute
Got an idea on how to improve IV-SDK .NET? Or maybe you found a bug?  
Please let us know by opening an issue on the [Issues](https://github.com/ClonkAndre/IV-SDK-DotNet/issues) page.  

Even better: Feel free to fork the project and submit a [Pull Request](https://github.com/ClonkAndre/IV-SDK-DotNet/pulls) to contribute directly!
