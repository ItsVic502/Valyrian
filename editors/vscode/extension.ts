import * as vscode from 'vscode';

export function activate(context: vscode.ExtensionContext) {
    const diagnosticCollection = vscode.languages.createDiagnosticCollection('valyrian');
    context.subscriptions.push(diagnosticCollection);

    if (vscode.window.activeTextEditor) {
        validateTextDocument(vscode.window.activeTextEditor.document, diagnosticCollection);
    }

    context.subscriptions.push(
        vscode.workspace.onDidChangeTextDocument(event => {
            validateTextDocument(event.document, diagnosticCollection);
        })
    );
}

function validateTextDocument(document: vscode.TextDocument, diagnosticCollection: vscode.DiagnosticCollection) {
    if (document.languageId !== 'valyrian') {
        return;
    }

    const diagnostics: vscode.Diagnostic[] = [];
    const text = document.getText();
    const lines = text.split('\n');

    let insideProgramClass = false;
    let bracketCount = 0;

    for (let i = 0; i < lines.length; i++) {
        const line = lines[i];

        // Compter les accolades pour détecter les blocs non fermés
        for (const char of line) {
            if (char === '{') bracketCount++;
            if (char === '}') bracketCount--;
        }

        // Vérification de la règle de la classe Program
        if (line.includes('class Program')) {
            insideProgramClass = true;
        } else if (insideProgramClass && line.includes('}') && bracketCount === 0) {
            insideProgramClass = false;
        }

        if (insideProgramClass) {
            // Si on trouve une variable ou un champ dans Program (ex: int i = 0)
            if (/^\s*(int|flt|str|bool|list|tupl|dict|var|dyn|inst)\s+[a-zA-Z_]/.test(line)) {
                const index = line.indexOf(line.trim());
                const range = new vscode.Range(i, index, i, line.length);
                diagnostics.push(new vscode.Diagnostic(
                    range,
                    "La classe 'Program' ne peut contenir aucune variable, uniquement la fonction Main().",
                    vscode.DiagnosticSeverity.Error
                ));
            }
        }
    }

    // Erreur globale si les accolades ne sont pas équilibrées
    if (bracketCount !== 0) {
        const lastLine = lines.length - 1;
        const range = new vscode.Range(lastLine, 0, lastLine, lines[lastLine].length);
        diagnostics.push(new vscode.Diagnostic(
            range,
            "Erreur de syntaxe : Accolades '{' ou '}' non fermées ou mal appariées.",
            vscode.DiagnosticSeverity.Error
        ));
    }

    diagnosticCollection.set(document.uri, diagnostics);
}

export function deactivate() {}