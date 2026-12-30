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
        MutableNodeState? currentNode = null;
        string? rootScriptPath = null;
        var rootGodotType = string.Empty;
        string? rootInstanceScenePath = null;
        var rootHasExplicitScript = false;

        foreach (var line in text.Lines)
        {
            var trimmed = line.ToString().Trim();
            if (string.IsNullOrEmpty(trimmed) || trimmed[0] == ';')
                continue;

            if (trimmed[0] == '[' && trimmed[trimmed.Length - 1] == ']')
            {
                FlushNode(ref currentNode, ref rootScriptPath, ref rootGodotType, ref rootInstanceScenePath, ref rootHasExplicitScript, nodes);
                HandleSectionHeader(trimmed, extResources, out currentNode);
                continue;
            }

            if (currentNode is not null)
            {
                ApplyNodeProperty(trimmed, extResources, currentNode);
            }
        }

        FlushNode(ref currentNode, ref rootScriptPath, ref rootGodotType, ref rootInstanceScenePath, ref rootHasExplicitScript, nodes);

        return new TscnSceneModel(
            normalizedFilePath,
            Path.GetFileName(file.Path),
            rootScriptPath,
            new EquatableArray<TscnNodeModel>(nodes.ToImmutable()),
            rootGodotType,
            rootInstanceScenePath,
            rootHasExplicitScript);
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
        MutableNodeState node)
    {
        var eq = trimmed.IndexOf('=');
        if (eq <= 0)
            return;

        var key = trimmed.Substring(0, eq).Trim();
        var value = trimmed.Substring(eq + 1).Trim();

        if (string.Equals(key, "unique_name_in_owner", StringComparison.Ordinal))
        {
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
                currentNode.HasExplicitScriptAssignment));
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
        while (i < input.Length)
        {
            if (input[i] == '(')
                parenDepth++;
            else if (input[i] == ')' && parenDepth > 0)
                parenDepth--;
            else if (char.IsWhiteSpace(input[i]) && parenDepth == 0)
                break;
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
    }
}
