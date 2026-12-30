// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Input;

namespace GFramework.Godot.Input;

/// <summary>
///     基于 Godot `InputMap` 的非破坏性默认后端实现：
///     更新绑定时仅移除编解码器管理的事件，完整保留动作死区及非编解码原生事件（例如触控、手势或自定义原生事件），
///     并在重置时精确恢复已修改或被擦除的默认动作与死区。
/// </summary>
internal sealed class GodotInputMapBackend : IGodotInputMapBackend
{
    /// <summary>
    ///     封装 Godot <see cref="InputMap" /> 底层操作的内部适配契约，便于在无原生引擎环境下验证非破坏性替换、死区与默认快照恢复语义。
    /// </summary>
    /// <typeparam name="TEvent">输入事件抽象类型（生产环境为 <see cref="InputEvent" />）。</typeparam>
    internal interface INativeInputMap<TEvent>
    {
        /// <summary>获取当前注册的全部动作名称。</summary>
        /// <returns>动作名称列表。</returns>
        IReadOnlyList<string> GetActions();

        /// <summary>判定指定动作是否存在。</summary>
        /// <param name="actionName">动作名称。</param>
        /// <returns>存在返回 <see langword="true" />。</returns>
        bool HasAction(string actionName);

        /// <summary>新增动作并设置初始死区。</summary>
        /// <param name="actionName">动作名称。</param>
        /// <param name="deadzone">初始死区值。</param>
        void AddAction(string actionName, float deadzone = 0.2f);

        /// <summary>移除指定动作。</summary>
        /// <param name="actionName">动作名称。</param>
        void EraseAction(string actionName);

        /// <summary>获取指定动作的死区阈值。</summary>
        /// <param name="actionName">动作名称。</param>
        /// <returns>动作死区。</returns>
        float ActionGetDeadzone(string actionName);

        /// <summary>设置指定动作的死区阈值。</summary>
        /// <param name="actionName">动作名称。</param>
        /// <param name="deadzone">死区值。</param>
        void ActionSetDeadzone(string actionName, float deadzone);

        /// <summary>读取指定动作当前的全部事件列表。</summary>
        /// <param name="actionName">动作名称。</param>
        /// <returns>动作当前绑定的事件快照。</returns>
        IReadOnlyList<TEvent> ActionGetEvents(string actionName);

        /// <summary>从指定动作中移除单个事件（保留其余非编解码事件与死区）。</summary>
        /// <param name="actionName">动作名称。</param>
        /// <param name="inputEvent">待移除的事件实例。</param>
        void ActionEraseEvent(string actionName, TEvent inputEvent);

        /// <summary>向指定动作追加单个事件。</summary>
        /// <param name="actionName">动作名称。</param>
        /// <param name="inputEvent">待追加的事件实例。</param>
        void ActionAddEvent(string actionName, TEvent inputEvent);

        /// <summary>尝试将原生事件解码为框架绑定描述；非编解码管理事件返回 <see langword="false" />。</summary>
        /// <param name="inputEvent">原生输入事件。</param>
        /// <param name="binding">解码后的绑定描述。</param>
        /// <returns>属于编解码器管理的事件返回 <see langword="true" />。</returns>
        bool TryCreateBinding(TEvent inputEvent, out InputBindingDescriptor binding);

        /// <summary>将框架绑定描述编码为原生输入事件。</summary>
        /// <param name="binding">框架绑定描述。</param>
        /// <returns>生成的原生事件实例。</returns>
        TEvent CreateInputEvent(InputBindingDescriptor binding);
    }

    private readonly IGodotInputMapBackend _core;

    /// <summary>
    ///     初始化后端，并捕获当前 `InputMap` 作为默认快照。
    /// </summary>
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Requires live Godot native engine runtime.")]
    public GodotInputMapBackend()
        : this(new GodotInputMapBackendCore<InputEvent>(GodotEngineNativeInputMap.Instance))
    {
    }

    private GodotInputMapBackend(IGodotInputMapBackend core)
    {
        _core = core;
    }

