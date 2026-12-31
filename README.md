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

The Release build also creates the installers: "ConcatPDFDeploy/bin/x64/Release/ConcatPDF.msi" and "ConcatPDFSetup/bin/x64/Release/ConcatPDFSetup.exe". The latter also installs .NET Framework 4.8 and the Visual C++ runtime if they are missing. To build from the command line:

    msbuild ConcatPDF.sln -restore -p:RestorePackagesConfig=true -p:Configuration=Release -p:Platform=x64

Run the tests (ConcatPDF.Tests) by Test Explorer, or after the build:

    vstest.console ConcatPDF.Tests\bin\x64\Release\net48\ConcatPDF.Tests.dll /Platform:x64

"dll/PDFLibNet.dll" is a 64-bit C++/CLI assembly for .NET Framework. It requires the Visual C++ v14 runtime (x64) 14.52 or later. Its source is [PDFLibNet](https://github.com/kazuyaujihara/PDFLibNet).

Copyright 2004-2019 Kazuya Ujihara
