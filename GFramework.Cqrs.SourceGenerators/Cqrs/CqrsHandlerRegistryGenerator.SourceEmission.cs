// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.SourceGenerators.Common.Incremental;

namespace GFramework.Cqrs.SourceGenerators.Cqrs;

/// <summary>
///     为当前编译程序集生成 CQRS 处理器注册器，以减少运行时的程序集反射扫描成本。
/// </summary>
public sealed partial class CqrsHandlerRegistryGenerator
{
    /// <summary>
    ///     生成程序集级 CQRS handler 注册器源码。
    /// </summary>
    /// <param name="registrations">
    ///     已整理并排序的 handler 注册描述。方法会据此生成 <c>CqrsHandlerRegistry.g.cs</c>，其中包含直接注册、实现类型反射注册、精确运行时类型查找等分支。
    /// </param>
    /// <param name="reflectionFallbackEmission">
    ///     当前轮次选定的程序集级 reflection fallback 元数据发射策略。
    ///     调用方必须先确保：若该策略包含 fallback handlers，则当前 runtime 已声明支持对应的 fallback attribute 契约；
    ///     否则应在进入本方法前报告诊断并放弃生成，而不是输出会静默漏注册的半成品注册器。
    /// </param>
    /// <returns>完整的注册器源代码文本。</returns>
    /// <remarks>
    ///     当 <paramref name="reflectionFallbackEmission" /> 不包含任何 fallback handlers 时，
    ///     输出只包含程序集级 <c>CqrsHandlerRegistryAttribute</c> 和注册器实现。
    ///     当其包含 fallback handlers 且 runtime 合同可用时，输出还会附带一个或多个程序集级
    ///     <c>CqrsReflectionFallbackAttribute</c>，让运行时补齐生成阶段无法精确表达的剩余 handler。
    ///     该方法本身不报告诊断；“fallback 必需但 runtime 契约缺失”的错误由调用方在进入本方法前处理。
    /// </remarks>
    private static string GenerateSource(
        GenerationEnvironment generationEnvironment,
        IReadOnlyList<ImplementationRegistrationSpec> registrations,
        ReflectionFallbackEmissionSpec reflectionFallbackEmission)
    {
        var sourceShape = CreateGeneratedRegistrySourceShape(generationEnvironment, registrations);
        var builder = new StringBuilder();
        AppendGeneratedSourcePreamble(builder, reflectionFallbackEmission);
        AppendGeneratedRegistryType(builder, generationEnvironment, registrations, sourceShape);
        AppendDirectRegistryFactory(builder, reflectionFallbackEmission.HasFallbackHandlers);
        return builder.ToString();
    }

    /// <summary>
    ///     预先计算生成注册器需要的辅助分支，让主源码发射流程保持线性且避免重复扫描注册集合。
    /// </summary>
    /// <param name="registrations">已整理并排序的 handler 注册描述。</param>
    /// <returns>当前生成输出需要启用的结构分支。</returns>
    private static GeneratedRegistrySourceShape CreateGeneratedRegistrySourceShape(
        GenerationEnvironment generationEnvironment,
        IReadOnlyList<ImplementationRegistrationSpec> registrations)
    {
        var hasReflectedImplementationRegistrations = registrations.Any(static registration =>
            !registration.ReflectedImplementationRegistrations.IsDefaultOrEmpty);
        var hasPreciseReflectedRegistrations = registrations.Any(static registration =>
            !registration.PreciseReflectedRegistrations.IsDefaultOrEmpty);
        var hasReflectionTypeLookups = registrations.Any(static registration =>
            !string.IsNullOrWhiteSpace(registration.ReflectionTypeMetadataName));
        var hasExternalAssemblyTypeLookups = registrations.Any(static registration =>
            registration.PreciseReflectedRegistrations.Any(static preciseRegistration =>
                preciseRegistration.ServiceTypeArguments.Any(ContainsExternalAssemblyTypeLookup)));
        var requestInvokerEmissions = CreateRequestInvokerEmissions(
            generationEnvironment.SupportsRequestInvokerProvider,
            registrations);
        var streamInvokerEmissions = CreateStreamInvokerEmissions(
            generationEnvironment.SupportsStreamInvokerProvider,
            registrations);
        var notificationInvokerEmissions = CreateNotificationInvokerEmissions(
            generationEnvironment.SupportsNotificationInvokerProvider,
            registrations);

        return new GeneratedRegistrySourceShape(
            hasReflectedImplementationRegistrations,
            hasPreciseReflectedRegistrations,
            hasReflectionTypeLookups,
            hasExternalAssemblyTypeLookups,
            generationEnvironment.SupportsRequestInvokerProvider,
            requestInvokerEmissions,
            generationEnvironment.SupportsStreamInvokerProvider,
            streamInvokerEmissions,
            generationEnvironment.SupportsNotificationInvokerProvider,
            notificationInvokerEmissions,
            generationEnvironment.SupportsDirectNotificationInvokerFactory);
    }

