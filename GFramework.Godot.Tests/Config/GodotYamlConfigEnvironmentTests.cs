// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using System.Text;
using GFramework.Godot.Yaml.Config;

namespace GFramework.Godot.Tests.Config;

/// <summary>
///     验证 <see cref="GodotYamlConfigEnvironment" /> 的构造参数校验与普通文件系统路径分支行为。
/// </summary>
[TestFixture]
[Category("Integration")]
public sealed class GodotYamlConfigEnvironmentTests
{
    /// <summary>验证构造函数拒绝任意为 null 的宿主委托参数。</summary>
    [Test]
    public void Constructor_WhenAnyDelegateIsNull_ThrowsArgumentNullException()
    {
        static bool IsEditor() => false;
        static string Globalize(string path) => path;
        static IReadOnlyList<GodotYamlConfigDirectoryEntry>? Enumerate(string _) => null;
        static bool Exists(string _) => false;
        static byte[] ReadBytes(string _) => [];

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentNullException>(() => _ = new GodotYamlConfigEnvironment(null!, Globalize, Enumerate, Exists, ReadBytes));
            Assert.Throws<ArgumentNullException>(() => _ = new GodotYamlConfigEnvironment(IsEditor, null!, Enumerate, Exists, ReadBytes));
            Assert.Throws<ArgumentNullException>(() => _ = new GodotYamlConfigEnvironment(IsEditor, Globalize, null!, Exists, ReadBytes));
            Assert.Throws<ArgumentNullException>(() => _ = new GodotYamlConfigEnvironment(IsEditor, Globalize, Enumerate, null!, ReadBytes));
            Assert.Throws<ArgumentNullException>(() => _ = new GodotYamlConfigEnvironment(IsEditor, Globalize, Enumerate, Exists, null!));
        });
    }

    /// <summary>验证默认环境对普通文件系统路径的目录枚举、存在性检查、缺失路径回退与字节读取语义。</summary>
    [Test]
    public void DefaultEnvironment_FileSystemPaths_ShouldEnumerateCheckAndRead()
    {
        var tempDir = Directory.CreateTempSubdirectory("gframework-godot-yaml-env-").FullName;
        try
        {
            var subDir = Path.Combine(tempDir, "nested");
            Directory.CreateDirectory(subDir);
            var filePath = Path.Combine(tempDir, "sample.yaml");
            var expectedBytes = Encoding.UTF8.GetBytes("id: 1\n");
            File.WriteAllBytes(filePath, expectedBytes);

            var env = GodotYamlConfigEnvironment.Default;
            var entries = env.EnumerateDirectory(tempDir);
            var missingEntries = env.EnumerateDirectory(Path.Combine(tempDir, "missing"));
            var invalidEntries = env.EnumerateDirectory("invalid\0path");

            Assert.Multiple(() =>
            {
                Assert.That(entries, Is.Not.Null);
                Assert.That(entries!.Any(static e => string.Equals(e.Name, "nested", StringComparison.Ordinal) && e.IsDirectory), Is.True);
                Assert.That(entries!.Any(static e => string.Equals(e.Name, "sample.yaml", StringComparison.Ordinal) && !e.IsDirectory), Is.True);
                Assert.That(missingEntries, Is.Null);
                Assert.That(invalidEntries, Is.Null);
                Assert.That(env.FileExists(filePath), Is.True);
                Assert.That(env.FileExists(Path.Combine(tempDir, "absent.yaml")), Is.False);
                Assert.That(env.ReadAllBytes(filePath), Is.EqualTo(expectedBytes));
                Assert.Throws<FileNotFoundException>(() => _ = env.ReadAllBytes(Path.Combine(tempDir, "absent.yaml")));
            });
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }
}
