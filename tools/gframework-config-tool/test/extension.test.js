// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

const fs = require("fs");
const os = require("os");
const path = require("path");
const test = require("node:test");
const assert = require("node:assert/strict");
const {__test: extensionTest} = require("../src/extension");
const {parseTopLevelYaml} = require("../src/configValidation");

function createTempWorkspace() {
    const rootDir = fs.mkdtempSync(path.join(os.tmpdir(), "gframework-config-tool-"));
    const configDir = path.join(rootDir, "config", "monster");
    const schemasDir = path.join(rootDir, "schemas");
    fs.mkdirSync(configDir, {recursive: true});
    fs.mkdirSync(schemasDir, {recursive: true});
    return {
        rootDir,
        configDir,
        schemasDir,
        cleanup() {
            fs.rmSync(rootDir, {recursive: true, force: true});
        }
    };
}

function createMockVscode(workspaceRoot, options = {}) {
    const documents = new Map();
    const appliedEdits = [];
    const errorMessages = [];
    const infoMessages = [];
    const warningMessages = [];
    const diagnosticsByUri = new Map();
    let webviewMessageHandler;
    let lastPanel;

    class Position {
        constructor(line, character) {
            this.line = line;
            this.character = character;
        }
    }

    class Range {
        constructor(start, end, endLine, endCharacter) {
            if (typeof start === "number") {
                this.start = new Position(start, end);
                this.end = new Position(endLine, endCharacter);
            } else {
                this.start = start;
                this.end = end;
            }
        }
    }

    class Diagnostic {
        constructor(range, message, severity) {
            this.range = range;
            this.message = message;
            this.severity = severity;
        }
    }

    class WorkspaceEdit {
        constructor() {
            this.replacements = [];
        }

        replace(uri, range, newText) {
            this.replacements.push({uri, range, newText});
        }
    }

    function makeUri(fsPath) {
        return {
            fsPath,
            toString() {
                return fsPath;
            }
        };
    }

    function createDocument(uri, initialText) {
        let text = initialText;
        let saveCount = 0;
        return {
            uri,
            getText() {
                return text;
            },
            setText(nextText) {
                text = nextText;
            },
            positionAt(offset) {
                const slice = text.slice(0, offset);
                const lines = slice.split("\n");
                return new Position(lines.length - 1, lines[lines.length - 1].length);
            },
            async save() {
                saveCount += 1;
                if (options.rejectSave) {
                    return false;
                }
                fs.writeFileSync(uri.fsPath, text, "utf8");
                return true;
            },
            get saveCount() {
                return saveCount;
            }
        };
    }

    const mockVscode = {
        env: {language: options.language || "en"},
        Diagnostic,
        DiagnosticSeverity: {Error: 0, Warning: 1, Information: 2, Hint: 3},
        Position,
        Range,
        ViewColumn: {Beside: 2},
        WorkspaceEdit,
        Uri: {
            file(fsPath) {
                return makeUri(fsPath);
            },
            joinPath(baseUri, ...segments) {
                return makeUri(path.join(baseUri.fsPath, ...segments));
            }
        },
        window: {
            showErrorMessage(message) {
                errorMessages.push(message);
                return Promise.resolve(undefined);
            },
            showInformationMessage(message) {
                infoMessages.push(message);
                return Promise.resolve(undefined);
            },
            showWarningMessage(message, ...rest) {
                warningMessages.push(message);
                return Promise.resolve(options.warningResponse ?? rest[1]);
            },
            createWebviewPanel(_viewType, title) {
                lastPanel = {
                    title,
                    webview: {
                        html: "",
                        onDidReceiveMessage(handler) {
                            webviewMessageHandler = handler;
                        }
                    }
                };
                return lastPanel;
            }
        },
        workspace: {
            workspaceFolders: [{uri: makeUri(workspaceRoot)}],
            getConfiguration() {
                return {
                    get(key, defaultValue) {
                        return defaultValue;
                    }
                };
            },
            async openTextDocument(uri) {
                const key = uri.fsPath;
                if (!documents.has(key)) {
                    const initialText = options.unsavedBuffers && Object.prototype.hasOwnProperty.call(options.unsavedBuffers, key)
                        ? options.unsavedBuffers[key]
                        : fs.readFileSync(key, "utf8");
                    documents.set(key, createDocument(uri, initialText));
                }
                return documents.get(key);
            },
            async applyEdit(edit) {
                appliedEdits.push(edit);
                if (options.rejectEdit) {
                    return false;
                }
                for (const replacement of edit.replacements) {
                    const doc = documents.get(replacement.uri.fsPath);
                    assert.ok(doc, "Expected document to be opened before applyEdit.");
                    doc.setText(replacement.newText);
                }
                return true;
            }
        }
    };

    const diagnostics = {
        set(uri, items) {
            diagnosticsByUri.set(uri.fsPath, items);
        },
        clear() {
            diagnosticsByUri.clear();
        }
    };

    return {
        mockVscode,
        diagnostics,
        diagnosticsByUri,
        documents,
        appliedEdits,
        errorMessages,
        infoMessages,
        warningMessages,
        getPanel: () => lastPanel,
        dispatchWebviewMessage: async (message) => {
            assert.ok(webviewMessageHandler, "Expected webview message handler to be registered.");
            await webviewMessageHandler(message);
        }
    };
}