    /// <summary>
    ///     从可直接表达 handler 接口的注册描述中提取 request invoker 发射计划。
    /// </summary>
    /// <param name="supportsRequestInvokerProvider">
    ///     指示当前 runtime 是否完整暴露 request invoker provider、descriptor 与 descriptor entry 契约；
    ///     若不支持，则本方法必须返回空结果并让后续发射路径整体跳过。
    /// </param>
    /// <param name="registrations">已按稳定顺序整理完成的 handler 注册描述。</param>
    /// <returns>
    ///     由 direct registration 或 reflected-implementation registration 上的
    ///     <c>RequestInvokerRegistration</c> 派生出的 <see cref="RequestInvokerEmissionSpec" /> 集合。
    ///     <c>methodIndex</c> 按 <paramref name="registrations" /> 与其 direct registration 的遍历顺序单调递增，
    ///     因而只要上游排序稳定，生成的 invoker 方法名与描述符顺序就跨运行保持稳定。
    /// </returns>
    /// <remarks>
    ///     缺少 <c>RequestInvokerRegistration</c> 的 direct registration 会被显式跳过，而不会生成半成品 provider 成员；
    ///     调用方应把“为什么没有 request invoker registration”对应的诊断留在更早的建模阶段，而不是在源码发射阶段兜底。
    /// </remarks>
    private static ImmutableArray<RequestInvokerEmissionSpec> CreateRequestInvokerEmissions(
        bool supportsRequestInvokerProvider,
        IReadOnlyList<ImplementationRegistrationSpec> registrations)
    {
        if (!supportsRequestInvokerProvider)
            return [];

        var builder = ImmutableArray.CreateBuilder<RequestInvokerEmissionSpec>();
        var methodIndex = 0;
        foreach (var registration in registrations)
        {
            foreach (var directRegistration in registration.DirectRegistrations)
            {
                if (directRegistration.RequestInvokerRegistration is not { } requestInvokerRegistration)
                    continue;

                builder.Add(new RequestInvokerEmissionSpec(
                    requestInvokerRegistration.RequestTypeDisplayName,
                    requestInvokerRegistration.ResponseTypeDisplayName,
                    directRegistration.HandlerInterfaceDisplayName,
                    methodIndex++));
            }

            foreach (var reflectedRegistration in registration.ReflectedImplementationRegistrations)
            {
                if (reflectedRegistration.RequestInvokerRegistration is not { } requestInvokerRegistration)
                    continue;

                builder.Add(new RequestInvokerEmissionSpec(
                    requestInvokerRegistration.RequestTypeDisplayName,
                    requestInvokerRegistration.ResponseTypeDisplayName,
                    reflectedRegistration.HandlerInterfaceDisplayName,
                    methodIndex++));
            }
        }

        return builder.ToImmutable();
    }

