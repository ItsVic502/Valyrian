# Install the VS Code Extension

The Valyrian Language extension adds `.vy` file recognition, syntax
highlighting, completion snippets, comment support, and matching/auto-closing
pairs to Visual Studio Code. It requires VS Code 1.74.0 or later.

The extension is editor support only. It does not install or run the Valyrian
interpreter; use the .NET 10 SDK and the project CLI to execute programs.

## Package the extension

Install Node.js/npm and VSCE, then run these commands from the repository root:

```powershell
npm install --global @vscode/vsce
Set-Location .\valyrian-vscode
vsce package
```

VSCE creates `valyrian-lang-1.0.0.vsix` in `valyrian-vscode`.

## Install from VSIX

From the repository root, install from a terminal:

```powershell
code --install-extension .\valyrian-vscode\valyrian-lang-1.0.0.vsix
```

Or, in VS Code:

1. Open Extensions (`Ctrl+Shift+X`).
2. Select the Extensions view's **...** menu.
3. Choose **Install from VSIX...**.
4. Select `valyrian-vscode\valyrian-lang-1.0.0.vsix`.
5. Reload VS Code if requested.

Open a `.vy` file and check that the status bar language mode says **Valyrian**.
If needed, click the language mode and select Valyrian. Press `Ctrl+Space` to
show completion suggestions.

## Troubleshooting

- Check the filename ends in `.vy` if syntax highlighting is missing.
- Update VS Code if it reports an incompatible extension version.
- Use the .NET CLI to run programs; the extension does not supply execution or
  debugging commands.

See the [website installation guide](../pages/extension-install.html) for
screens and more detail, or the [extension README](../../valyrian-vscode/README.md)
for packaging and uninstall instructions.
