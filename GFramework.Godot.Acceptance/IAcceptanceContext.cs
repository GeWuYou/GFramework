// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Acceptance;

/// <summary>
///     可注入 DI 容器的只读验收与命令行上下文契约，避免业务服务直接重复解析 <c>OS.GetCmdlineUserArgs()</c>。
/// </summary>
public interface IAcceptanceContext
{
    /// <summary>获取当前运行是否处于隔离验收模式（内存存储、静音与隔离网络/发现）。</summary>
    bool IsIsolated
    {
        get;
    }

    /// <summary>获取启动时捕获的只读用户命令行参数副本。</summary>
    IReadOnlyList<string> Arguments
    {
        get;
    }

    /// <summary>检查命令行参数中是否精确包含指定标志。</summary>
    /// <param name="flag">完整参数名。</param>
    /// <returns>包含时返回 <see langword="true" />。</returns>
    bool Has(string flag);

    /// <summary>读取紧跟在指定标志之后的非标志参数值；不存在或缺失值时返回 <see langword="null" />。</summary>
    /// <param name="flag">完整参数名。</param>
    /// <returns>参数值或 <see langword="null" />。</returns>
    string? Value(string flag);

    /// <summary>
    ///     按已声明的标志规格校验当前命令行参数，检测未知标志、缺失必需值及未预期的孤立位置参数。
    /// </summary>
    /// <param name="specs">宿主声明的合法标志规格集合（内置 <c>--smoke</c>/<c>--capture</c>/<c>--capture-dir</c> 会自动合并）。</param>
    /// <returns>结构化校验结果。</returns>
    AcceptanceValidationResult ValidateArguments(IEnumerable<AcceptanceFlagSpec>? specs = null);
}
