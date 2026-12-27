// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Text.Json;
using NUnit.Framework;

namespace GFramework.Tools.ApiDocExtractor.Tests;

/// <summary>
///     Unit tests verifying <see cref="ApiMetadataJsonWriter" /> serialization matches the downstream JSON contract.
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class ApiMetadataJsonWriterTests
{
    private const string FixtureNamespace = "GFramework.Tools.ApiDocExtractor.Tests";
    private const string FixtureDocPrefix = $"{FixtureNamespace}.VisibilityAndModifierFixture";

    /// <summary>
    ///     Verifies <see cref="ApiMetadataJsonWriter.Serialize" /> round-trips assembly, type, and member metadata accurately.
    /// </summary>
    [Test]
    public void Serialize_Should_ProduceExpectedJsonContract()
    {
        var extracted = AssemblyMetadataExtractor.Extract(typeof(VisibilityAndModifierFixture).Assembly.Location);
        var report = new ApiMetadataReport([extracted]);
        var json = ApiMetadataJsonWriter.Serialize(report);

        using var document = JsonDocument.Parse(json);
        var assemblies = document.RootElement.GetProperty("assemblies");
        var assembly = assemblies[0];
        var fixtureJson = FindJsonType(assembly.GetProperty("types"), $"T:{FixtureDocPrefix}");

        Assert.Multiple(() =>
        {
            Assert.That(assemblies.GetArrayLength(), Is.EqualTo(1));
            Assert.That(assembly.GetProperty("assemblyName").GetString(), Is.EqualTo("GFramework.Tools.ApiDocExtractor.Tests"));
            Assert.That(assembly.GetProperty("dllPath").GetString(), Is.EqualTo(extracted.DllPath));
            Assert.That(fixtureJson.GetProperty("namespace").GetString(), Is.EqualTo(FixtureNamespace));
            Assert.That(fixtureJson.GetProperty("displayName").GetString(), Is.EqualTo("VisibilityAndModifierFixture"));
            Assert.That(fixtureJson.GetProperty("typeParams").GetArrayLength(), Is.Zero);
            Assert.That(fixtureJson.GetProperty("kind").GetString(), Is.EqualTo("class"));
            Assert.That(fixtureJson.GetProperty("declaration").GetString(), Is.EqualTo("public class VisibilityAndModifierFixture"));
            Assert.That(
                FindJsonMemberSignature(
                    fixtureJson.GetProperty("members"),
                    $"M:{FixtureDocPrefix}.TryGet(System.String,System.String@)"),
                Is.EqualTo("bool TryGet(string key, out string text)"));
            Assert.That(
                FindJsonMemberSignature(
                    fixtureJson.GetProperty("members"),
                    $"M:{FixtureDocPrefix}.Echo``1(``0)"),
                Is.EqualTo("T Echo<T>(T value)"));
        });
    }

    /// <summary>
    ///     Finds a serialized type object in a JSON array by its <c>docId</c> property.
    /// </summary>
    private static JsonElement FindJsonType(JsonElement typesArray, string docId)
    {
        foreach (var item in typesArray.EnumerateArray())
        {
            if (string.Equals(item.GetProperty("docId").GetString(), docId, StringComparison.Ordinal))
            {
                return item;
            }
        }

        throw new AssertionException($"Type '{docId}' not found in serialized JSON.");
    }

    /// <summary>
    ///     Finds a serialized member signature in a JSON array by its <c>docId</c> property.
    /// </summary>
    private static string? FindJsonMemberSignature(JsonElement membersArray, string docId)
    {
        foreach (var item in membersArray.EnumerateArray())
        {
            if (string.Equals(item.GetProperty("docId").GetString(), docId, StringComparison.Ordinal))
            {
                return item.GetProperty("signature").GetString();
            }
        }

        throw new AssertionException($"Member '{docId}' not found in serialized JSON.");
    }
}