    /// <summary>
    ///     从可直接表达 handler 接口的注册描述中提取 stream invoker 发射计划。
    /// </summary>
    /// <param name="supportsStreamInvokerProvider">
    ///     指示当前 runtime 是否完整暴露 stream invoker provider、descriptor 与 descriptor entry 契约；
    ///     若不支持，则本方法必须返回空结果并让后续发射路径整体跳过。
    /// </param>
    /// <param name="registrations">已按稳定顺序整理完成的 handler 注册描述。</param>
    /// <returns>
    ///     由 direct registration 或 reflected-implementation registration 上的
    ///     <c>StreamInvokerRegistration</c> 派生出的 <see cref="StreamInvokerEmissionSpec" /> 集合。
    ///     <c>methodIndex</c> 按 <paramref name="registrations" /> 与其 direct registration 的遍历顺序单调递增，
    ///     因而只要上游排序稳定，生成的 invoker 方法名与描述符顺序就跨运行保持稳定。
    /// </returns>
    private static ImmutableArray<StreamInvokerEmissionSpec> CreateStreamInvokerEmissions(
        bool supportsStreamInvokerProvider,
        IReadOnlyList<ImplementationRegistrationSpec> registrations)
    {
        if (!supportsStreamInvokerProvider)
            return [];

        var builder = ImmutableArray.CreateBuilder<StreamInvokerEmissionSpec>();
        var methodIndex = 0;
        foreach (var registration in registrations)
        {
            foreach (var directRegistration in registration.DirectRegistrations)
            {
                if (directRegistration.StreamInvokerRegistration is not { } streamInvokerRegistration)
                    continue;

                builder.Add(new StreamInvokerEmissionSpec(
                    streamInvokerRegistration.RequestTypeDisplayName,
                    streamInvokerRegistration.ResponseTypeDisplayName,
                    directRegistration.HandlerInterfaceDisplayName,
                    methodIndex++));
            }

            foreach (var reflectedRegistration in registration.ReflectedImplementationRegistrations)
            {
                if (reflectedRegistration.StreamInvokerRegistration is not { } streamInvokerRegistration)
                    continue;

                builder.Add(new StreamInvokerEmissionSpec(
                    streamInvokerRegistration.RequestTypeDisplayName,
                    streamInvokerRegistration.ResponseTypeDisplayName,
                    reflectedRegistration.HandlerInterfaceDisplayName,
                    methodIndex++));
            }
        }

        return builder.ToImmutable();
    }

    /// <summary>
    ///     发射生成文件头、nullable 指令以及注册器所需的程序集级元数据特性。
    /// </summary>
    /// <param name="builder">生成源码构造器。</param>
    /// <param name="reflectionFallbackEmission">需要写入程序集级 reflection fallback 特性的元数据策略。</param>
    private static void AppendGeneratedSourcePreamble(
        StringBuilder builder,
        ReflectionFallbackEmissionSpec reflectionFallbackEmission)
    {
        builder.AppendLine("// <auto-generated />");
        builder.AppendLine("#nullable enable");
        builder.AppendLine();
        if (reflectionFallbackEmission.HasFallbackHandlers)
        {
            AppendReflectionFallbackAttributes(builder, reflectionFallbackEmission);
            builder.AppendLine();
        }

        builder.Append("[assembly: global::");
        builder.Append(CqrsRuntimeNamespace);
        builder.Append(".CqrsHandlerRegistryAttribute(typeof(global::");
        builder.Append(GeneratedNamespace);
        builder.Append('.');
        builder.Append(GeneratedTypeName);
        builder.AppendLine("))]");
    }

    /// <summary>
    ///     发射程序集级 reflection fallback 元数据特性，供运行时补齐生成阶段无法精确表达的 handler。
    /// </summary>
    /// <param name="builder">生成源码构造器。</param>
    /// <param name="reflectionFallbackEmission">需要写入特性的 fallback 元数据策略。</param>
    private static void AppendReflectionFallbackAttributes(
        StringBuilder builder,
        ReflectionFallbackEmissionSpec reflectionFallbackEmission)
    {
        for (var index = 0; index < reflectionFallbackEmission.Attributes.Length; index++)
        {
            if (index > 0)
            {
                builder.AppendLine();
            }

            AppendReflectionFallbackAttribute(builder, reflectionFallbackEmission.Attributes[index]);
        }
    }

    /// <summary>
    ///     发射单个程序集级 reflection fallback 元数据特性实例。
    /// </summary>
    private static void AppendReflectionFallbackAttribute(
        StringBuilder builder,
        ReflectionFallbackAttributeEmissionSpec attributeEmission)
    {
        builder.Append("[assembly: global::");
        builder.Append(CqrsRuntimeNamespace);
        builder.Append(".CqrsReflectionFallbackAttribute(");

        for (var index = 0; index < attributeEmission.Values.Length; index++)
        {
            if (index > 0)
                builder.Append(", ");

            if (attributeEmission.EmitDirectTypeReferences)
            {
                builder.Append("typeof(");
                builder.Append(attributeEmission.Values[index]);
                builder.Append(')');
            }
            else
            {
                builder.Append('"');
                builder.Append(EscapeStringLiteral(attributeEmission.Values[index]));
                builder.Append('"');
            }
        }

        builder.Append(")]");
    }

