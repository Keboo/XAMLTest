# XAMLTest
[![Build](https://github.com/Keboo/XAMLTest/workflows/.NET%20Core/badge.svg)](https://github.com/Keboo/XAMLTest/actions/workflows/dotnet-core.yml)
[![NuGet](https://img.shields.io/nuget/v/XAMLTest.svg?label=NuGet)](https://www.nuget.org/packages/XAMLTest/)

## Description
XAMLTest is a testing framework designed to allow WPF developers a way to directly "unit test" their XAML. In many ways this library is similar to a UI testing library, with some key differences. Rather than leveraging accessibility or automation APIs, this library is designed to load up a small piece of XAML and provide a simple API to make assertions about the run-time state of the UI. This library is NOT DESIGNED to replace UI testing of WPF apps. Instead, it serves as a helpful tool for WPF library and theme developers to have a mechanism to effectively write tests for their XAML.

## Versioning
After the 1.0.0 release, this library will follow [Semantic Versioning](https://semver.org/). However, in the interim while developing the initial release all 0.x.x versions should be considered alpha releases and all APIs are subject to change without notice.

## Architectures and packaging
The NuGet package includes Windows x64 and ARM64 app hosts. During a consumer build,
the host is selected using `RuntimeIdentifier`, then an explicit `PlatformTarget`
of `x64` or `ARM64`, then the .NET SDK's runtime identifier for AnyCPU builds.
The selected host is copied to the output directory as `XAMLTest.exe`.

CI builds and tests on both architectures and uploads each native app host.
Outside pull requests, a single packaging job combines them with the x64 job's managed outputs.
To build a package locally, stage both app hosts before packing:

```powershell
dotnet build XAMLTest\XAMLTest.csproj --configuration Release --runtime win-arm64 -p:PlatformTarget=AnyCPU
dotnet build XAMLTest\XAMLTest.csproj --configuration Release --runtime win-x64 -p:PlatformTarget=AnyCPU
dotnet pack XAMLTest\XAMLTest.csproj --configuration Release --runtime win-x64 --no-build
```

App hosts are staged under `XAMLTest\bin\Release\apphosts`, grouped by target
framework and runtime identifier. Packing fails if either host is missing.

## Samples?
See the tests (XAMLTests.Tests) for samples of how tests can be setup. [Material Design In XAML Toolkit](https://github.com/MaterialDesignInXAML/MaterialDesignInXamlToolkit) is also leveraging this library for the purpose of testing its various styles and templates. You can see samples of its tests [here](https://github.com/MaterialDesignInXAML/MaterialDesignInXamlToolkit/tree/master/MaterialDesignThemes.UITests).

## Application cleanup
Dispose each `IApp` after use, preferably with `await using`. Disposal allows up to
10 seconds for the shutdown RPC, then waits up to 10 seconds for process exit.
If the host does not exit, it is killed and given another 10 seconds to terminate.
Asynchronous disposal waits without blocking a thread or polling process state.
Local shutdown timeouts are logged and process cleanup still runs; unexpected
RPC errors remain visible to the caller.

## Testing policy
Tests must exercise public APIs, not internal implementation details.
`Microsoft.CodeAnalysis.BannedApiAnalyzers` runs in every project, using the
repository-wide `BannedSymbols.txt`. `InternalsVisibleToAttribute` is banned;
violations fail the build with RS0030.
