// Copyright (c) 2026 GeWuYou
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
// 
//     http://www.apache.org/licenses/LICENSE-2.0
// 
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.

namespace GFramework.Game.Abstractions.Setting.Data;

/// <summary>
///     本地化设置类，用于管理游戏的语言本地化配置
///     实现了ISettingsData接口提供设置数据功能，实现IVersioned接口提供版本控制功能
/// </summary>
public class LocalizationSettings : ISettingsData, ICloneable
{
    private readonly string _defaultLanguage;

    /// <summary>
    ///     使用历史默认语言（<c>"简体中文"</c>）初始化本地化设置，保持既有构造与反序列化完全兼容。
    /// </summary>
    public LocalizationSettings()
        : this(options: null)
    {
    }

    /// <summary>
    ///     使用可选配置初始化本地化设置，允许项目自定义默认语言与重置目标而不破坏既有默认值契约。
    /// </summary>
    /// <param name="options">可选的本地化设置配置；为 <see langword="null" /> 时使用历史默认语言 <c>"简体中文"</c>。</param>
    public LocalizationSettings(LocalizationSettingsOptions? options)
    {
        _defaultLanguage = options is null
            ? LocalizationSettingsOptions.LegacyDefaultLanguage
            : options.ResolveDefaultLanguage();
        Language = _defaultLanguage;
    }

    /// <summary>
    ///     获取当前实例配置的默认语言（由构造函数选项确定，默认 <c>"简体中文"</c>）。
    /// </summary>
    public string DefaultLanguage => _defaultLanguage;

    /// <summary>
    ///     获取或设置当前使用的语言
    /// </summary>
    /// <value>默认值为"简体中文"（或在传入 <see cref="LocalizationSettingsOptions" /> 时为其指定的默认语言）</value>
    public string Language
    {
        get; set;
    }

    /// <summary>
    ///     重置本地化设置到默认状态
    ///     将Language属性恢复为当前实例配置的默认语言（默认"简体中文"）
    /// </summary>
    public virtual void Reset()
    {
        Language = _defaultLanguage;
    }

    /// <summary>
    ///     获取或设置设置数据的版本号
    /// </summary>
    public int Version { get; set; } = 1;

    /// <summary>
    ///     获取或设置设置数据最后修改的时间
    /// </summary>
    public DateTime LastModified { get; set; } = DateTime.UtcNow;

    /// <summary>
    ///     从指定的数据源加载本地化设置
    /// </summary>
    /// <param name="source">要从中加载设置的源对象</param>
    /// <remarks>
    ///     该方法仅处理类型为LocalizationSettings的对象，
    ///     如果源对象不是LocalizationSettings类型，则直接返回不执行任何操作
    /// </remarks>
    public virtual void LoadFrom(ISettingsData source)
    {
        if (source is not LocalizationSettings settings)
            return;

        Language = settings.Language;
        Version = settings.Version;
        LastModified = settings.LastModified;
    }

    /// <summary>
    ///     创建脱离当前实例的本地化设置独立副本。
    /// </summary>
    /// <returns>新的 <see cref="LocalizationSettings" /> 副本。</returns>
    public virtual object Clone()
    {
        var copy = new LocalizationSettings(new LocalizationSettingsOptions { DefaultLanguage = _defaultLanguage });
        copy.LoadFrom(this);
        return copy;
    }
}