    /// <summary>
    ///     发射生成注册器类型本体，包括 <c>Register</c> 方法和运行时反射辅助方法。
    /// </summary>
    /// <param name="builder">生成源码构造器。</param>
    /// <param name="registrations">已排序的 handler 注册描述。</param>
    /// <param name="sourceShape">当前输出需要启用的结构分支。</param>
    private static void AppendGeneratedRegistryType(
        StringBuilder builder,
        GenerationEnvironment generationEnvironment,
        IReadOnlyList<ImplementationRegistrationSpec> registrations,
        GeneratedRegistrySourceShape sourceShape)
    {
        AppendGeneratedRegistryHeader(builder, sourceShape);
        builder.AppendLine("{");
        AppendRegisterMethod(builder, generationEnvironment, registrations, sourceShape);

        if (sourceShape.HasRequestInvokerProvider)
        {
            builder.AppendLine();
            AppendRequestInvokerProviderMembers(builder, sourceShape.RequestInvokerEmissions);
        }

        if (sourceShape.HasStreamInvokerProvider)
        {
            builder.AppendLine();
            AppendStreamInvokerProviderMembers(builder, sourceShape.StreamInvokerEmissions);
        }

        if (sourceShape.HasNotificationInvokerProvider)
        {
            builder.AppendLine();
            AppendNotificationInvokerProviderMembers(
                builder,
                sourceShape.NotificationInvokerEmissions,
                sourceShape.SupportsDirectNotificationInvokerFactory);
        }

        if (sourceShape.HasExternalAssemblyTypeLookups)
        {
            builder.AppendLine();
            AppendReflectionHelpers(builder);
        }

        builder.AppendLine("}");
    }

    private static void AppendGeneratedRegistryHeader(StringBuilder builder, GeneratedRegistrySourceShape sourceShape)
    {
        builder.AppendLine();
        builder.Append("namespace ");
        builder.Append(GeneratedNamespace);
        builder.AppendLine(";");
        builder.AppendLine();
        builder.Append("internal sealed class ");
        builder.Append(GeneratedTypeName);
        builder.Append(" : global::");
        builder.Append(CqrsRuntimeNamespace);
        builder.Append(".ICqrsHandlerRegistry");
        if (sourceShape.HasRequestInvokerProvider)
        {
            builder.Append(", global::");
            builder.Append(CqrsRuntimeNamespace);
            builder.Append(".ICqrsRequestInvokerProvider, global::");
            builder.Append(CqrsRuntimeNamespace);
            builder.Append(".IEnumeratesCqrsRequestInvokerDescriptors");
        }

        if (sourceShape.HasStreamInvokerProvider)
        {
            builder.Append(", global::");
            builder.Append(CqrsRuntimeNamespace);
            builder.Append(".ICqrsStreamInvokerProvider, global::");
            builder.Append(CqrsRuntimeNamespace);
            builder.Append(".IEnumeratesCqrsStreamInvokerDescriptors");
        }

        if (sourceShape.HasNotificationInvokerProvider)
        {
            builder.Append(", global::");
            builder.Append(CqrsRuntimeNamespace);
            builder.Append(".ICqrsNotificationInvokerProvider, global::");
            builder.Append(CqrsRuntimeNamespace);
            builder.Append(".IEnumeratesCqrsNotificationInvokerDescriptors");
        }

        builder.AppendLine();
    }

    /// <summary>
    ///     发射注册器的 <c>Register</c> 方法，保持直接注册和反射注册之间的原始稳定排序。
    /// </summary>
    private static void AppendRegisterMethod(
        StringBuilder builder,
        GenerationEnvironment generationEnvironment,
        IReadOnlyList<ImplementationRegistrationSpec> registrations,
        GeneratedRegistrySourceShape sourceShape)
    {
        builder.Append(
            "    public void Register(global::Microsoft.Extensions.DependencyInjection.IServiceCollection services, global::");
        builder.Append(LoggingNamespace);
        builder.AppendLine(".ILogger logger)");
        builder.AppendLine("    {");
        builder.AppendLine("        if (services is null)");
        builder.AppendLine("            throw new global::System.ArgumentNullException(nameof(services));");
        builder.AppendLine("        if (logger is null)");
        builder.AppendLine("            throw new global::System.ArgumentNullException(nameof(logger));");
        if (sourceShape.RequiresRegistryAssemblyVariable)
        {
            builder.AppendLine();
            builder.Append("        var registryAssembly = typeof(global::");
            builder.Append(GeneratedNamespace);
            builder.Append('.');
            builder.Append(GeneratedTypeName);
            builder.AppendLine(").Assembly;");
        }

        if (registrations.Count > 0)
            builder.AppendLine();

        for (var registrationIndex = 0; registrationIndex < registrations.Count; registrationIndex++)
        {
            var registration = registrations[registrationIndex];
            if (!registration.ReflectedImplementationRegistrations.IsDefaultOrEmpty ||
                !registration.PreciseReflectedRegistrations.IsDefaultOrEmpty)
            {
                AppendOrderedImplementationRegistrations(
                    builder,
                    registration,
                    registrationIndex,
                    generationEnvironment.AssemblyHandlerLifetime);
            }
            else if (!registration.DirectRegistrations.IsDefaultOrEmpty)
            {
                AppendDirectRegistrations(
                    builder,
                    registration,
                    generationEnvironment.AssemblyHandlerLifetime);
            }
        }

        builder.AppendLine("    }");
    }