    /// <summary>使用自定义底层映射适配创建可测试的后端实例。</summary>
    /// <typeparam name="TEvent">测试事件类型。</typeparam>
    /// <param name="nativeMap">底层映射适配器。</param>
    /// <returns>封装非破坏性替换与重置语义的后端实例。</returns>
    internal static IGodotInputMapBackend CreateForTesting<TEvent>(INativeInputMap<TEvent> nativeMap) =>
        new GodotInputMapBackend(new GodotInputMapBackendCore<TEvent>(nativeMap));

    /// <inheritdoc />
    public IReadOnlyList<string> GetActionNames() => _core.GetActionNames();

    /// <inheritdoc />
    public IReadOnlyList<InputBindingDescriptor> GetBindings(string actionName) => _core.GetBindings(actionName);

    /// <inheritdoc />
    public void SetBindings(string actionName, IReadOnlyList<InputBindingDescriptor> bindings) => _core.SetBindings(actionName, bindings);

    /// <inheritdoc />
    public void ResetAction(string actionName) => _core.ResetAction(actionName);

    /// <inheritdoc />
    public void ResetAll() => _core.ResetAll();

    private sealed class GodotInputMapBackendCore<TEvent> : IGodotInputMapBackend
    {
        private sealed record ActionDefaultSnapshot(
            float Deadzone,
            List<InputBindingDescriptor> Bindings,
            List<TEvent> NonCodecEvents);

        private readonly INativeInputMap<TEvent> _nativeMap;
        private readonly Dictionary<string, ActionDefaultSnapshot> _defaults;

        /// <summary>初始化基于抽象底层输入映射的后端核心并捕获默认快照。</summary>
        /// <param name="nativeMap">底层原生输入映射适配器。</param>
        public GodotInputMapBackendCore(INativeInputMap<TEvent> nativeMap)
        {
            _nativeMap = nativeMap ?? throw new ArgumentNullException(nameof(nativeMap));
            _defaults = new Dictionary<string, ActionDefaultSnapshot>(StringComparer.Ordinal);
            foreach (var actionName in _nativeMap.GetActions())
            {
                _defaults[actionName] = CaptureActionSnapshot(actionName);
            }
        }

        /// <inheritdoc />
        public IReadOnlyList<string> GetActionNames() => _nativeMap.GetActions();

        /// <inheritdoc />
        public IReadOnlyList<InputBindingDescriptor> GetBindings(string actionName)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(actionName);

            if (!_nativeMap.HasAction(actionName))
            {
                return [];
            }

            var bindings = new List<InputBindingDescriptor>();
            foreach (var inputEvent in _nativeMap.ActionGetEvents(actionName))
            {
                if (_nativeMap.TryCreateBinding(inputEvent, out var binding))
                {
                    bindings.Add(binding);
                }
            }

            return bindings;
        }

        /// <inheritdoc />
        public void SetBindings(string actionName, IReadOnlyList<InputBindingDescriptor> bindings)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(actionName);
            ArgumentNullException.ThrowIfNull(bindings);

            if (!_nativeMap.HasAction(actionName))
            {
                var deadzone = _defaults.TryGetValue(actionName, out var defaultSnapshot)
                    ? defaultSnapshot.Deadzone
                    : 0.2f;
                _nativeMap.AddAction(actionName, deadzone);
            }

            // 仅移除由编解码器管理的事件，严禁调用 ActionEraseEvents 清空动作全部事件，
            // 从而完整保留非编解码事件（如触控/手势/自定义事件）与动作死区。
            var existingEvents = _nativeMap.ActionGetEvents(actionName);
            for (var i = 0; i < existingEvents.Count; i++)
            {
                if (_nativeMap.TryCreateBinding(existingEvents[i], out _))
                {
                    _nativeMap.ActionEraseEvent(actionName, existingEvents[i]);
                }
            }

