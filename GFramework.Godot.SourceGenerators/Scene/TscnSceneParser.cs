// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using GFramework.SourceGenerators.Common.Incremental;

namespace GFramework.Godot.SourceGenerators.Scene;

/// <summary>
///     解析 Godot 4 文本场景文件（<c>.tscn</c>）为纯值相等模型，供 <c>[SceneTree]</c> 与 <c>[GetNode]</c> 校验共享使用。
/// </summary>
internal static class TscnSceneParser
{
    /// <summary>
    ///     解析单个 <c>.tscn</c> 附加文本。
    /// </summary>
    /// <param name="file">附加场景文件。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>纯值相等的场景模型。</returns>
    public static TscnSceneModel Parse(AdditionalText file, CancellationToken cancellationToken)
    {
        var normalizedFilePath = NormalizePath(file.Path);
        var text = file.GetText(cancellationToken);
        if (text is null)
        {
            return new TscnSceneModel(
                normalizedFilePath,
                Path.GetFileName(file.Path),
                RootScriptResourcePath: null,
                EquatableArray<TscnNodeModel>.Empty);
        }

        var extResources = new Dictionary<string, string>(StringComparer.Ordinal);
        var nodes = ImmutableArray.CreateBuilder<TscnNodeModel>();
        var state = new SceneParseAccumulator(extResources, nodes);

        foreach (var line in text.Lines)
        {
            state.ProcessLine(line.ToString());
        }

        state.FlushCurrentNode();

        return new TscnSceneModel(
            normalizedFilePath,
            Path.GetFileName(file.Path),
            state.RootScriptPath,
            new EquatableArray<TscnNodeModel>(nodes.ToImmutable()),
            state.RootGodotType,
            state.RootInstanceScenePath,
            state.RootHasExplicitScript);
    }

    /// <summary>
    ///     按显式场景路径或脚本路径/蛇形文件名从场景集合中匹配目标 <c>.tscn</c>。
    /// </summary>
    /// <param name="scenes">已解析的 <c>.tscn</c> 场景集合。</param>
    /// <param name="explicitScenePath">可选的显式场景路径或文件名。</param>
    /// <param name="typeName">目标 C# 节点类型名。</param>
    /// <param name="classSourceFilePath">目标 C# 源文件路径（用于匹配根节点脚本与同目录场景）。</param>
    /// <returns>匹配到的候选场景列表。</returns>
    public static List<TscnSceneModel> FindMatchingScenes(
        EquatableArray<TscnSceneModel> scenes,
        string? explicitScenePath,
        string typeName,
        string? classSourceFilePath)
    {
        if (scenes.IsDefaultOrEmpty)
            return [];

        if (!string.IsNullOrWhiteSpace(explicitScenePath))
            return MatchByExplicitPath(scenes, explicitScenePath!);

        var scriptMatches = MatchByRootScript(scenes, typeName, classSourceFilePath);
        if (scriptMatches.Count > 0)
            return scriptMatches;

        return MatchBySiblingFileName(scenes, typeName, classSourceFilePath);
    }

    /// <summary>
    ///     规范化路径分隔符为正斜杠并移除前导 <c>res://</c>。
    /// </summary>
    /// <param name="path">待规范化的 Godot 资源路径或文件系统路径。</param>
    /// <returns>去除前导 <c>res://</c> 与前导斜杠后的相对路径。</returns>
    public static string NormalizeResourceSuffix(string path)
    {
        var normalized = NormalizePath(path).Trim();
        if (normalized.StartsWith("res://", StringComparison.OrdinalIgnoreCase))
            normalized = normalized.Substring("res://".Length);
        return normalized.TrimStart('/');
    }

    /// <summary>
    ///     规范化文件系统路径分隔符为正斜杠。
    /// </summary>
    /// <param name="path">原始路径字符串。</param>
    /// <returns>统一使用正斜杠分隔的路径字符串。</returns>
    public static string NormalizePath(string path) => path.Replace('\\', '/');

