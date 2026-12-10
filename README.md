<div align="center">
  <img src="docs/assets/images/icon.png" alt="Valyrian logo" width="144">
  <h1>Valyrian</h1>
  <p><strong>A small language. A direct route from source to execution.</strong></p>
  <p>
    An interpreted programming language and runtime for <code>.vy</code> files,
    with a standard library and Visual Studio Code support.
  </p>
  <p>
    <a href="https://itsvic502.github.io/Valyrian/"><strong>Explore the documentation</strong></a>
    &nbsp;·&nbsp;
    <a href="https://github.com/ItsVic502/Valyrian/tree/main/examples">Browse examples</a>
    &nbsp;·&nbsp;
    <a href="ISSUES.md">Report a bug or request a feature</a>
    &nbsp;·&nbsp;
    <a href="https://www.patreon.com/cw/ItsVic502">Support on Patreon</a>
  </p>
  <p>
    <a href="https://dotnet.microsoft.com/">
      <img src="https://img.shields.io/badge/.NET-10.0-512BD4?style=flat-square&logo=dotnet&logoColor=white" alt=".NET 10">
    </a>
    <a href="LICENSE.txt">
      <img src="https://img.shields.io/badge/license-MIT-2ea44f?style=flat-square" alt="MIT License">
    </a>
    <a href="https://code.visualstudio.com/">
      <img src="https://img.shields.io/badge/VS%20Code-language%20support-007ACC?style=flat-square&logo=visualstudiocode&logoColor=white" alt="Visual Studio Code language support">
    </a>
  </p>
</div>

---

## Get started

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0),
clone this repository, then run the sample:

```powershell
git clone https://github.com/ItsVic502/Valyrian.git
cd Valyrian
dotnet run -- run --file .\examples\main.vy
```

## Build for Windows

Build both the classic framework-dependent application and the self-contained
portable application:

```bat
dev\build.bat
```

Find the outputs in `builds\classic\win-x64` and `builds\portable\win-x64`.

## Project links

| Resource | Link |
| --- | --- |
| Documentation and language reference | [Valyrian website](https://itsvic502.github.io/Valyrian/) |
| Standard library | [Library reference](https://itsvic502.github.io/Valyrian/pages/standard-library.html) |
| Visual Studio Code support | [Extension source](valyrian-vscode/) |
| Issue reports and project scope | [How to open an issue](ISSUES.md) |
| Examples | [Example programs](examples/) |
| Support the project | [Patreon](https://www.patreon.com/cw/ItsVic502) |
| License | [MIT License](LICENSE.txt) |
