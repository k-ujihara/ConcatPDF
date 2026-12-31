# ConcatPDF: PDF Concatenation tool

ConcatPDF is a tool to concatenate PDF files. It can do the followings in one operation.

* Concatenate PDF files.
* Extract a part of PDF files.
* Encrypt PDF files.
* Decrypt PDF files. (Master password is required.)
* Set viewer setting.
* Convert image files to PDF and concatenate them.

GUI version and CUI version are both available.

# How to build

Requirements:

* Visual Studio 2026 (or 2022) with the ".NET desktop development" workload and the .NET Framework 4.8 targeting pack.
* [HeatWave](https://marketplace.visualstudio.com/items?itemName=FireGiant.FireGiantHeatWaveDev17) extension, only to open the installer projects in Visual Studio. The WiX Toolset itself is restored from NuGet.

Open "ConcatPDF.sln", select the "x64" platform and build all. Only 64-bit Windows is supported.

The Release build also creates the installers: "ConcatPDFDeploy/bin/x64/Release/ConcatPDF.msi" and "ConcatPDFSetup/bin/x64/Release/ConcatPDFSetup.exe". The latter also installs .NET Framework 4.8 and the Visual C++ runtime if they are missing. "ConcatPDFDeploy/bin/x64/Release/ConcatPDF-{version}-bin.zip" is for users without administrator rights: extract it and run "ConcatPDFW.exe" (GUI) or "ConcatPDF.exe" (CUI). It is only created if the C++ build tools (MSVC 14.52 or later) are installed in Visual Studio. To build from the command line:

    msbuild ConcatPDF.sln -restore -p:RestorePackagesConfig=true -p:Configuration=Release -p:Platform=x64

Run the tests (ConcatPDF.Tests) by Test Explorer, or after the build:

    vstest.console ConcatPDF.Tests\bin\x64\Release\net48\ConcatPDF.Tests.dll /Platform:x64

GitHub Actions builds and tests pull requests and the master branch (".github/workflows/test.yml"). The installers and the zip file of each run can be downloaded from its page for 14 days.

"PDFLibNet.dll" is a 64-bit C++/CLI assembly for .NET Framework. The first build downloads it from the [PDFLibNet releases](https://github.com/k-ujihara/PDFLibNet/releases) into the "packages" folder and verifies its SHA-256. The version and the hash are specified in "include/PDFLibNet.targets". It requires the Visual C++ v14 runtime (x64) 14.52 or later.

Copyright 2004-2026 Kazuya Ujihara