            foreach (var binding in bindings)
            {
                if (binding.BindingKind == InputBindingKind.Unbound)
                {
                    continue;
                }

                _nativeMap.ActionAddEvent(actionName, _nativeMap.CreateInputEvent(binding));
            }
        }

        /// <inheritdoc />
        public void ResetAction(string actionName)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(actionName);

            if (_defaults.TryGetValue(actionName, out var defaultSnapshot))
            {
                var recreated = !_nativeMap.HasAction(actionName);
                if (recreated)
                {
                    _nativeMap.AddAction(actionName, defaultSnapshot.Deadzone);
                    foreach (var preserved in defaultSnapshot.NonCodecEvents)
                    {
                        _nativeMap.ActionAddEvent(actionName, preserved);
                    }
                }
                else
                {
                    _nativeMap.ActionSetDeadzone(actionName, defaultSnapshot.Deadzone);
                }

                SetBindings(actionName, defaultSnapshot.Bindings);
                return;
            }

            if (_nativeMap.HasAction(actionName))
            {
                // 默认快照中不存在的运行时新增动作在重置后应移除，使实时 InputMap 与项目默认基线一致。
                _nativeMap.EraseAction(actionName);
            }
        }

        /// <inheritdoc />
        public void ResetAll()
        {
            // 合并当前实时动作与初始默认动作键集合，确保运行期被擦除的默认动作也能在 ResetAll 中恢复。
            var actionNames = new HashSet<string>(GetActionNames(), StringComparer.Ordinal);
            actionNames.UnionWith(_defaults.Keys);
            foreach (var actionName in actionNames)
            {
                ResetAction(actionName);
            }
        }

        private ActionDefaultSnapshot CaptureActionSnapshot(string actionName)
        {
            var deadzone = _nativeMap.ActionGetDeadzone(actionName);
            var bindings = new List<InputBindingDescriptor>();
            var nonCodecEvents = new List<TEvent>();
            foreach (var inputEvent in _nativeMap.ActionGetEvents(actionName))
            {
                if (_nativeMap.TryCreateBinding(inputEvent, out var binding))
                {
                    bindings.Add(binding);
                }
                else
                {
                    nonCodecEvents.Add(inputEvent);
                }
            }

            return new ActionDefaultSnapshot(deadzone, bindings, nonCodecEvents);
        }
    }

    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Invokes live Godot InputMap native APIs.")]
    private sealed class GodotEngineNativeInputMap : INativeInputMap<InputEvent>
    {
        /// <summary>获取全局唯一的 Godot 引擎 <see cref="InputMap" /> 适配器单例。</summary>
        public static readonly GodotEngineNativeInputMap Instance = new();

        /// <inheritdoc />
        public IReadOnlyList<string> GetActions() => [.. InputMap.GetActions().Select(static action => action.ToString())];

        /// <inheritdoc />
        public bool HasAction(string actionName) => InputMap.HasAction(actionName);

        /// <inheritdoc />
        public void AddAction(string actionName, float deadzone = 0.2f) => InputMap.AddAction(actionName, deadzone);

        /// <inheritdoc />
        public void EraseAction(string actionName) => InputMap.EraseAction(actionName);

        /// <inheritdoc />
        public float ActionGetDeadzone(string actionName) => InputMap.ActionGetDeadzone(actionName);

        /// <inheritdoc />
        public void ActionSetDeadzone(string actionName, float deadzone) => InputMap.ActionSetDeadzone(actionName, deadzone);

        /// <inheritdoc />
        public IReadOnlyList<InputEvent> ActionGetEvents(string actionName) => [.. InputMap.ActionGetEvents(actionName)];

        /// <inheritdoc />
        public void ActionEraseEvent(string actionName, InputEvent inputEvent) => InputMap.ActionEraseEvent(actionName, inputEvent);

        /// <inheritdoc />
        public void ActionAddEvent(string actionName, InputEvent inputEvent) => InputMap.ActionAddEvent(actionName, inputEvent);

        /// <inheritdoc />
        public bool TryCreateBinding(InputEvent inputEvent, out InputBindingDescriptor binding) =>
            GodotInputBindingCodec.TryCreateBinding(inputEvent, out binding);

        /// <inheritdoc />
        public InputEvent CreateInputEvent(InputBindingDescriptor binding) =>
            GodotInputBindingCodec.CreateInputEvent(binding);
    }
}
