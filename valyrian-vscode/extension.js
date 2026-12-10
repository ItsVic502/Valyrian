const vscode = require("vscode");

const completions = [
  {
    label: "class",
    kind: vscode.CompletionItemKind.Keyword,
    detail: "Declare a Valyrian class",
    insertText: "class ${1:Program} {\n\tdef void Main() {\n\t\t$0\n\t}\n}"
  },
  {
    label: "def",
    kind: vscode.CompletionItemKind.Keyword,
    detail: "Declare a method",
    insertText: "def ${1:void} ${2:methodName}(${3}) {\n\t$0\n}"
  },
  {
    label: "override",
    kind: vscode.CompletionItemKind.Keyword,
    detail: "Declare an overriding method",
    insertText: "override def ${1:void} ${2:methodName}(${3}) {\n\t$0\n}"
  },
  {
    label: "if",
    kind: vscode.CompletionItemKind.Keyword,
    detail: "Conditional block",
    insertText: "if (${1:condition}) {\n\t$0\n}"
  },
  {
    label: "alonga",
    kind: vscode.CompletionItemKind.Keyword,
    detail: "While loop",
    insertText: "alonga (${1:condition}) {\n\t$0\n}"
  },
  {
    label: "foreach",
    kind: vscode.CompletionItemKind.Keyword,
    detail: "Iterate over a collection",
    insertText: "foreach ${1:item} in ${2:items} {\n\t$0\n}"
  },
  {
    label: "try",
    kind: vscode.CompletionItemKind.Keyword,
    detail: "Exception handling block",
    insertText: "try {\n\t${1}\n} catch (${2:error}) {\n\t$0\n}"
  },
  {
    label: "print",
    kind: vscode.CompletionItemKind.Function,
    detail: "Write a value to the console",
    insertText: "print(${1:value})"
  },
  {
    label: "import",
    kind: vscode.CompletionItemKind.Keyword,
    detail: "Import another .vy source file",
    insertText: "import \"${1:module.vy}\""
  },
  ...["str", "strg", "int", "intr", "flt", "bool", "list", "dict", "tupl", "void", "inst"]
    .map((label) => ({
      label,
      kind: vscode.CompletionItemKind.TypeParameter,
      detail: "Valyrian type or declaration keyword"
    })),
  ...["true", "false"].map((label) => ({
    label,
    kind: vscode.CompletionItemKind.Constant,
    detail: "Boolean literal"
  }))
];

function activate(context) {
  const provider = vscode.languages.registerCompletionItemProvider(
    "valyrian",
    {
      provideCompletionItems(document, position) {
        const linePrefix = document.lineAt(position).text.slice(0, position.character);
        if (linePrefix.trimEnd().endsWith(".")) {
          return [];
        }

        return completions.map((entry) => {
          const item = new vscode.CompletionItem(entry.label, entry.kind);
          item.detail = entry.detail;
          if (entry.insertText) {
            item.insertText = new vscode.SnippetString(entry.insertText);
          }
          return item;
        });
      }
    },
    "."
  );
  context.subscriptions.push(provider);
}

function deactivate() {}

module.exports = { activate, deactivate };