    /// <summary>
    ///     按规范化后的 <c>res://</c> 后缀在已解析场景列表中查找唯一匹配项；
    ///     若存在多个同后缀候选则返回 <see langword="null" /> 以保守回退，避免静默选错同名子场景。
    /// </summary>
    /// <param name="scenes">已解析的场景集合。</param>
    /// <param name="normalizedSuffix">规范化后的相对资源路径后缀。</param>
    /// <returns>唯一匹配的场景模型，或 <see langword="null" />。</returns>
    public static TscnSceneModel? FindSingleSceneByResourceSuffix(
        EquatableArray<TscnSceneModel> scenes,
        string normalizedSuffix)
    {
        var withSlash = "/" + normalizedSuffix;
        TscnSceneModel? matched = null;

        foreach (var scene in scenes)
        {
            if (!string.Equals(scene.FilePath, normalizedSuffix, StringComparison.OrdinalIgnoreCase) &&
                !scene.FilePath.EndsWith(withSlash, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (matched.HasValue)
                return null;

            matched = scene;
        }

        return matched;
    }

    /// <summary>
    ///     解析场景的有效节点列表；当场景为继承场景（根节点包含 <c>instance=ExtResource(...)</c>）时，
    ///     沿继承链自基场景向派生场景合并节点定义与属性覆盖，避免重复碰撞并保留基场景类型与唯一名声明。
    /// </summary>
    /// <param name="scene">目标场景模型。</param>
    /// <param name="scenes">当前编译中所有已解析的场景集合。</param>
    /// <returns>合并后的有效节点不可变列表。</returns>
    public static ImmutableArray<TscnNodeModel> ResolveEffectiveNodes(
        TscnSceneModel scene,
        EquatableArray<TscnSceneModel> scenes)
    {
        if (string.IsNullOrWhiteSpace(scene.RootInstanceSceneResourcePath))
        {
            return scene.Nodes.AsImmutableArray();
        }

        var chain = BuildInheritanceChain(scene, scenes);
        if (chain.Count == 1)
        {
            return scene.Nodes.AsImmutableArray();
        }

        // 自最顶层基场景向当前派生场景合并，相同 RelativePath 的派生声明原地覆写而非追加重复节点。
        var merged = new List<TscnNodeModel>();
        var indexByPath = new Dictionary<string, int>(StringComparer.Ordinal);

        for (var i = chain.Count - 1; i >= 0; i--)
        {
            foreach (var node in chain[i].Nodes)
            {
                if (indexByPath.TryGetValue(node.RelativePath, out var existingIndex))
                {
                    merged[existingIndex] = MergeInheritedNode(merged[existingIndex], node);
                }
                else
                {
                    indexByPath.Add(node.RelativePath, merged.Count);
                    merged.Add(node);
                }
            }
        }

        return [.. merged];
    }

    private static List<TscnSceneModel> BuildInheritanceChain(
        TscnSceneModel scene,
        EquatableArray<TscnSceneModel> scenes)
    {
        const int maxDepth = 16;
        var chain = new List<TscnSceneModel> { scene };
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            NormalizeResourceSuffix(scene.FilePath),
        };
        var current = scene;

        for (var depth = 0; depth < maxDepth; depth++)
        {
            if (string.IsNullOrWhiteSpace(current.RootInstanceSceneResourcePath))
            {
                break;
            }

            var baseSuffix = NormalizeResourceSuffix(current.RootInstanceSceneResourcePath!);
            if (string.IsNullOrEmpty(baseSuffix) || !visited.Add(baseSuffix))
            {
                break;
            }

            var baseScene = FindSingleSceneByResourceSuffix(scenes, baseSuffix);
            if (!baseScene.HasValue)
            {
                break;
            }

            chain.Add(baseScene.Value);
            current = baseScene.Value;
        }

        return chain;
    }

    private static TscnNodeModel MergeInheritedNode(TscnNodeModel baseNode, TscnNodeModel overrideNode)
    {
        var godotType = !string.IsNullOrEmpty(overrideNode.GodotType)
            ? overrideNode.GodotType
            : baseNode.GodotType;
        var isUniqueName = overrideNode.HasExplicitUniqueNameAssignment
            ? overrideNode.IsUniqueName
            : baseNode.IsUniqueName;
        var hasExplicitUnique = baseNode.HasExplicitUniqueNameAssignment || overrideNode.HasExplicitUniqueNameAssignment;
        var isInstanced = overrideNode.IsInstancedScene || baseNode.IsInstancedScene;
        var instancePath = !string.IsNullOrWhiteSpace(overrideNode.InstanceSceneResourcePath)
            ? overrideNode.InstanceSceneResourcePath
            : baseNode.InstanceSceneResourcePath;
        var hasExplicitScript = overrideNode.HasExplicitScriptAssignment || baseNode.HasExplicitScriptAssignment;
        var scriptPath = overrideNode.HasExplicitScriptAssignment
            ? overrideNode.ScriptResourcePath
            : baseNode.ScriptResourcePath;

        return new TscnNodeModel(
            baseNode.Name,
            baseNode.RelativePath,
            godotType,
            isUniqueName,
            isInstanced,
            scriptPath,
            instancePath,
            hasExplicitScript,
            hasExplicitUnique);
    }

    private static List<TscnSceneModel> MatchByExplicitPath(
        EquatableArray<TscnSceneModel> scenes,
        string explicitScenePath)
    {
        var target = NormalizeResourceSuffix(explicitScenePath);
        var targetWithSlash = "/" + target;
        var matches = new List<TscnSceneModel>();

        foreach (var scene in scenes)
        {
            if (string.Equals(scene.FilePath, target, StringComparison.OrdinalIgnoreCase) ||
                scene.FilePath.EndsWith(targetWithSlash, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(scene.FileName, target, StringComparison.OrdinalIgnoreCase))
            {
                matches.Add(scene);
            }
        }

        return matches;
    }

    private static List<TscnSceneModel> MatchByRootScript(
        EquatableArray<TscnSceneModel> scenes,
        string typeName,
        string? classSourceFilePath)
    {
        var normalizedClassPath = string.IsNullOrWhiteSpace(classSourceFilePath)
            ? null
            : NormalizePath(classSourceFilePath!);
        var exactMatches = new List<TscnSceneModel>();
        var nameMatches = new List<TscnSceneModel>();
        var expectedFileName = typeName + ".cs";

        foreach (var scene in scenes)
        {
            if (string.IsNullOrWhiteSpace(scene.RootScriptResourcePath))
                continue;

            var scriptSuffix = NormalizeResourceSuffix(scene.RootScriptResourcePath!);
            if (normalizedClassPath is not null &&
                (string.Equals(normalizedClassPath, scriptSuffix, StringComparison.OrdinalIgnoreCase) ||
                 normalizedClassPath.EndsWith("/" + scriptSuffix, StringComparison.OrdinalIgnoreCase)))
            {
                exactMatches.Add(scene);
                continue;
            }

            if (string.Equals(Path.GetFileName(scriptSuffix), expectedFileName, StringComparison.OrdinalIgnoreCase))
            {
                nameMatches.Add(scene);
            }
        }

        return exactMatches.Count > 0 ? exactMatches : nameMatches;
    }

    private static List<TscnSceneModel> MatchBySiblingFileName(
        EquatableArray<TscnSceneModel> scenes,
        string typeName,
        string? classSourceFilePath)
    {
        var snakeName = ToSnakeCase(typeName);
        var classDir = string.IsNullOrWhiteSpace(classSourceFilePath)
            ? null
            : NormalizePath(Path.GetDirectoryName(classSourceFilePath) ?? string.Empty);
        var matches = new List<TscnSceneModel>();

        foreach (var scene in scenes)
        {
            var stem = Path.GetFileNameWithoutExtension(scene.FileName);
            if (!string.Equals(stem, typeName, StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(stem, snakeName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (classDir is not null)
            {
                var sceneDir = NormalizePath(Path.GetDirectoryName(scene.FilePath) ?? string.Empty);
                if (!string.Equals(sceneDir, classDir, StringComparison.OrdinalIgnoreCase))
                    continue;
            }

            matches.Add(scene);
        }

        return matches;
    }

    private static void HandleSectionHeader(
        string header,
        Dictionary<string, string> extResources,
        out MutableNodeState? currentNode)
    {
        currentNode = null;
        var inner = header.Substring(1, header.Length - 2).Trim();
        if (inner.StartsWith("ext_resource ", StringComparison.Ordinal))
        {
            var attrs = ParseHeaderAttributes(inner.Substring("ext_resource ".Length));
            if (attrs.TryGetValue("id", out var id) && attrs.TryGetValue("path", out var path))
            {
                extResources[id] = path;
            }

            return;
        }

        if (!inner.StartsWith("node ", StringComparison.Ordinal))
            return;

        var nodeAttrs = ParseHeaderAttributes(inner.Substring("node ".Length));
        if (!nodeAttrs.TryGetValue("name", out var name) || string.IsNullOrWhiteSpace(name))
            return;

        var hasParent = nodeAttrs.TryGetValue("parent", out var parent);
        nodeAttrs.TryGetValue("type", out var type);
        string? instanceScenePath = null;
        var hasInstanceAttr = nodeAttrs.TryGetValue("instance", out var instanceExpr);
        var isInstance = hasInstanceAttr || inner.IndexOf("instance=", StringComparison.Ordinal) >= 0;
        if (hasInstanceAttr &&
            TryExtractExtResourceId(instanceExpr!, out var instanceResId) &&
            extResources.TryGetValue(instanceResId, out var resolvedInstancePath))
        {
            instanceScenePath = resolvedInstancePath;
        }

        var relativePath = BuildRelativePath(name, hasParent ? parent : null);
        currentNode = new MutableNodeState(name, relativePath, type ?? string.Empty, !hasParent, isInstance, instanceScenePath);
    }

    private static string BuildRelativePath(string name, string? parent)
    {
        if (parent is null)
            return ".";
        if (string.Equals(parent, ".", StringComparison.Ordinal))
            return name;
        return parent + "/" + name;
    }

    private static void ApplyNodeProperty(
        string trimmed,
        Dictionary<string, string> extResources,
        MutableNodeState node,
        ref MultilineValueTracker valueTracker)
    {
        var eq = FindAssignmentOperatorIndex(trimmed);
        if (eq <= 0)
            return;

        var key = trimmed.Substring(0, eq).Trim();
        var value = trimmed.Substring(eq + 1).Trim();
        valueTracker.ConsumeLine(value);

        if (string.Equals(key, "unique_name_in_owner", StringComparison.Ordinal))
        {
            node.HasExplicitUniqueNameAssignment = true;
            node.IsUniqueName = string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
            return;
        }

        if (string.Equals(key, "script", StringComparison.Ordinal))
        {
            // 无论值为 null、.gd、SubResource 还是 ExtResource，均标记该节点显式覆盖了脚本，
            // 防止实例化/继承子场景在移除或替换脚本后错误沿用基场景的 C# 脚本类型。
            node.HasExplicitScriptAssignment = true;
            if (TryExtractExtResourceId(value, out var resId) &&
                extResources.TryGetValue(resId, out var resPath))
            {
                node.ScriptResourcePath = resPath;
            }
            else
            {
                node.ScriptResourcePath = null;
            }
        }
    }

    private static void TrackAssignmentMultilineValue(string trimmed, ref MultilineValueTracker valueTracker)
    {
        var eq = FindAssignmentOperatorIndex(trimmed);
        if (eq > 0)
        {
            valueTracker.ConsumeLine(trimmed.Substring(eq + 1));
        }
    }

    private static bool IsSectionHeader(string trimmed)
    {
        if (trimmed.Length < 3 || trimmed[0] != '[' || trimmed[trimmed.Length - 1] != ']')
            return false;

        var index = 1;
        while (index < trimmed.Length - 1 && char.IsWhiteSpace(trimmed[index]))
            index++;

        if (index >= trimmed.Length - 1)
            return false;

        var first = trimmed[index];
        return char.IsLetter(first) || first == '_';
    }

    private static int FindAssignmentOperatorIndex(string line)
    {
        var inQuote = false;
        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (ch == '\\' && inQuote && i + 1 < line.Length)
            {
                i++;
                continue;
            }

            if (ch == '"')
            {
                inQuote = !inQuote;
                continue;
            }

            if (ch == '=' && !inQuote)
            {
                return i;
            }
        }

        return -1;
    }

    private static void FlushNode(
        ref MutableNodeState? currentNode,
        ref string? rootScriptPath,
        ref string rootGodotType,
        ref string? rootInstanceScenePath,
        ref bool rootHasExplicitScript,
        ImmutableArray<TscnNodeModel>.Builder nodes)
    {
        if (currentNode is null)
            return;

        if (currentNode.IsRoot)
        {
            rootScriptPath = currentNode.ScriptResourcePath;
            rootGodotType = currentNode.GodotType;
            rootInstanceScenePath = currentNode.InstanceSceneResourcePath;
            rootHasExplicitScript = currentNode.HasExplicitScriptAssignment;
        }
        else
        {
            nodes.Add(new TscnNodeModel(
                currentNode.Name,
                currentNode.RelativePath,
                currentNode.GodotType,
                currentNode.IsUniqueName,
                currentNode.IsInstancedScene,
                currentNode.ScriptResourcePath,
                currentNode.InstanceSceneResourcePath,
                currentNode.HasExplicitScriptAssignment,
                currentNode.HasExplicitUniqueNameAssignment));
        }

        currentNode = null;
    }

    private static Dictionary<string, string> ParseHeaderAttributes(string input)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        var i = 0;

        while (i < input.Length)
        {
            while (i < input.Length && char.IsWhiteSpace(input[i]))
                i++;
            if (i >= input.Length)
                break;

            var keyStart = i;
            while (i < input.Length && input[i] != '=' && !char.IsWhiteSpace(input[i]))
                i++;
            var key = input.Substring(keyStart, i - keyStart);

            while (i < input.Length && (char.IsWhiteSpace(input[i]) || input[i] == '='))
                i++;
            if (i >= input.Length)
                break;

            var value = ReadAttributeValue(input, ref i);
            if (!string.IsNullOrEmpty(key))
                result[key] = value;
        }

        return result;
    }

    private static string ReadAttributeValue(string input, ref int i)
    {
        if (input[i] == '"')
        {
            i++;
            var sb = new StringBuilder();
            while (i < input.Length && input[i] != '"')
            {
                if (input[i] == '\\' && i + 1 < input.Length)
                    i++;
                sb.Append(input[i++]);
            }

            if (i < input.Length && input[i] == '"')
                i++;
            return sb.ToString();
        }

        var start = i;
        var parenDepth = 0;
        var bracketDepth = 0;
        var inQuote = false;
        while (i < input.Length)
        {
            var ch = input[i];
            if (ch == '\\' && inQuote && i + 1 < input.Length)
            {
                i += 2;
                continue;
            }

            if (ch == '"')
            {
                inQuote = !inQuote;
            }
            else if (!inQuote)
            {
                if (ch == '(')
                    parenDepth++;
                else if (ch == ')' && parenDepth > 0)
                    parenDepth--;
                else if (ch == '[')
                    bracketDepth++;
                else if (ch == ']' && bracketDepth > 0)
                    bracketDepth--;
                else if (char.IsWhiteSpace(ch) && parenDepth == 0 && bracketDepth == 0)
                    break;
            }

            i++;
        }

        return input.Substring(start, i - start);
    }

    private static bool TryExtractExtResourceId(string value, out string id)
    {
        id = string.Empty;
        if (!value.StartsWith("ExtResource(", StringComparison.Ordinal))
            return false;

        var firstQuote = value.IndexOf('"');
        var lastQuote = value.LastIndexOf('"');
        if (firstQuote < 0 || lastQuote <= firstQuote)
            return false;

        id = value.Substring(firstQuote + 1, lastQuote - firstQuote - 1);
        return true;
    }

    private static string ToSnakeCase(string name)
    {
        var sb = new StringBuilder(name.Length + 4);
        for (var i = 0; i < name.Length; i++)
        {
            var ch = name[i];
            if (char.IsUpper(ch) && i > 0 && (char.IsLower(name[i - 1]) || (i + 1 < name.Length && char.IsLower(name[i + 1]))))
                sb.Append('_');
            sb.Append(char.ToLowerInvariant(ch));
        }

        return sb.ToString();
    }

    /// <summary>
    ///     解析单个 <c>.tscn</c> 节点节时的可变中间状态。
    /// </summary>
    /// <param name="name">节点名称。</param>
    /// <param name="relativePath">相对场景根节点的路径。</param>
    /// <param name="godotType">Godot 内置节点类型名。</param>
    /// <param name="isRoot">是否为场景根节点。</param>
    /// <param name="isInstancedScene">是否为外部实例化子场景节点。</param>
    /// <param name="instanceSceneResourcePath">实例化子场景对应的 <c>res://</c> 资源路径（如有）。</param>
    private sealed class MutableNodeState(
        string name,
        string relativePath,
        string godotType,
        bool isRoot,
        bool isInstancedScene,
        string? instanceSceneResourcePath)
    {
        /// <summary>获取节点名称。</summary>
        public string Name { get; } = name;

        /// <summary>获取相对路径。</summary>
        public string RelativePath { get; } = relativePath;

        /// <summary>获取 Godot 内置类型名。</summary>
        public string GodotType { get; } = godotType;

        /// <summary>获取是否为场景根节点。</summary>
        public bool IsRoot { get; } = isRoot;

        /// <summary>获取是否为实例化子场景。</summary>
        public bool IsInstancedScene { get; } = isInstancedScene;

        /// <summary>获取实例化外部子场景的 <c>res://</c> 路径（如有）。</summary>
        public string? InstanceSceneResourcePath { get; } = instanceSceneResourcePath;

        /// <summary>获取或设置是否启用场景唯一名。</summary>
        public bool IsUniqueName
        {
            get;
            set;
        }

        /// <summary>获取或设置挂载脚本的 <c>res://</c> 路径。</summary>
        public string? ScriptResourcePath
        {
            get;
            set;
        }

        /// <summary>获取或设置该节点是否在场景文本中显式声明了 <c>script = ...</c>。</summary>
        public bool HasExplicitScriptAssignment
        {
            get;
            set;
        }

        /// <summary>获取或设置该节点是否在场景文本中显式声明了 <c>unique_name_in_owner = ...</c>。</summary>
        public bool HasExplicitUniqueNameAssignment
        {
            get;
            set;
        }
    }

    /// <summary>
    ///     逐行解析单个 <c>.tscn</c> 场景文本并收集根节点元数据与子节点列表的状态累加器。
    /// </summary>
    /// <param name="extResources">当前场景已声明的外部资源映射表。</param>
    /// <param name="nodes">目标子节点不可变构建器。</param>
    private sealed class SceneParseAccumulator(
        Dictionary<string, string> extResources,
        ImmutableArray<TscnNodeModel>.Builder nodes)
    {
        private MutableNodeState? _currentNode;
        private MultilineValueTracker _valueTracker;

        /// <summary>获取根节点挂载脚本的 <c>res://</c> 资源路径（如有）。</summary>
        public string? RootScriptPath
        {
            get; private set;
        }

        /// <summary>获取根节点声明的 Godot 内置类型名。</summary>
        public string RootGodotType { get; private set; } = string.Empty;

        /// <summary>获取继承场景根节点引用的基础场景路径（如有）。</summary>
        public string? RootInstanceScenePath
        {
            get; private set;
        }

        /// <summary>获取根节点是否显式声明了 <c>script = ...</c>。</summary>
        public bool RootHasExplicitScript
        {
            get; private set;
        }

        /// <summary>处理单行场景文本，跟踪多行属性块并解析节头或节点属性。</summary>
        /// <param name="rawLine">原始行文本。</param>
        public void ProcessLine(string rawLine)
        {
            if (_valueTracker.IsInsideMultilineValue)
            {
                _valueTracker.ConsumeLine(rawLine);
                return;
            }

            var trimmed = rawLine.TrimStart('\uFEFF').Trim();
            if (string.IsNullOrEmpty(trimmed) || trimmed[0] == ';')
                return;

            if (IsSectionHeader(trimmed))
            {
                FlushCurrentNode();
                HandleSectionHeader(trimmed, extResources, out _currentNode);
                return;
            }

            if (_currentNode is not null)
            {
                ApplyNodeProperty(trimmed, extResources, _currentNode, ref _valueTracker);
            }
            else
            {
                TrackAssignmentMultilineValue(trimmed, ref _valueTracker);
            }
        }

        /// <summary>提交当前正在解析的节点状态到根节点属性或子节点列表。</summary>
        public void FlushCurrentNode()
        {
            var rootScript = RootScriptPath;
            var rootType = RootGodotType;
            var rootInstance = RootInstanceScenePath;
            var rootExplicitScript = RootHasExplicitScript;
            FlushNode(ref _currentNode, ref rootScript, ref rootType, ref rootInstance, ref rootExplicitScript, nodes);
            RootScriptPath = rootScript;
            RootGodotType = rootType;
            RootInstanceScenePath = rootInstance;
            RootHasExplicitScript = rootExplicitScript;
        }
    }

    /// <summary>
    ///     跟踪 <c>.tscn</c> 多行集合与字符串定界符嵌套深度，避免嵌套 <c>[...]</c> 行提前结束当前节点。
    /// </summary>
    private struct MultilineValueTracker
    {
        private int _bracketDepth;
        private int _braceDepth;
        private int _parenDepth;
        private bool _inString;

        /// <summary>获取当前是否正处于未闭合的多行属性值内部。</summary>
        public readonly bool IsInsideMultilineValue =>
            _bracketDepth > 0 || _braceDepth > 0 || _parenDepth > 0 || _inString;

        /// <summary>扫描文本片段并更新字符串、方括号、花括号与圆括号嵌套状态。</summary>
        /// <param name="segment">待扫描的文本片段。</param>
        public void ConsumeLine(string segment)
        {
            for (var i = 0; i < segment.Length; i++)
            {
                var ch = segment[i];
                if (_inString)
                {
                    if (ch == '\\' && i + 1 < segment.Length)
                    {
                        i++;
                        continue;
                    }

                    if (ch == '"')
                    {
                        _inString = false;
                    }

                    continue;
                }

                if (ch == ';')
                {
                    break;
                }

                if (ch == '"')
                {
                    _inString = true;
                }
                else if (ch == '[')
                {
                    _bracketDepth++;
                }
                else if (ch == ']' && _bracketDepth > 0)
                {
                    _bracketDepth--;
                }
                else if (ch == '{')
                {
                    _braceDepth++;
                }
                else if (ch == '}' && _braceDepth > 0)
                {
                    _braceDepth--;
                }
                else if (ch == '(')
                {
                    _parenDepth++;
                }
                else if (ch == ')' && _parenDepth > 0)
                {
                    _parenDepth--;
                }
            }
        }
    }
}