    /// <summary>
    ///     发射 generated registry 的 request invoker provider 成员。
    /// </summary>
    /// <param name="builder">生成源码构造器。</param>
    /// <param name="requestInvokerEmissions">
    ///     来自 <see cref="CreateRequestInvokerEmissions(bool, IReadOnlyList{ImplementationRegistrationSpec})" /> 的稳定发射计划。
    /// </param>
    /// <remarks>
    ///     该输出包含三部分：描述符数组、provider 查询方法，以及与描述符逐项对应的静态 invoker 方法。
    ///     若发射计划为空，调用方应直接跳过整个 provider 分支，而不是输出空的 registry seam。
    /// </remarks>
    private static void AppendRequestInvokerProviderMembers(
        StringBuilder builder,
        ImmutableArray<RequestInvokerEmissionSpec> requestInvokerEmissions)
    {
        AppendRequestInvokerDescriptorArray(builder, requestInvokerEmissions);
        builder.AppendLine();
        AppendRequestInvokerProviderMethods(builder);

        for (var index = 0; index < requestInvokerEmissions.Length; index++)
        {
            builder.AppendLine();
            AppendRequestInvokerMethod(builder, requestInvokerEmissions[index]);
        }
    }

    /// <summary>
    ///     发射 generated registry 的 request invoker 描述符数组。
    /// </summary>
    /// <param name="builder">生成源码构造器。</param>
    /// <param name="requestInvokerEmissions">当前要输出的 request invoker 发射计划。</param>
    /// <remarks>
    ///     每个条目都会把请求类型、响应类型和对应的静态 invoker 方法打包成
    ///     <c>CqrsRequestInvokerDescriptorEntry</c>，供 registrar 在注册阶段写入 dispatcher 的弱缓存。
    /// </remarks>
    private static void AppendRequestInvokerDescriptorArray(
        StringBuilder builder,
        ImmutableArray<RequestInvokerEmissionSpec> requestInvokerEmissions)
    {
        builder.AppendLine("    private static readonly global::GFramework.Cqrs.CqrsRequestInvokerDescriptorEntry[] RequestInvokerDescriptors =");
        builder.AppendLine("    [");
        for (var index = 0; index < requestInvokerEmissions.Length; index++)
        {
            var emission = requestInvokerEmissions[index];
            builder.Append("        new global::GFramework.Cqrs.CqrsRequestInvokerDescriptorEntry(typeof(");
            builder.Append(emission.RequestTypeDisplayName);
            builder.Append("), typeof(");
            builder.Append(emission.ResponseTypeDisplayName);
            builder.Append("), global::GFramework.Cqrs.CqrsRequestInvokerDescriptor.Create<");
            builder.Append(emission.ResponseTypeDisplayName);
            builder.Append(">(typeof(");
            builder.Append(emission.HandlerInterfaceDisplayName);
            builder.Append("), InvokeRequestHandler");
            builder.Append(emission.MethodIndex);
            builder.Append("))");
            builder.AppendLine(index == requestInvokerEmissions.Length - 1 ? string.Empty : ",");
        }
        builder.AppendLine("    ];");
    }

