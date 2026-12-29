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

    def test_ignores_collection_spread_of_runtime_get_node(self) -> None:
        for source in ("[.. provider.GetNode(path).GetChildren()]",
                       "[\n    .. provider.GetNode(path)\n]"):
            with self.subTest(source=source):
                self.assertIsNone(self.patterns["GetNode"].search(source))

    def test_collection_spread_does_not_hide_a_real_attribute(self) -> None:
        source = "return [.. provider.GetNode(path)];\n[GetNode] private Button _ok;"
        matches = list(self.patterns["GetNode"].finditer(source))
        self.assertEqual([match.group() for match in matches], ["[GetNode]"])

    def test_ignores_xml_doc_example_attribute(self) -> None:
        text = "///     [AutoScene(\"main\")]\npublic partial class MainScene;\n"
        pattern = self.patterns["AutoScene"]
        match = pattern.search(text)

        self.assertIsNotNone(match)
        self.assertTrue(validate_runtime_generator_boundaries.is_comment_attribute_match(text, match.start()))

    def test_masks_attribute_mentions_inside_string_literals_and_comments(self) -> None:
        source = (
            'var msg = $"Use [GenerateSettingsData] or ICloneable";\n'
            '/* [GetNode("Foo")] */\n'
            '[GenerateSettingsData]\n'
            'public partial class BadRuntimeSettings;\n'
        )
        masked = validate_runtime_generator_boundaries.mask_comments_and_strings(source)
        matches = list(self.patterns["GenerateSettingsData"].finditer(masked))
        self.assertEqual(len(matches), 1)
        self.assertEqual(
            validate_runtime_generator_boundaries.line_number_for_offset(source, matches[0].start()),
            3,
        )
        self.assertIsNone(self.patterns["GetNode"].search(masked))

    def test_matches_v5_generator_attributes_and_drops_retired_v2_v3_names(self) -> None:
        for attr in (
            "GenerateSettingsData",
            "GetNode",
            "BindNodeSignal",
            "AutoScene",
            "AutoRegisterExportedCollections",
        ):
            with self.subTest(attribute=attr):
                self.assertIn(attr, self.patterns)
                self.assertIsNotNone(self.patterns[attr].search(f"[{attr}]"))

        for retired in ("ContextAware", "GetModel", "GetSystem", "GetService", "GetServices", "GetAll", "Log"):
            with self.subTest(retired=retired):
                self.assertNotIn(retired, self.patterns)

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

    @staticmethod
    def _create_solution_fixture(root: Path, project_rel: str, csproj_xml: str) -> None:
        project_file = root / project_rel
        project_file.parent.mkdir(parents=True, exist_ok=True)
        project_file.write_text(csproj_xml, encoding="utf-8")
        sln_rel = project_rel.replace("/", "\\")
        (root / "GFramework.sln").write_text(
            f'Project("{{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}}") = "Sample", "{sln_rel}", "{{11111111-1111-1111-1111-111111111111}}"\n'
            "EndProject\n",
            encoding="utf-8",
        )

    def test_real_solution_has_no_forbidden_self_package_references(self) -> None:
        violations = validate_runtime_generator_boundaries.validate_solution_self_package_references()
        self.assertEqual(violations, [])

    def test_unconditional_in_repo_package_reference_in_solution_fails(self) -> None:
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            self._create_solution_fixture(
                root,
                "Samples/Demo/Demo.csproj",
                '<Project Sdk="Microsoft.NET.Sdk"><ItemGroup>'
                '<PackageReference Include="GeWuYou.GFramework.Game" Version="1.2.1"/>'
                "</ItemGroup></Project>",
            )
            violations = validate_runtime_generator_boundaries.validate_solution_self_package_references(root)
            self.assertEqual(len(violations), 1)
            self.assertEqual(violations[0].location, "Samples/Demo/Demo.csproj")
            self.assertIn("GeWuYou.GFramework.Game", violations[0].message)

    def test_unconditional_in_repo_meta_package_reference_in_solution_fails(self) -> None:
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            self._create_solution_fixture(
                root,
                "Samples/Demo/Demo.csproj",
                '<Project Sdk="Microsoft.NET.Sdk"><ItemGroup>'
                '<PackageReference Include="GeWuYou.GFramework" Version="1.2.1"/>'
                "</ItemGroup></Project>",
            )
            violations = validate_runtime_generator_boundaries.validate_solution_self_package_references(root)
            self.assertEqual(len(violations), 1)
            self.assertIn("GeWuYou.GFramework", violations[0].message)

    def test_source_generator_package_reference_in_solution_always_fails(self) -> None:
        cases = (
            "unconditional",
            '<Project Sdk="Microsoft.NET.Sdk"><ItemGroup>'
            '<PackageReference Include="GeWuYou.GFramework.Game.SourceGenerators" Version="1.2.1" PrivateAssets="all"/>'
            "</ItemGroup></Project>",
        ), (
            "element-condition",
            '<Project Sdk="Microsoft.NET.Sdk"><ItemGroup>'
            '<PackageReference Include="GeWuYou.GFramework.Game.SourceGenerators" Version="1.2.1" '
            'Condition="\'$(PkgVersion)\' != \'\'"/>'
            "</ItemGroup></Project>",
        ), (
            "itemgroup-condition",
            '<Project Sdk="Microsoft.NET.Sdk"><ItemGroup Condition="\'$(PkgVersion)\' != \'\'">'
            '<PackageReference Include="GeWuYou.GFramework.Game.SourceGenerators" Version="1.2.1"/>'
            "</ItemGroup></Project>",
        )
        for label, csproj_xml in cases:
            with self.subTest(case=label), tempfile.TemporaryDirectory() as folder:
                root = Path(folder)
                self._create_solution_fixture(root, "Samples/Demo/Demo.csproj", csproj_xml)
                violations = validate_runtime_generator_boundaries.validate_solution_self_package_references(root)
                self.assertEqual(len(violations), 1)
                self.assertIn("GeWuYou.GFramework.Game.SourceGenerators", violations[0].message)

    def test_analyzers_package_reference_in_solution_always_fails(self) -> None:
        cases = (
            "conditional-exact",
            '<Project Sdk="Microsoft.NET.Sdk"><ItemGroup>'
            '<PackageReference Include="GeWuYou.GFramework.Analyzers" Version="1.4.0" '
            'Condition="\'$(PkgVersion)\' != \'\'"/>'
            "</ItemGroup></Project>",
            "GeWuYou.GFramework.Analyzers",
        ), (
            "conditional-lowercase",
            '<Project Sdk="Microsoft.NET.Sdk"><ItemGroup Condition="\'$(PkgVersion)\' != \'\'">'
            '<PackageReference Include="gewuyou.gframework.analyzers" Version="1.4.0"/>'
            "</ItemGroup></Project>",
            "gewuyou.gframework.analyzers",
        )
        for label, csproj_xml, expected_id in cases:
            with self.subTest(case=label), tempfile.TemporaryDirectory() as folder:
                root = Path(folder)
                self._create_solution_fixture(root, "Samples/Demo/Demo.csproj", csproj_xml)
                violations = validate_runtime_generator_boundaries.validate_solution_self_package_references(root)
                self.assertEqual(len(violations), 1)
                self.assertIn(expected_id, violations[0].message)

    def test_conditional_non_generator_package_reference_in_solution_passes(self) -> None:
        cases = (
            "element-condition",
            '<Project Sdk="Microsoft.NET.Sdk"><ItemGroup>'
            '<PackageReference Include="GeWuYou.GFramework.Gameplay.Stats" Version="$(StatsPackageVersion)" '
            'Condition="\'$(StatsPackageVersion)\' != \'\'"/>'
            "</ItemGroup></Project>",
        ), (
            "itemgroup-condition",
            '<Project Sdk="Microsoft.NET.Sdk"><ItemGroup Condition="\'$(StatsPackageVersion)\' != \'\'">'
            '<PackageReference Include="GeWuYou.GFramework.Gameplay.Stats" Version="$(StatsPackageVersion)"/>'
            "</ItemGroup></Project>",
        )
        for label, csproj_xml in cases:
            with self.subTest(case=label), tempfile.TemporaryDirectory() as folder:
                root = Path(folder)
                self._create_solution_fixture(root, "Samples/Demo/Demo.csproj", csproj_xml)
                violations = validate_runtime_generator_boundaries.validate_solution_self_package_references(root)
                self.assertEqual(violations, [])

    def test_solution_self_package_reference_matching_is_case_insensitive(self) -> None:
        failing_cases = (
            (
                "lowercase-module-unconditional",
                '<Project Sdk="Microsoft.NET.Sdk"><ItemGroup>'
                '<PackageReference Include="gewuyou.gframework.game" Version="1.2.1"/>'
                "</ItemGroup></Project>",
                "gewuyou.gframework.game",
            ),
            (
                "lowercase-meta-unconditional",
                '<Project Sdk="Microsoft.NET.Sdk"><ItemGroup>'
                '<PackageReference Include="gewuyou.gframework" Version="1.2.1"/>'
                "</ItemGroup></Project>",
                "gewuyou.gframework",
            ),
            (
                "mixed-case-generator-element-condition",
                '<Project Sdk="Microsoft.NET.Sdk"><ItemGroup>'
                '<PackageReference Include="GeWuYou.GFramework.Game.sourcegenerators" Version="1.2.1" '
                'Condition="\'$(PkgVersion)\' != \'\'"/>'
                "</ItemGroup></Project>",
                "GeWuYou.GFramework.Game.sourcegenerators",
            ),
            (
                "lowercase-generator-itemgroup-condition",
                '<Project Sdk="Microsoft.NET.Sdk"><ItemGroup Condition="\'$(PkgVersion)\' != \'\'">'
                '<PackageReference Include="gewuyou.gframework.game.sourcegenerators" Version="1.2.1"/>'
                "</ItemGroup></Project>",
                "gewuyou.gframework.game.sourcegenerators",
            ),
        )
        for label, csproj_xml, expected_id in failing_cases:
            with self.subTest(case=label), tempfile.TemporaryDirectory() as folder:
                root = Path(folder)
                self._create_solution_fixture(root, "Samples/Demo/Demo.csproj", csproj_xml)
                violations = validate_runtime_generator_boundaries.validate_solution_self_package_references(root)
                self.assertEqual(len(violations), 1)
                self.assertIn(expected_id, violations[0].message)

        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            self._create_solution_fixture(
                root,
                "Samples/Demo/Demo.csproj",
                '<Project Sdk="Microsoft.NET.Sdk"><ItemGroup>'
                '<PackageReference Include="gewuyou.gframework.gameplay.stats" Version="$(StatsPackageVersion)" '
                'Condition="\'$(StatsPackageVersion)\' != \'\'"/>'
                "</ItemGroup></Project>",
            )
            self.assertEqual(
                validate_runtime_generator_boundaries.validate_solution_self_package_references(root),
                [],
            )

    def test_missing_or_empty_solution_fails_closed(self) -> None:
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            violations = validate_runtime_generator_boundaries.validate_solution_self_package_references(root)
            self.assertEqual(len(violations), 1)
            self.assertEqual(violations[0].location, "GFramework.sln")

            (root / "GFramework.sln").write_text("Microsoft Visual Studio Solution File\n", encoding="utf-8")
            violations = validate_runtime_generator_boundaries.validate_solution_self_package_references(root)
            self.assertEqual(len(violations), 1)
            self.assertEqual(violations[0].location, "GFramework.sln")


if __name__ == "__main__":
    unittest.main()