test("openFormPreview save should apply edits through WorkspaceEdit and preserve unsaved editor buffer", async () => {
    const workspace = createTempWorkspace();
    const yamlPath = path.join(workspace.configDir, "slime.yaml");
    const schemaPath = path.join(workspace.schemasDir, "monster.schema.json");
    fs.writeFileSync(yamlPath, "id: 1\nname: DiskSlime\nhp: 10\n", "utf8");
    fs.writeFileSync(schemaPath, JSON.stringify({
        type: "object",
        required: ["id", "name", "hp"],
        properties: {
            id: {type: "integer"},
            name: {type: "string"},
            hp: {type: "integer"}
        }
    }), "utf8");

    const unsavedBufferText = "id: 1\nname: UnsavedEditorSlime\nhp: 10\n";
    const harness = createMockVscode(workspace.rootDir, {
        unsavedBuffers: {[yamlPath]: unsavedBufferText}
    });
    const previous = extensionTest.setVscodeForTest(harness.mockVscode);
    try {
        const configUri = harness.mockVscode.Uri.file(yamlPath);
        await extensionTest.openFormPreview({resourceUri: configUri}, harness.diagnostics);

        assert.match(harness.getPanel().webview.html, /UnsavedEditorSlime/u);

        await harness.dispatchWebviewMessage({
            type: "save",
            scalars: {hp: "42"},
            arrays: {},
            objectArrays: {},
            comments: {}
        });

        assert.equal(harness.appliedEdits.length, 1);
        assert.equal(harness.appliedEdits[0].replacements.length, 1);
        const doc = harness.documents.get(yamlPath);
        assert.equal(doc.saveCount, 1);
        assert.match(doc.getText(), /name: UnsavedEditorSlime/u);
        assert.match(doc.getText(), /hp: 42/u);
        assert.equal(fs.readFileSync(yamlPath, "utf8"), doc.getText());
        assert.equal(harness.infoMessages.length, 1);
        assert.equal(harness.errorMessages.length, 0);
    } finally {
        extensionTest.setVscodeForTest(previous);
        workspace.cleanup();
    }
});

test("openFormPreview save should surface an error when document.save returns false", async () => {
    const workspace = createTempWorkspace();
    const yamlPath = path.join(workspace.configDir, "slime.yaml");
    const schemaPath = path.join(workspace.schemasDir, "monster.schema.json");
    const originalDiskText = "id: 1\nname: DiskSlime\nhp: 10\n";
    fs.writeFileSync(yamlPath, originalDiskText, "utf8");
    fs.writeFileSync(schemaPath, JSON.stringify({
        type: "object",
        required: ["id", "name", "hp"],
        properties: {
            id: {type: "integer"},
            name: {type: "string"},
            hp: {type: "integer"}
        }
    }), "utf8");

    const harness = createMockVscode(workspace.rootDir, {rejectSave: true});
    const previous = extensionTest.setVscodeForTest(harness.mockVscode);
    try {
        const configUri = harness.mockVscode.Uri.file(yamlPath);
        await extensionTest.openFormPreview({resourceUri: configUri}, harness.diagnostics);

        await harness.dispatchWebviewMessage({
            type: "save",
            scalars: {hp: "99"},
            arrays: {},
            objectArrays: {},
            comments: {}
        });

        assert.equal(harness.documents.get(yamlPath).saveCount, 1);
        assert.equal(fs.readFileSync(yamlPath, "utf8"), originalDiskText);
        assert.equal(harness.infoMessages.length, 0);
        assert.equal(harness.errorMessages.length, 1);
        assert.match(harness.errorMessages[0], /Failed to save config file/u);
    } finally {
        extensionTest.setVscodeForTest(previous);
        workspace.cleanup();
    }
});

