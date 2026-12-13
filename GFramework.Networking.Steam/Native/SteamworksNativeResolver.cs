// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using Steamworks;

namespace GFramework.Networking.Steam.Native;

/// <summary>
///     为 <c>Steamworks.NET.AnyCPU</c> 提供跨平台原生库预加载、解析器安全注册与 P/Invoke 绑定自检。
/// </summary>
/// <remarks>
///     <para>
///         <c>Steamworks.NET.AnyCPU 2025.x</c> 在 <c>Steamworks.NativeMethods</c> 的静态构造函数中调用
///         <see cref="NativeLibrary.SetDllImportResolver" />。若调用方先占用同一程序集的解析器槽位，
///         会触发 <see cref="InvalidOperationException" /> 并被包装为 <see cref="TypeInitializationException" />。
///     </para>
///     <para>
///         因此本类按固定顺序执行：先从已登记搜索目录预加载原生 <c>steam_api</c> 动态库，再显式触发
///         <c>Steamworks.NativeMethods</c> 静态构造，最后仅在尚未注册解析器时挂载兜底解析器。
///     </para>
/// </remarks>
public static class SteamworksNativeResolver
{
    private const string AnyCpuPrefix = "AnyCPU``";

    private static readonly ConcurrentQueue<string> AdditionalSearchRoots = new();
    private static int _resolverInitialized;
    private static int _nativePreloaded;

    /// <summary>
    ///     注册额外的原生 Steam 库搜索根目录（例如宿主可执行文件目录或引擎构建输出目录）。
    /// </summary>
    /// <param name="searchRoots">候选搜索目录集合；空值与空白项会被忽略。</param>
    public static void RegisterSearchRoots(IEnumerable<string>? searchRoots)
    {
        if (searchRoots is null)
        {
            return;
        }

        foreach (var root in searchRoots)
        {
            if (string.IsNullOrWhiteSpace(root))
            {
                continue;
            }

            AdditionalSearchRoots.Enqueue(root.Trim());
        }
    }

    /// <summary>
    ///     幂等地预加载原生 Steam 动态库并确保 <c>Steamworks.NET</c> 解析器已安全初始化。
    /// </summary>
    /// <param name="additionalSearchRoots">可选的额外原生库搜索目录集合。</param>
    public static void EnsureRegistered(IEnumerable<string>? additionalSearchRoots = null)
    {
        RegisterSearchRoots(additionalSearchRoots);

        var assembly = typeof(SteamAPI).Assembly;
        if (Volatile.Read(ref _nativePreloaded) == 0 && TryPreloadSteamNativeLibrary(assembly))
        {
            Interlocked.Exchange(ref _nativePreloaded, 1);
        }

        if (Interlocked.Exchange(ref _resolverInitialized, 1) != 0)
        {
            return;
        }

        InitializeBuiltinResolverIfPresent(assembly);

        try
        {
            NativeLibrary.SetDllImportResolver(assembly, ResolveSteamNativeLibrary);
        }
        catch (InvalidOperationException)
        {
            // Steamworks.NET.AnyCPU 已在自身静态构造或模块初始化器中注册解析器时保持既有绑定。
        }
    }

    /// <summary>
    ///     验证当前进程的原生 Steamworks P/Invoke 绑定可正常加载并调用，不要求本机已运行 Steam 客户端。
    /// </summary>
    /// <param name="additionalSearchRoots">可选的额外原生库搜索目录集合。</param>
    /// <returns>调用 <c>SteamAPI.IsSteamRunning()</c> 返回的当前 Steam 客户端运行状态。</returns>
    /// <exception cref="DllNotFoundException">无法在当前运行环境定位原生 Steam 动态库时抛出。</exception>
    /// <exception cref="TypeInitializationException">托管与原生绑定初始化失败时抛出。</exception>
    public static bool VerifyNativeBindingsLoadable(IEnumerable<string>? additionalSearchRoots = null)
    {
        EnsureRegistered(additionalSearchRoots);
        return SteamAPI.IsSteamRunning();
    }

    /// <summary>
    ///     将 <c>Steamworks.NET.AnyCPU</c> 的原生库名解析为当前平台对应的文件名与简名。
    /// </summary>
    /// <param name="libraryName">P/Invoke 声明的库名称（支持带 <c>AnyCPU``</c> 前缀）。</param>
    /// <param name="fileName">解析得到的平台动态库文件名（如 <c>steam_api64.dll</c> 或 <c>libsteam_api.so</c>）。</param>
    /// <param name="simpleName">解析得到的平台动态库简名。</param>
    /// <returns>若 <paramref name="libraryName" /> 属于受支持的 Steamworks 原生库则返回 <see langword="true" />。</returns>
    public static bool TryResolveBinaryNames(string? libraryName, out string fileName, out string simpleName)
    {
        return TryResolveBinaryNames(
            libraryName,
            OperatingSystem.IsWindows(),
            OperatingSystem.IsLinux(),
            OperatingSystem.IsMacOS(),
            Environment.Is64BitProcess,
            out fileName,
            out simpleName);
    }

    /// <summary>
    ///     获取当前进程对应的 Steamworks 原生库运行时标识符（如 <c>win-x64</c>、<c>linux-x64</c>、<c>osx-arm64</c>）。
    /// </summary>
    /// <returns>匹配的 RID；不支持的平台返回空字符串。</returns>
    public static string GetCurrentRuntimeIdentifier()
    {
        return ResolveRuntimeIdentifier(
            OperatingSystem.IsWindows(),
            OperatingSystem.IsLinux(),
            OperatingSystem.IsMacOS(),
            RuntimeInformation.ProcessArchitecture);
    }

