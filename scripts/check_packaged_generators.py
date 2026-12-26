# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Compile a temporary consumer against locally packed modules, outside repository build imports."""

import argparse
import json
from pathlib import Path
import subprocess
import tempfile
import xml.etree.ElementTree as ET
import zipfile

MODULES = ("Core", "Cqrs", "Game", "Game.Yaml", "Godot", "Core.SourceGenerators",
           "Cqrs.SourceGenerators", "Game.SourceGenerators", "Godot.SourceGenerators")

SOURCE = """using System;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.SourceGenerators.Abstractions.Bases;
using GFramework.Cqrs;
using GFramework.Cqrs.Abstractions.Cqrs;
using GFramework.Game.Config.Generated;
using GFramework.Godot.SourceGenerators.Abstractions;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();
services.AddCqrsRuntime();
services.AddCqrsHandlers(GFramework.Generated.Cqrs.CqrsRegistration.CreateRegistry());
await using var provider = services.BuildServiceProvider();
var result = await provider.GetRequiredService<ICqrsRuntime>().SendAsync(new Read());
if (result != 42) throw new InvalidOperationException("Generated handler returned the wrong value.");
Console.WriteLine("GENERATOR_CONSUMER_PASS");

[Priority(42)]
public partial class Ordered { }
public sealed record Read : IRequest<int>;
public sealed class Handler : IRequestHandler<Read, int>
{
    public ValueTask<int> Handle(Read request, CancellationToken cancellationToken)
        => new(new MonsterConfig { Id = new Ordered().Priority }.Id);
}
public partial class Panel : Godot.Control
{
    [GetNode] private Godot.Button _confirmButton = null!;
    public Godot.Button Button => _confirmButton;
}
"""


def identify(feed):
    versions = {}
    for path in feed.glob("*.nupkg"):
        with zipfile.ZipFile(path) as package:
            manifest, = [key for key in package.namelist() if key.endswith(".nuspec")]
            metadata = ET.fromstring(package.read(manifest)).find("{*}metadata")
            name = metadata.findtext("{*}id")
            if name in versions:
                raise ValueError(f"Multiple versions of {name}")
            versions[name] = metadata.findtext("{*}version")
    return versions


def check(feed, dependencies):
    versions = identify(feed)
    with tempfile.TemporaryDirectory() as folder:
        root = Path(folder)
        project = ET.Element("Project", Sdk="Microsoft.NET.Sdk")
        props = ET.SubElement(project, "PropertyGroup")
        for key, value in dict(OutputType="Exe", TargetFramework="net10.0", Nullable="enable",
                               ImplicitUsings="disable", EmitCompilerGeneratedFiles="true").items():
            ET.SubElement(props, key).text = value
        refs = ET.SubElement(project, "ItemGroup")
        for module in MODULES:
            name = "GeWuYou.GFramework." + module
            ET.SubElement(refs, "PackageReference", Include=name, Version=f"[{versions[name]}]")
        ET.ElementTree(project).write(root / "Consumer.csproj")
        (root / "Program.cs").write_text(SOURCE, encoding="utf-8")
        (root / "schemas").mkdir()
        (root / "schemas/monster.schema.json").write_text(json.dumps({
            "type": "object", "properties": {"id": {"type": "integer"}}, "required": ["id"]}), encoding="utf-8")
        # An ordinary CI pack may share its version with a public release. Pin all
        # framework IDs to the local feed and isolate the cache for this consumer.
        config = ET.Element("configuration")
        sources = ET.SubElement(config, "packageSources")
        ET.SubElement(sources, "clear")
        mapping = ET.SubElement(config, "packageSourceMapping")
        for key, source, pattern in (("candidate", str(feed), "GeWuYou.GFramework*"),
                                     ("dependencies", dependencies, "*")):
            ET.SubElement(sources, "add", key=key, value=source)
            ET.SubElement(ET.SubElement(mapping, "packageSource", key=key), "package", pattern=pattern)
        ET.ElementTree(config).write(root / "NuGet.Config")
        cache = root / "packages"
        subprocess.run(["dotnet", "restore", "--packages", str(cache), "--configfile", "NuGet.Config"], cwd=root, check=True)
        for name, version in versions.items():
            filename = f"{name}.{version}.nupkg"
            file = cache / name.lower() / version.lower() / filename.lower()
            if name in {"GeWuYou.GFramework." + module for module in MODULES} and not file.is_file():
                raise ValueError(f"Missing required package: {filename}")
            if file.exists() and file.read_bytes() != (feed / filename).read_bytes():
                raise ValueError(f"Unexpected cached package: {filename}")
        subprocess.run(["dotnet", "run", "--no-restore", "-c", "Release"], cwd=root, check=True)
        generated = root / "obj/Release/net10.0/generated"
        if not any("GetNodeGenerator" in str(file) for file in generated.rglob("*.cs")):
            raise ValueError("Missing Godot generator output")
        runtime = json.loads((root / "bin/Release/net10.0/Consumer.deps.json").read_text())
        if any(name.startswith("Microsoft.CodeAnalysis") for name in runtime["libraries"]):
            raise ValueError("Compiler dependencies leaked into runtime")
        output_dir = root / "bin/Release/net10.0"
        leaked_generator_dlls = sorted(
            dll.name
            for dll in output_dir.glob("*.dll")
            if dll.name == "GFramework.SourceGenerators.Common.dll"
            or ("SourceGenerators" in dll.name and not dll.name.endswith(".SourceGenerators.Abstractions.dll"))
        )
        if leaked_generator_dlls:
            raise ValueError(
                "Source generator assemblies leaked into consumer runtime output: "
                + ", ".join(leaked_generator_dlls)
            )


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("feed", type=Path)
    parser.add_argument("--dependencies", default="https://api.nuget.org/v3/index.json")
    args = parser.parse_args()
    check(args.feed.resolve(), args.dependencies)
