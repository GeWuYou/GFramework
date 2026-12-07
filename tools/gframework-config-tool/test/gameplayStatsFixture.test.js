// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

const assert = require("node:assert/strict");
const fs = require("node:fs");
const path = require("node:path");
const test = require("node:test");
const { parseSchemaContent, parseTopLevelYaml, validateParsedConfig } = require("../src/configValidation");

const sampleRoot = path.resolve(__dirname, "../../../Samples/TurnBasedStats");
const readSample = relativePath => fs.readFileSync(path.join(sampleRoot, relativePath), "utf8");

test("gameplay sample fixtures use the editor and runtime schema", () => {
    const schema = parseSchemaContent(readSample("schemas/potion.schema.json"));
    for (const file of fs.readdirSync(path.join(sampleRoot, "config/potion"))) {
        if (path.extname(file) === ".yaml") {
            const valid = parseTopLevelYaml(readSample("config/potion/" + file));
            assert.deepEqual(validateParsedConfig(schema, valid), []);
        }
    }

    const invalid = parseTopLevelYaml(readSample("fixtures/invalid/potion.yaml"));
    assert.equal(validateParsedConfig(schema, invalid).length, 2);
});