    /// <summary>
    ///     按给定平台参数解析 Steamworks 原生库文件名与简名（便于跨平台单元测试）。
    /// </summary>
    /// <param name="libraryName">原始库名。</param>
    /// <param name="isWindows">是否为 Windows。</param>
    /// <param name="isLinux">是否为 Linux。</param>
    /// <param name="isMacOS">是否为 macOS。</param>
    /// <param name="is64BitProcess">当前进程是否为 64 位。</param>
    /// <param name="fileName">输出动态库文件名。</param>
    /// <param name="simpleName">输出动态库简名。</param>
    /// <returns>若识别成功则返回 <see langword="true" />。</returns>
    internal static bool TryResolveBinaryNames(
        string? libraryName,
        bool isWindows,
        bool isLinux,
        bool isMacOS,
        bool is64BitProcess,
        out string fileName,
        out string simpleName)
    {
        fileName = string.Empty;
        simpleName = string.Empty;
        if (string.IsNullOrWhiteSpace(libraryName))
        {
            return false;
        }

        var baseName = libraryName.StartsWith(AnyCpuPrefix, StringComparison.Ordinal)
            ? libraryName[AnyCpuPrefix.Length..]
            : libraryName;

        if (!string.Equals(baseName, "steam_api", StringComparison.Ordinal) &&
            !string.Equals(baseName, "sdkencryptedappticket", StringComparison.Ordinal))
        {
            return false;
        }

        if (isWindows)
        {
            simpleName = is64BitProcess ? $"{baseName}64" : baseName;
            fileName = $"{simpleName}.dll";
            return true;
        }

        if (isLinux)
        {
            simpleName = baseName;
            fileName = $"lib{baseName}.so";
            return true;
        }

        if (isMacOS)
        {
            simpleName = baseName;
            fileName = $"lib{baseName}.dylib";
            return true;
        }

        return false;
    }

    /// <summary>
    ///     按给定平台与体系结构解析运行时标识符。
    /// </summary>
    /// <param name="isWindows">是否为 Windows。</param>
    /// <param name="isLinux">是否为 Linux。</param>
    /// <param name="isMacOS">是否为 macOS。</param>
    /// <param name="architecture">进程 CPU 体系结构。</param>
    /// <returns>匹配的 RID，未识别时返回空字符串。</returns>
    internal static string ResolveRuntimeIdentifier(
        bool isWindows,
        bool isLinux,
        bool isMacOS,
        Architecture architecture)
    {
        if (isWindows)
        {
            return architecture == Architecture.X86 ? "win-x86" : "win-x64";
        }

        if (isLinux)
        {
            return architecture == Architecture.Arm64 ? "linux-arm64" : "linux-x64";
        }

        if (isMacOS)
        {
            return architecture == Architecture.Arm64 ? "osx-arm64" : "osx-x64";
        }

        return string.Empty;
    }

    private static bool TryPreloadSteamNativeLibrary(Assembly assembly)
    {
        if (!TryResolveBinaryNames("steam_api", out var fileName, out _))
        {
            return false;
        }

        return TryLoadFromSearchRoots(assembly, fileName, out _);
    }

    private static void InitializeBuiltinResolverIfPresent(Assembly assembly)
    {
        var nativeMethodsType = assembly.GetType("Steamworks.NativeMethods", throwOnError: false);
        if (nativeMethodsType is not null)
        {
            RuntimeHelpers.RunClassConstructor(nativeMethodsType.TypeHandle);
        }
    }

    private static IntPtr ResolveSteamNativeLibrary(string libraryName, Assembly assembly, DllImportSearchPath? searchPath)
    {
        if (!TryResolveBinaryNames(libraryName, out var fileName, out var simpleName))
        {
            return IntPtr.Zero;
        }

        if (TryLoadFromSearchRoots(assembly, fileName, out var loadedHandle))
        {
            return loadedHandle;
        }

        return NativeLibrary.TryLoad(simpleName, assembly, searchPath, out var fallbackHandle)
            ? fallbackHandle
            : IntPtr.Zero;
    }

    private static bool TryLoadFromSearchRoots(Assembly assembly, string fileName, out IntPtr handle)
    {
        var rid = GetCurrentRuntimeIdentifier();
        var searchRoots = CollectSearchRoots(assembly);
        foreach (var root in searchRoots.Distinct(StringComparer.Ordinal))
        {
            if (!string.IsNullOrEmpty(rid))
            {
                var ridPath = Path.Combine(root, "runtimes", rid, "native", fileName);
                if (File.Exists(ridPath) && NativeLibrary.TryLoad(ridPath, out handle))
                {
                    return true;
                }
            }

            var flatPath = Path.Combine(root, fileName);
            if (File.Exists(flatPath) && NativeLibrary.TryLoad(flatPath, out handle))
            {
                return true;
            }
        }

        handle = IntPtr.Zero;
        return false;
    }

    private static List<string> CollectSearchRoots(Assembly assembly)
    {
        var roots = new List<string>(8);
        var assemblyDir = string.IsNullOrEmpty(assembly.Location) ? null : Path.GetDirectoryName(assembly.Location);
        if (!string.IsNullOrEmpty(assemblyDir))
        {
            roots.Add(assemblyDir);
        }

        if (!string.IsNullOrEmpty(AppContext.BaseDirectory))
        {
            roots.Add(AppContext.BaseDirectory);
        }

        foreach (var extra in AdditionalSearchRoots)
        {
            if (!string.IsNullOrEmpty(extra))
            {
                roots.Add(extra);
            }
        }

        return roots;
    }
}
