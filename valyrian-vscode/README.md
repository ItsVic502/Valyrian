# Valyrian for Visual Studio Code

Valyrian Language adds `.vy` file recognition, syntax highlighting, comment and
bracket handling, and keyword completions to Visual Studio Code. It requires
Visual Studio Code 1.74.0 or later.

> This extension provides editor support only. It does not install or run the
> Valyrian command-line interpreter. See the [main project README](../README.md)
> and the [Valyrian documentation website](https://itsvic502.github.io/Valyrian/).

## Install from a VSIX package

The extension is not currently documented as a Visual Studio Marketplace
release. Install it from a VSIX package instead.

### Package the extension

You need Node.js/npm and the `@vscode/vsce` packaging tool. From the repository
root, run:

```powershell
npm install --global @vscode/vsce
Set-Location .\valyrian-vscode
vsce package
```

Packaging creates `valyrian-lang-1.0.0.vsix` in the extension directory.
VSCE may print a warning that it could not find a license file in that
directory; the package step can still succeed, which VSCE confirms with
`DONE Packaged`.

### Install in Visual Studio Code

Choose either method:

**Command line** (run from the repository root):

```powershell
code --install-extension .\valyrian-vscode\valyrian-lang-1.0.0.vsix
```

If `code` is not recognized, use the VS Code UI method instead or add the VS
Code command-line launcher to your `PATH`.

**VS Code UI:**

1. Open the Extensions view (`Ctrl+Shift+X`).
2. Select the **...** menu in the Extensions view.
3. Choose **Install from VSIX...**.
4. Select `valyrian-vscode\valyrian-lang-1.0.0.vsix` from the repository.
5. Reload VS Code if it prompts you to do so.

## Check that it is working

Open or create a file ending in `.vy`. The language indicator in the lower-right
status bar should say **Valyrian**. If it says **Plain Text**, click it and
select **Valyrian** from the language list.

Try typing `class` or `foreach` and accept a completion with `Tab` or `Enter`.
Press `Ctrl+Space` to show completion suggestions manually.

The extension includes:

- Syntax coloring for Valyrian keywords, types, strings, numbers, comments,
  operators, and `@` fields.
- Keyword and snippet completions, including a `class` template and common
  method and loop forms.
- `//` and `/* ... */` comment commands, matching brackets, and automatic
  closing pairs for braces, brackets, parentheses, and quotes.
- `.vy` file association.

It does not provide parsing diagnostics, debugging, execution, or a language
server. Use the Valyrian CLI to run programs.

## Update or uninstall

To update, package the newer extension version and install its VSIX using the
same steps. To uninstall, open the Extensions view, find **Valyrian Language**,
open its gear menu, and choose **Uninstall**.

## Troubleshooting

- **The file is not recognized:** Check that the filename ends in `.vy`, then
  select **Valyrian** from the language mode picker.
- **Completions are not visible:** Press `Ctrl+Space`; ensure suggestions
  haven’t been disabled by the current VS Code settings.
- **VSIX installation reports an incompatible version:** Update VS Code to
  version 1.74.0 or later.
- **The program does not run:** The extension only edits and highlights source.
  Install the .NET 10 SDK and use the interpreter instructions in the main
  documentation.

## Build and publish

`vsce package` creates an installable VSIX locally. Publishing to the Visual
Studio Marketplace is a separate step and requires a Marketplace publisher
account and personal access token. No Marketplace listing is assumed by this
guide.
