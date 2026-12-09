#!/usr/bin/env python3
# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Unit tests for scripts/validate-test-categories.py."""
import importlib.util
from pathlib import Path
import tempfile
import unittest

SCRIPT_PATH = Path(__file__).resolve().parent / "validate-test-categories.py"
SPEC = importlib.util.spec_from_file_location("validate_test_categories", SCRIPT_PATH)
assert SPEC is not None and SPEC.loader is not None
MODULE = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(MODULE)


def create_test_repo(root: Path, files: dict[str, str]) -> None:
    (root / "GFramework.sln").write_text(
        'Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "Sample.Tests", '
        '"Sample.Tests/Sample.Tests.csproj", "{11111111-1111-1111-1111-111111111111}"\nEndProject\n',
        encoding="utf-8",
    )
    csproj = root / "Sample.Tests/Sample.Tests.csproj"
    csproj.parent.mkdir(parents=True, exist_ok=True)
    csproj.write_text(
        '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><IsTestProject>true</IsTestProject></PropertyGroup></Project>',
        encoding="utf-8",
    )
    for rel, content in files.items():
        target = root / rel
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_text(content, encoding="utf-8")


class ValidateTestCategoriesTests(unittest.TestCase):
    def test_accepts_canonical_fixture_and_partial_class_categories(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            create_test_repo(
                root,
                {
                    "Sample.Tests/UnitTests.cs": (
                        "namespace Sample.Tests;\n"
                        "[TestFixture]\n"
                        '[Category("Unit")]\n'
                        "public sealed partial class SampleTests { [Test] public void One() {} }\n"
                    ),
                    "Sample.Tests/UnitTests.Extra.cs": (
                        "namespace Sample.Tests;\n"
                        "public sealed partial class SampleTests { [Test] public void Two() {} }\n"
                    ),
                    "Sample.Tests/obj/Debug/Generated.cs": (
                        "[TestFixture] public class IgnoredObjTests { [Test] public void Ignored() {} }\n"
                    ),
                },
            )
            self.assertEqual(MODULE.validate_repository(root), [])

    def test_accepts_assembly_level_canonical_category(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            create_test_repo(
                root,
                {
                    "Sample.Tests/AssemblyInfo.cs": '[assembly: NUnit.Framework.Category("Generator")]\n',
                    "Sample.Tests/GenTests.cs": "[TestFixture] public sealed class GenTests { [Test] public void Run() {} }\n",
                },
            )
            self.assertEqual(MODULE.validate_repository(root), [])

    def test_rejects_missing_category_on_fixture_and_fixtureless_test_class(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            create_test_repo(
                root,
                {
                    "Sample.Tests/MissingFixture.cs": (
                        "[TestFixture]\npublic sealed class MissingFixtureTests { [Test] public void One() {} }\n"
                    ),
                    "Sample.Tests/MissingNoFixture.cs": (
                        "public sealed class BareTestClass { [Test] public void Two() {} }\n"
                    ),
                },
            )
            errors = MODULE.validate_repository(root)
            self.assertEqual(len(errors), 2)
            self.assertTrue(any("MissingFixtureTests" in e for e in errors))
            self.assertTrue(any("BareTestClass" in e for e in errors))

    def test_rejects_unknown_category_even_with_valid_assembly_category(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            create_test_repo(
                root,
                {
                    "Sample.Tests/AssemblyInfo.cs": '[assembly: Category("Generator")]\n',
                    "Sample.Tests/BadCat.cs": (
                        '[TestFixture]\n[Category("Fast")]\n'
                        "public sealed class BadCatTests { [Test] public void Run() {} }\n"
                    ),
                },
            )
            errors = MODULE.validate_repository(root)
            self.assertEqual(len(errors), 1)
            self.assertIn('invalid Category("Fast")', errors[0])

    def test_ignores_commented_out_category_and_fixture_attributes(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            create_test_repo(
                root,
                {
                    "Sample.Tests/Helper.cs": (
                        '// [TestFixture]\n/* [Category("Bogus")] */\n'
                        "public sealed class HelperOnly { public void DoWork() {} }\n"
                    ),
                    "Sample.Tests/Valid.cs": (
                        '[TestFixture, Category("Contract")]\n'
                        "public sealed class ValidTests { [Test] public void Check() {} }\n"
                    ),
                },
            )
            self.assertEqual(MODULE.validate_repository(root), [])


    def test_ignores_nested_helper_class_declared_before_test_methods(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            create_test_repo(
                root,
                {
                    "Sample.Tests/WithNestedHelper.cs": (
                        "[TestFixture]\n"
                        '[Category("Unit")]\n'
                        "public sealed class WithNestedHelperTests\n"
                        "{\n"
                        "    private sealed class Helper { public int Value { get; set; } }\n"
                        "    [Test]\n"
                        "    public void Works() { _ = new Helper(); }\n"
                        "}\n"
                    ),
                },
            )
            self.assertEqual(MODULE.validate_repository(root), [])


    def test_ignores_raw_string_literals_containing_embedded_test_code(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            create_test_repo(
                root,
                {
                    "Sample.Tests/RawLiteralTests.cs": (
                        "[TestFixture]\n"
                        '[Category("Unit")]\n'
                        "public sealed class RawLiteralTests\n"
                        "{\n"
                        '    private const string Embedded = """\n'
                        "        [TestFixture]\n"
                        '        [Category("Bogus")]\n'
                        "        public class FakeNested { [Test] public void X() {} }\n"
                        '        """;\n'
                        "    [Test]\n"
                        "    public void Works() { _ = Embedded; }\n"
                        "}\n"
                    ),
                },
            )
            self.assertEqual(MODULE.validate_repository(root), [])


    def test_accepts_partial_class_category_in_file_without_test_markers(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            create_test_repo(
                root,
                {
                    "Sample.Tests/PartA.cs": (
                        "namespace Sample.Tests;\n"
                        '[Category("Unit")]\n'
                        "public sealed partial class SplitTests { }\n"
                    ),
                    "Sample.Tests/PartB.cs": (
                        "namespace Sample.Tests;\n"
                        "public sealed partial class SplitTests { [Test] public void Run() {} }\n"
                    ),
                },
            )
            self.assertEqual(MODULE.validate_repository(root), [])

    def test_distinguishes_same_class_name_in_different_namespaces(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            create_test_repo(
                root,
                {
                    "Sample.Tests/A/ExampleTests.cs": (
                        "namespace Sample.Tests.A;\n"
                        "[TestFixture]\n"
                        '[Category("Unit")]\n'
                        "public sealed class ExampleTests { [Test] public void One() {} }\n"
                    ),
                    "Sample.Tests/B/ExampleTests.cs": (
                        "namespace Sample.Tests.B;\n"
                        "[TestFixture]\n"
                        "public sealed class ExampleTests { [Test] public void Two() {} }\n"
                    ),
                },
            )
            errors = MODULE.validate_repository(root)
            self.assertEqual(len(errors), 1)
            self.assertIn("Sample.Tests.B.ExampleTests", errors[0])

    def test_ignores_ordinary_and_verbatim_string_samples_containing_attributes(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            create_test_repo(
                root,
                {
                    "Sample.Tests/StringSampleTests.cs": (
                        "namespace Sample.Tests;\n"
                        "[TestFixture]\n"
                        '[Category("Generator")]\n'
                        "public sealed class StringSampleTests\n"
                        "{\n"
                        '    private const string Normal = "[Category(\\"Fast\\")] [TestFixture] class Fake { [Test] void X() {} }";\n'
                        '    private const string Verbatim = @"[Category(""Slow"")] [TestFixture] class Fake2 { [Test] void Y() {} }";\n'
                        "    [Test]\n"
                        "    public void Works() { _ = Normal + Verbatim; }\n"
                        "}\n"
                    ),
                },
            )
            self.assertEqual(MODULE.validate_repository(root), [])


if __name__ == "__main__":
    unittest.main()
