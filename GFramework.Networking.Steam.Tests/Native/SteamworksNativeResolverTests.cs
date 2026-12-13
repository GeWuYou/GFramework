// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;
using GFramework.Networking.Steam.Native;
using NUnit.Framework;

namespace GFramework.Networking.Steam.Tests.Native;

/// <summary>
///     验证 <see cref="SteamworksNativeResolver" /> 的跨平台库名解析、RID 映射与真实原生 P/Invoke 绑定可加载契约。
/// </summary>
[TestFixture]
[Category("Contract")]
public sealed class SteamworksNativeResolverTests
{
    [Test]
    public void TryResolveBinaryNamesShouldMapWindowsLinuxAndMacOsTargets()
    {
        Assert.That(
            SteamworksNativeResolver.TryResolveBinaryNames("AnyCPU``steam_api", isWindows: true, isLinux: false, isMacOS: false, is64BitProcess: true, out var win64File, out var win64Simple),
            Is.True);
        Assert.That(win64File, Is.EqualTo("steam_api64.dll"));
        Assert.That(win64Simple, Is.EqualTo("steam_api64"));

        Assert.That(
            SteamworksNativeResolver.TryResolveBinaryNames("steam_api", isWindows: true, isLinux: false, isMacOS: false, is64BitProcess: false, out var win32File, out var win32Simple),
            Is.True);
        Assert.That(win32File, Is.EqualTo("steam_api.dll"));
        Assert.That(win32Simple, Is.EqualTo("steam_api"));

        Assert.That(
            SteamworksNativeResolver.TryResolveBinaryNames("AnyCPU``steam_api", isWindows: false, isLinux: true, isMacOS: false, is64BitProcess: true, out var linuxFile, out var linuxSimple),
            Is.True);
        Assert.That(linuxFile, Is.EqualTo("libsteam_api.so"));
        Assert.That(linuxSimple, Is.EqualTo("steam_api"));

        Assert.That(
            SteamworksNativeResolver.TryResolveBinaryNames("sdkencryptedappticket", isWindows: false, isLinux: false, isMacOS: true, is64BitProcess: true, out var macFile, out var macSimple),
            Is.True);
        Assert.That(macFile, Is.EqualTo("libsdkencryptedappticket.dylib"));
        Assert.That(macSimple, Is.EqualTo("sdkencryptedappticket"));

        Assert.That(
            SteamworksNativeResolver.TryResolveBinaryNames("unrelated_lib", isWindows: false, isLinux: true, isMacOS: false, is64BitProcess: true, out _, out _),
            Is.False);
    }

    [Test]
    public void ResolveRuntimeIdentifierShouldMapSupportedPlatforms()
    {
        Assert.That(SteamworksNativeResolver.ResolveRuntimeIdentifier(isWindows: true, isLinux: false, isMacOS: false, Architecture.X64), Is.EqualTo("win-x64"));
        Assert.That(SteamworksNativeResolver.ResolveRuntimeIdentifier(isWindows: true, isLinux: false, isMacOS: false, Architecture.X86), Is.EqualTo("win-x86"));
        Assert.That(SteamworksNativeResolver.ResolveRuntimeIdentifier(isWindows: false, isLinux: true, isMacOS: false, Architecture.X64), Is.EqualTo("linux-x64"));
        Assert.That(SteamworksNativeResolver.ResolveRuntimeIdentifier(isWindows: false, isLinux: true, isMacOS: false, Architecture.Arm64), Is.EqualTo("linux-arm64"));
        Assert.That(SteamworksNativeResolver.ResolveRuntimeIdentifier(isWindows: false, isLinux: false, isMacOS: true, Architecture.Arm64), Is.EqualTo("osx-arm64"));
    }

    [Test]
    public void VerifyNativeBindingsLoadableShouldLoadSteamApiWithoutResolverConflict()
    {
        Assert.DoesNotThrow(() =>
        {
            _ = SteamworksNativeResolver.VerifyNativeBindingsLoadable();
        });
    }
}