test("openFormPreview save should surface an error when WorkspaceEdit is rejected", async () => {
    const workspace = createTempWorkspace();
    const yamlPath = path.join(workspace.configDir, "slime.yaml");
    const schemaPath = path.join(workspace.schemasDir, "monster.schema.json");
    const initialYaml = "id: 1\nname: Slime\nhp: 10\n";
    fs.writeFileSync(yamlPath, initialYaml, "utf8");
    fs.writeFileSync(schemaPath, JSON.stringify({
        type: "object",
        properties: {
            id: {type: "integer"},
            name: {type: "string"},
            hp: {type: "integer"}
        }
    }), "utf8");

    const harness = createMockVscode(workspace.rootDir, {rejectEdit: true});
    const previous = extensionTest.setVscodeForTest(harness.mockVscode);
    try {
        const configUri = harness.mockVscode.Uri.file(yamlPath);
        await extensionTest.openFormPreview({resourceUri: configUri}, harness.diagnostics);

        await harness.dispatchWebviewMessage({
            type: "save",
            scalars: {hp: "99"},
            arrays: {},
            objectArrays: {},
            comments: {}
        });

        assert.equal(harness.appliedEdits.length, 1);
        assert.equal(harness.errorMessages.length, 1);
        assert.match(harness.errorMessages[0], /rejected/u);
        assert.equal(fs.readFileSync(yamlPath, "utf8"), initialYaml);
    } finally {
        extensionTest.setVscodeForTest(previous);
        workspace.cleanup();
    }
});

test("schema parse errors should be surfaced in loadSchemaInfoForConfig, diagnostics, notification, and webview", async () => {
    const workspace = createTempWorkspace();
    const yamlPath = path.join(workspace.configDir, "slime.yaml");
    const schemaPath = path.join(workspace.schemasDir, "monster.schema.json");
    fs.writeFileSync(yamlPath, "id: 1\n", "utf8");
    fs.writeFileSync(schemaPath, "{ invalid json", "utf8");

    const harness = createMockVscode(workspace.rootDir);
    const previous = extensionTest.setVscodeForTest(harness.mockVscode);
    try {
        const configUri = harness.mockVscode.Uri.file(yamlPath);
        const workspaceFolder = harness.mockVscode.workspace.workspaceFolders[0];
        const schemaInfo = await extensionTest.loadSchemaInfoForConfig(configUri, workspaceFolder);

        assert.equal(schemaInfo.exists, false);
        assert.ok(schemaInfo.parseError && schemaInfo.parseError.length > 0);

        await extensionTest.validateConfigFile(configUri, harness.diagnostics);
        const fileDiagnostics = harness.diagnosticsByUri.get(yamlPath);
        assert.equal(fileDiagnostics.length, 1);
        assert.equal(fileDiagnostics[0].severity, harness.mockVscode.DiagnosticSeverity.Error);
        assert.match(fileDiagnostics[0].message, /Schema parse error/u);

        await extensionTest.openFormPreview({resourceUri: configUri}, harness.diagnostics);
        assert.equal(harness.errorMessages.length, 1);
        assert.match(harness.errorMessages[0], /Failed to parse schema/u);

        const html = harness.getPanel().webview.html;
        assert.match(html, /class="error-banner"/u);
        assert.match(html, /Schema Parse Error/u);
        assert.doesNotMatch(html, /Schema missing:/u);

        const directHtml = extensionTest.renderFormHtml("slime.yaml", schemaInfo, parseTopLevelYaml("id: 1\n"));
        assert.match(directHtml, /class="error-banner"/u);
    } finally {
        extensionTest.setVscodeForTest(previous);
        workspace.cleanup();
    }
});

test("initializeFromSchema should apply sample YAML through WorkspaceEdit", async () => {
    const workspace = createTempWorkspace();
    const yamlPath = path.join(workspace.configDir, "slime.yaml");
    const schemaPath = path.join(workspace.schemasDir, "monster.schema.json");
    fs.writeFileSync(yamlPath, "", "utf8");
    fs.writeFileSync(schemaPath, JSON.stringify({
        type: "object",
        required: ["id", "name"],
        properties: {
            id: {type: "integer", default: 1},
            name: {type: "string", default: "Slime"}
        }
    }), "utf8");

    const harness = createMockVscode(workspace.rootDir, {
        warningResponse: "Initialize from schema"
    });
    const previous = extensionTest.setVscodeForTest(harness.mockVscode);
    try {
        const configUri = harness.mockVscode.Uri.file(yamlPath);
        await extensionTest.openFormPreview({resourceUri: configUri}, harness.diagnostics);

        await harness.dispatchWebviewMessage({type: "initializeFromSchema"});

        assert.equal(harness.appliedEdits.length, 1);
        const doc = harness.documents.get(yamlPath);
        assert.equal(doc.saveCount, 1);
        assert.match(doc.getText(), /id: 1/u);
        assert.match(doc.getText(), /name: Slime/u);
        assert.equal(fs.readFileSync(yamlPath, "utf8"), doc.getText());
    } finally {
        extensionTest.setVscodeForTest(previous);
        workspace.cleanup();
    }
});
