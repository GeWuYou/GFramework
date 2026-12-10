#!/usr/bin/env python3
# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Regression tests for runtime/source-generator boundary validation."""

from __future__ import annotations

import importlib.util
import sys
import tempfile
import unittest
import zipfile
from pathlib import Path


MODULE_PATH = Path(__file__).resolve().parent / "validate-runtime-generator-boundaries.py"
MODULE_SPEC = importlib.util.spec_from_file_location("validate_runtime_generator_boundaries", MODULE_PATH)
if MODULE_SPEC is None or MODULE_SPEC.loader is None:
    raise RuntimeError(f"Unable to load module spec from {MODULE_PATH}")

validate_runtime_generator_boundaries = importlib.util.module_from_spec(MODULE_SPEC)
sys.modules[MODULE_SPEC.name] = validate_runtime_generator_boundaries
MODULE_SPEC.loader.exec_module(validate_runtime_generator_boundaries)


class ValidateRuntimeGeneratorBoundariesTests(unittest.TestCase):
    """Covers attribute matching edge cases that previously caused false negatives."""

    def setUp(self) -> None:
        self.patterns = validate_runtime_generator_boundaries.compile_attribute_patterns()

    def test_matches_standalone_attribute(self) -> None:
        pattern = self.patterns["GenerateEnumExtensions"]

        self.assertIsNotNone(pattern.search("[GenerateEnumExtensions]"))

    def test_matches_parameterized_attribute(self) -> None:
        pattern = self.patterns["GenerateEnumExtensions"]

        self.assertIsNotNone(pattern.search("[GenerateEnumExtensions(typeof(string))]"))

    def test_matches_non_leading_attribute_in_attribute_list(self) -> None:
        pattern = self.patterns["GenerateEnumExtensions"]

        self.assertIsNotNone(pattern.search("[Serializable, GenerateEnumExtensions]"))

    def test_matches_fully_qualified_attribute(self) -> None:
        pattern = self.patterns["Priority"]

        self.assertIsNotNone(
            pattern.search("[global::GFramework.Core.SourceGenerators.Abstractions.Bases.PriorityAttribute(10)]")
        )

    def test_ignores_collection_spread_of_runtime_get_services(self) -> None:
        for source in ("[.. provider.GetServices(serviceType).OfType<object>()]",
                       "[\n    .. provider.GetServices(serviceType)\n]"):
            with self.subTest(source=source):
                self.assertIsNone(self.patterns["GetServices"].search(source))

    def test_collection_spread_does_not_hide_a_real_attribute(self) -> None:
        source = "return [.. provider.GetServices(type)];\n[GetServices] public class Consumer;"
        matches = list(self.patterns["GetServices"].finditer(source))
        self.assertEqual([match.group() for match in matches], ["[GetServices]"])

    def test_ignores_xml_doc_example_attribute(self) -> None:
        text = "///     [ContextAware]\npublic interface IController;\n"
        pattern = self.patterns["ContextAware"]
        match = pattern.search(text)

        self.assertIsNotNone(match)
        self.assertTrue(validate_runtime_generator_boundaries.is_comment_attribute_match(text, match.start()))

    def test_rejects_packed_runtime_dependency_on_analyzers_package(self) -> None:
        nuspec = """<?xml version="1.0" encoding="utf-8"?>
<package xmlns="http://schemas.microsoft.com/packaging/2013/05/nuspec.xsd">
  <metadata>
    <id>GeWuYou.GFramework.Core</id>
    <dependencies>
      <dependency id="GeWuYou.GFramework.Analyzers" version="1.4.0" />
    </dependencies>
  </metadata>
</package>
"""
        with tempfile.TemporaryDirectory() as folder:
            package_dir = Path(folder)
            with zipfile.ZipFile(package_dir / "GeWuYou.GFramework.Core.1.4.0.nupkg", "w") as archive:
                archive.writestr("GeWuYou.GFramework.Core.nuspec", nuspec)

            violations = validate_runtime_generator_boundaries.validate_packed_dependencies(package_dir)
            self.assertEqual(len(violations), 1)
            self.assertIn("GeWuYou.GFramework.Analyzers", violations[0].message)


if __name__ == "__main__":
    unittest.main()