    /// <summary>
    ///     发射 generated registry 对 request invoker provider 契约的实现方法。
    /// </summary>
    /// <param name="builder">生成源码构造器。</param>
    /// <remarks>
    ///     默认 runtime 真正消费的是 <c>GetDescriptors()</c> 暴露的完整描述符集合，并在注册阶段一次性写入缓存；
    ///     <c>TryGetDescriptor(...)</c> 保留为显式查询接口，因此这里使用线性扫描即可保持生成代码简单且无额外字典分配。
    /// </remarks>
    private static void AppendRequestInvokerProviderMethods(StringBuilder builder)
    {
        builder.Append("    global::System.Collections.Generic.IReadOnlyList<global::");
        builder.Append(CqrsRuntimeNamespace);
        builder.Append(".CqrsRequestInvokerDescriptorEntry> global::");
        builder.Append(CqrsRuntimeNamespace);
        builder.AppendLine(".IEnumeratesCqrsRequestInvokerDescriptors.GetDescriptors()");
        builder.AppendLine("    {");
        builder.AppendLine("        return RequestInvokerDescriptors;");
        builder.AppendLine("    }");
        builder.AppendLine();
        builder.Append("    public bool TryGetDescriptor(global::System.Type requestType, global::System.Type responseType, out global::");
        builder.Append(CqrsRuntimeNamespace);
        builder.AppendLine(".CqrsRequestInvokerDescriptor? descriptor)");
        builder.AppendLine("    {");
        builder.AppendLine("        if (requestType is null)");
        builder.AppendLine("            throw new global::System.ArgumentNullException(nameof(requestType));");
        builder.AppendLine("        if (responseType is null)");
        builder.AppendLine("            throw new global::System.ArgumentNullException(nameof(responseType));");
        builder.AppendLine();
        builder.AppendLine("        foreach (var entry in RequestInvokerDescriptors)");
        builder.AppendLine("        {");
        builder.AppendLine("            if (entry.RequestType == requestType && entry.ResponseType == responseType)");
        builder.AppendLine("            {");
        builder.AppendLine("                descriptor = entry.Descriptor;");
        builder.AppendLine("                return true;");
        builder.AppendLine("            }");
        builder.AppendLine("        }");
        builder.AppendLine();
        builder.AppendLine("        descriptor = null;");
        builder.AppendLine("        return false;");
        builder.AppendLine("    }");
    }

    /// <summary>
    ///     为单个 request invoker 描述符发射对应的静态强类型桥接方法。
    /// </summary>
    /// <param name="builder">生成源码构造器。</param>
    /// <param name="emission">当前要输出的 invoker 发射计划。</param>
    /// <remarks>
    ///     这些方法的编号与 <see cref="RequestInvokerEmissionSpec.MethodIndex" /> 一一对应，
    ///     dispatcher 直接调用编译期绑定的委托，把 object 形参桥接回强类型 handler 与 request。
    /// </remarks>
    private static void AppendRequestInvokerMethod(StringBuilder builder, RequestInvokerEmissionSpec emission)
    {
        builder.Append("    private static global::System.Threading.Tasks.ValueTask<");
        builder.Append(emission.ResponseTypeDisplayName);
        builder.Append("> InvokeRequestHandler");
        builder.Append(emission.MethodIndex);
        builder.Append("(object handler, object request, global::System.Threading.CancellationToken cancellationToken)");
        builder.AppendLine();
        builder.AppendLine("    {");
        builder.Append("        var typedHandler = (");
        builder.Append(emission.HandlerInterfaceDisplayName);
        builder.AppendLine(")handler;");
        builder.Append("        var typedRequest = (");
        builder.Append(emission.RequestTypeDisplayName);
        builder.AppendLine(")request;");
        builder.AppendLine("        return typedHandler.Handle(typedRequest, cancellationToken);");
        builder.AppendLine("    }");
    }

    /// <summary>
    ///     发射 generated registry 的 stream invoker provider 成员。
    /// </summary>
    /// <param name="builder">生成源码构造器。</param>
    /// <param name="streamInvokerEmissions">当前要输出的 stream invoker 发射计划。</param>
    private static void AppendStreamInvokerProviderMembers(
        StringBuilder builder,
        ImmutableArray<StreamInvokerEmissionSpec> streamInvokerEmissions)
    {
        AppendStreamInvokerDescriptorArray(builder, streamInvokerEmissions);
        builder.AppendLine();
        AppendStreamInvokerProviderMethods(builder);

        for (var index = 0; index < streamInvokerEmissions.Length; index++)
        {
            builder.AppendLine();
            AppendStreamInvokerMethod(builder, streamInvokerEmissions[index]);
        }
    }

