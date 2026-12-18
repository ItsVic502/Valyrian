import * as vscode from "vscode";

const keywords = [
    "namespace", "loads", "class", "def", "async", "await", "return",
    "if", "else", "alonga", "for", "each", "in", "break", "continue",
    "goto", "try", "except", "finally"
];

const types = ["int", "flt", "str", "bool", "list", "tupl", "dict", "void", "inst", "var", "dyn"];

const builtins = [
    "print", "len", "type", "range", "str", "int", "flt", "bool", "list", "tupl", "dict"
];

const packages = ["IO", "JSON", "Math", "Random", "Crypto", "Time", "Env", "System", "Path", "Process", "VNET", "Bridge", "SQL", "Discord", "UI"];

export function activate(context: vscode.ExtensionContext): void {
    const diagnostics = vscode.languages.createDiagnosticCollection("valyrian");
    context.subscriptions.push(diagnostics);

    const validate = (document: vscode.TextDocument): void => {
        if (document.languageId === "valyrian") {
            diagnostics.set(document.uri, collectDiagnostics(document));
        }
    };

    if (vscode.window.activeTextEditor) {
        validate(vscode.window.activeTextEditor.document);
    }

    context.subscriptions.push(
        vscode.workspace.onDidOpenTextDocument(validate),
        vscode.workspace.onDidCloseTextDocument(document => diagnostics.delete(document.uri)),
        vscode.workspace.onDidChangeTextDocument(event => validate(event.document)),
        vscode.languages.registerCompletionItemProvider(
            { language: "valyrian", scheme: "file" },
            new ValyrianCompletionProvider(),
            ".",
            ":"
        )
    );
}

class ValyrianCompletionProvider implements vscode.CompletionItemProvider {
    provideCompletionItems(
        document: vscode.TextDocument,
        position: vscode.Position
    ): vscode.CompletionItem[] {
        const line = document.lineAt(position.line).text.slice(0, position.character);
        const items = [...keywords, ...types, ...builtins, ...packages].map(name => {
            const item = new vscode.CompletionItem(name, vscode.CompletionItemKind.Keyword);
            item.detail = packages.includes(name)
                ? "Valyrian package"
                : types.includes(name)
                    ? "Valyrian type"
                    : "Valyrian language element";
            return item;
        });

        if (/\bloads\s+n:$/.test(line)) {
            return packages.map(name => new vscode.CompletionItem(name, vscode.CompletionItemKind.Module));
        }

        return items;
    }
}

function collectDiagnostics(document: vscode.TextDocument): vscode.Diagnostic[] {
    const diagnostics: vscode.Diagnostic[] = [];
    let braces = 0;
    let insideProgram = false;

    for (let lineNumber = 0; lineNumber < document.lineCount; lineNumber++) {
        const line = document.lineAt(lineNumber);
        const text = line.text;

        for (let index = 0; index < text.length; index++) {
            if (text[index] === "{" && !isInString(text, index)) braces++;
            if (text[index] === "}" && !isInString(text, index)) braces--;
        }

        if (/^\s*class\s+Program\s*\{/.test(text)) insideProgram = true;

        if (insideProgram && /^\s*(int|flt|str|bool|list|tupl|dict|var|dyn|inst)\s+\w+\s*(=|$)/.test(text)) {
            diagnostics.push(new vscode.Diagnostic(
                line.range,
                "The Program class can contain Main() only.",
                vscode.DiagnosticSeverity.Error
            ));
        }

        if (/^\s*class\s+/.test(text) && text.includes("}") && braces === 0) insideProgram = false;

        if (/^\s*(if|alonga|for\s+each|def|class)\b/.test(text) && text.includes("{") && !text.includes("}")) {
            continue;
        }

        if (/".*[^"]$/.test(text.trim()) && !text.trim().startsWith("#")) {
            const quoteCount = countQuotes(text);
            if (quoteCount % 2 !== 0) {
                diagnostics.push(new vscode.Diagnostic(
                    new vscode.Range(lineNumber, text.indexOf("\""), lineNumber, text.length),
                    "Unterminated string literal.",
                    vscode.DiagnosticSeverity.Error
                ));
            }
        }
    }

    if (braces !== 0) {
        const lineNumber = Math.max(0, document.lineCount - 1);
        diagnostics.push(new vscode.Diagnostic(
            document.lineAt(lineNumber).range,
            "Unclosed or mismatched braces.",
            vscode.DiagnosticSeverity.Error
        ));
    }

    return diagnostics;
}

function countQuotes(text: string): number {
    let count = 0;
    let escaped = false;
    for (const character of text) {
        if (character === "\\" && !escaped) {
            escaped = true;
            continue;
        }
        if (character === "\"" && !escaped) count++;
        escaped = false;
    }
    return count;
}

function isInString(text: string, target: number): boolean {
    let inString = false;
    let escaped = false;
    for (let index = 0; index < target; index++) {
        if (text[index] === "\\" && !escaped) {
            escaped = true;
            continue;
        }
        if (text[index] === "\"" && !escaped) inString = !inString;
        escaped = false;
    }
    return inString;
}

export function deactivate(): void {}