    /// <summary>
    ///     发射 generated registry 的 stream invoker 描述符数组。
    /// </summary>
    private static void AppendStreamInvokerDescriptorArray(
        StringBuilder builder,
        ImmutableArray<StreamInvokerEmissionSpec> streamInvokerEmissions)
    {
        builder.AppendLine("    private static readonly global::GFramework.Cqrs.CqrsStreamInvokerDescriptorEntry[] StreamInvokerDescriptors =");
        builder.AppendLine("    [");
        for (var index = 0; index < streamInvokerEmissions.Length; index++)
        {
            var emission = streamInvokerEmissions[index];
            builder.Append("        new global::GFramework.Cqrs.CqrsStreamInvokerDescriptorEntry(typeof(");
            builder.Append(emission.RequestTypeDisplayName);
            builder.Append("), typeof(");
            builder.Append(emission.ResponseTypeDisplayName);
            builder.Append("), global::GFramework.Cqrs.CqrsStreamInvokerDescriptor.Create<");
            builder.Append(emission.ResponseTypeDisplayName);
            builder.Append(">(typeof(");
            builder.Append(emission.HandlerInterfaceDisplayName);
            builder.Append("), InvokeStreamHandler");
            builder.Append(emission.MethodIndex);
            builder.Append("))");
            builder.AppendLine(index == streamInvokerEmissions.Length - 1 ? string.Empty : ",");
        }
        builder.AppendLine("    ];");
    }

    /// <summary>
    ///     发射 generated registry 对 stream invoker provider 契约的实现方法。
    /// </summary>
    private static void AppendStreamInvokerProviderMethods(StringBuilder builder)
    {
        builder.Append("    global::System.Collections.Generic.IReadOnlyList<global::");
        builder.Append(CqrsRuntimeNamespace);
        builder.Append(".CqrsStreamInvokerDescriptorEntry> global::");
        builder.Append(CqrsRuntimeNamespace);
        builder.AppendLine(".IEnumeratesCqrsStreamInvokerDescriptors.GetDescriptors()");
        builder.AppendLine("    {");
        builder.AppendLine("        return StreamInvokerDescriptors;");
        builder.AppendLine("    }");
        builder.AppendLine();
        builder.Append("    public bool TryGetDescriptor(global::System.Type requestType, global::System.Type responseType, out global::");
        builder.Append(CqrsRuntimeNamespace);
        builder.AppendLine(".CqrsStreamInvokerDescriptor? descriptor)");
        builder.AppendLine("    {");
        builder.AppendLine("        if (requestType is null)");
        builder.AppendLine("            throw new global::System.ArgumentNullException(nameof(requestType));");
        builder.AppendLine("        if (responseType is null)");
        builder.AppendLine("            throw new global::System.ArgumentNullException(nameof(responseType));");
        builder.AppendLine();
        builder.AppendLine("        foreach (var entry in StreamInvokerDescriptors)");
        builder.AppendLine("        {");
        builder.AppendLine("            if (entry.RequestType == requestType && entry.ResponseType == responseType)");
        builder.AppendLine("            {");
        builder.AppendLine("                descriptor = entry.Descriptor;");
        builder.AppendLine("                return true;");
        builder.AppendLine("            }");
        builder.AppendLine("        }");
        builder.AppendLine();
        builder.AppendLine("        descriptor = null;");
        builder.AppendLine("        return false;");
        builder.AppendLine("    }");
    }

    /// <summary>
    ///     为单个 stream invoker 描述符发射对应的静态强类型桥接方法。
    /// </summary>
    private static void AppendStreamInvokerMethod(StringBuilder builder, StreamInvokerEmissionSpec emission)
    {
        builder.Append("    private static global::System.Collections.Generic.IAsyncEnumerable<");
        builder.Append(emission.ResponseTypeDisplayName);
        builder.Append("> InvokeStreamHandler");
        builder.Append(emission.MethodIndex);
        builder.Append("(object handler, object request, global::System.Threading.CancellationToken cancellationToken)");
        builder.AppendLine();
        builder.AppendLine("    {");
        builder.Append("        var typedHandler = (");
        builder.Append(emission.HandlerInterfaceDisplayName);
        builder.AppendLine(")handler;");
        builder.Append("        var typedRequest = (");
        builder.Append(emission.RequestTypeDisplayName);
        builder.AppendLine(")request;");
        builder.AppendLine("        return typedHandler.Handle(typedRequest, cancellationToken);");
        builder.AppendLine("    }");
    }
}
