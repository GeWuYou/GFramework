// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.SourceGenerators.Common.Constants;
using GFramework.SourceGenerators.Common.Incremental;

namespace GFramework.Cqrs.SourceGenerators.Cqrs;

/// <summary>
///     为当前编译程序集生成 AOT 安全的 CQRS 处理器注册器，作为编译期唯一的自动注册路径。
/// </summary>
[Generator]
public sealed partial class CqrsHandlerRegistryGenerator : IIncrementalGenerator
{
    private const string CqrsContractsNamespace = $"{PathContests.CqrsAbstractionsNamespace}.Cqrs";
    private const string CqrsRuntimeNamespace = PathContests.CqrsNamespace;
    private const string LoggingNamespace = "Microsoft.Extensions.Logging";
    private const string IRequestHandlerMetadataName = $"{CqrsContractsNamespace}.IRequestHandler`2";
    private const string INotificationHandlerMetadataName = $"{CqrsContractsNamespace}.INotificationHandler`1";
    private const string IStreamRequestHandlerMetadataName = $"{CqrsContractsNamespace}.IStreamRequestHandler`2";
    private const string IRequestMetadataName = $"{CqrsContractsNamespace}.IRequest`1";
    private const string IStreamRequestMetadataName = $"{CqrsContractsNamespace}.IStreamRequest`1";
    private const string INotificationMetadataName = $"{CqrsContractsNamespace}.INotification";
    private const string ICqrsHandlerRegistryMetadataName = $"{CqrsRuntimeNamespace}.ICqrsHandlerRegistry";
    private const string ICqrsRequestInvokerProviderMetadataName = $"{CqrsRuntimeNamespace}.ICqrsRequestInvokerProvider";
    private const string IEnumeratesCqrsRequestInvokerDescriptorsMetadataName =
        $"{CqrsRuntimeNamespace}.IEnumeratesCqrsRequestInvokerDescriptors";
    private const string CqrsRequestInvokerDescriptorMetadataName =
        $"{CqrsRuntimeNamespace}.CqrsRequestInvokerDescriptor";
    private const string CqrsRequestInvokerDescriptorEntryMetadataName =
        $"{CqrsRuntimeNamespace}.CqrsRequestInvokerDescriptorEntry";
    private const string ICqrsStreamInvokerProviderMetadataName = $"{CqrsRuntimeNamespace}.ICqrsStreamInvokerProvider";
    private const string IEnumeratesCqrsStreamInvokerDescriptorsMetadataName =
        $"{CqrsRuntimeNamespace}.IEnumeratesCqrsStreamInvokerDescriptors";
    private const string CqrsStreamInvokerDescriptorMetadataName =
        $"{CqrsRuntimeNamespace}.CqrsStreamInvokerDescriptor";
    private const string CqrsStreamInvokerDescriptorEntryMetadataName =
        $"{CqrsRuntimeNamespace}.CqrsStreamInvokerDescriptorEntry";
    private const string ICqrsNotificationInvokerProviderMetadataName =
        $"{CqrsRuntimeNamespace}.ICqrsNotificationInvokerProvider";
    private const string IEnumeratesCqrsNotificationInvokerDescriptorsMetadataName =
        $"{CqrsRuntimeNamespace}.IEnumeratesCqrsNotificationInvokerDescriptors";
    private const string CqrsNotificationInvokerDescriptorMetadataName =
        $"{CqrsRuntimeNamespace}.CqrsNotificationInvokerDescriptor";
    private const string CqrsNotificationInvokerDescriptorEntryMetadataName =
        $"{CqrsRuntimeNamespace}.CqrsNotificationInvokerDescriptorEntry";
    private const string ICqrsTypedRuntimeMetadataName = $"{CqrsContractsNamespace}.ICqrsTypedRuntime";
    private const string ICqrsDirectDispatchRuntimeMetadataName =
        $"{CqrsContractsNamespace}.ICqrsDirectDispatchRuntime";
    private const string CqrsDirectNotificationModeMetadataName =
        $"{CqrsContractsNamespace}.CqrsDirectNotificationMode";

    private const string CqrsHandlerRegistryAttributeMetadataName =
        $"{CqrsRuntimeNamespace}.CqrsHandlerRegistryAttribute";

    private const string ILoggerMetadataName = $"{LoggingNamespace}.ILogger";
    private const string IServiceCollectionMetadataName = "Microsoft.Extensions.DependencyInjection.IServiceCollection";
    private const string GeneratedNamespace = "GFramework.Generated.Cqrs";
    private const string GeneratedTypeName = "__GFrameworkGeneratedCqrsHandlerRegistry";
    private const string HintName = "CqrsHandlerRegistry.g.cs";

    private static readonly DiagnosticDescriptor UnsupportedHandlerForStaticRegistrationDiagnostic = new(
        "GF_Cqrs_001",
        "CQRS handler cannot be statically registered",
        "Cannot generate CQRS handler registry because handler(s) cannot be represented statically without reflection fallback: {0}",
        "GFramework.Cqrs.SourceGenerators",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var generationEnvironment = context.CompilationProvider
            .Select(static (compilation, _) => CreateGenerationEnvironment(compilation));

        // Restrict semantic analysis to type declarations that can actually contribute implemented interfaces,
        // and filter non-matching candidates before Collect() so unrelated syntax edits do not churn caching.
        var handlerCandidates = context.SyntaxProvider.CreateSyntaxProvider(
                static (node, _) => IsHandlerCandidate(node),
                static (syntaxContext, _) => TransformHandlerCandidate(syntaxContext))
            .Where(static candidate => candidate.HasValue)
            .Select(static (candidate, _) => candidate!.Value)
            .Collect()
            .Select(static (candidates, _) => new EquatableArray<HandlerCandidateAnalysis>(candidates));

        context.RegisterSourceOutput(
            generationEnvironment.Combine(handlerCandidates),
            static (productionContext, pair) => Execute(productionContext, pair.Left, pair.Right));
    }

    private static GenerationEnvironment CreateGenerationEnvironment(Compilation compilation)
    {
        var generationEnabled = IsGenerationEnabled(compilation);
        var supportsRequestInvokerProvider = HasInvokerProviderContracts(compilation,
            ICqrsRequestInvokerProviderMetadataName, IEnumeratesCqrsRequestInvokerDescriptorsMetadataName,
            CqrsRequestInvokerDescriptorMetadataName, CqrsRequestInvokerDescriptorEntryMetadataName);
        var supportsStreamInvokerProvider = HasInvokerProviderContracts(compilation,
            ICqrsStreamInvokerProviderMetadataName, IEnumeratesCqrsStreamInvokerDescriptorsMetadataName,
            CqrsStreamInvokerDescriptorMetadataName, CqrsStreamInvokerDescriptorEntryMetadataName);
        var supportsNotificationInvokerProvider = HasInvokerProviderContracts(compilation,
                ICqrsNotificationInvokerProviderMetadataName, IEnumeratesCqrsNotificationInvokerDescriptorsMetadataName,
                CqrsNotificationInvokerDescriptorMetadataName, CqrsNotificationInvokerDescriptorEntryMetadataName) &&
            HasNotificationInvokerFactory(compilation, CqrsNotificationInvokerDescriptorMetadataName);
        var assemblyHandlerLifetime = TryReadHandlerLifetimeAttribute(
            compilation.Assembly.GetAttributes(), out var configuredLifetime) ? configuredLifetime : 0;
        TryReadGenerateMediatorAttribute(compilation, out var generateMediator, out var mediatorTypeName, out var mediatorNamespace);
        var typedInvokerFactoriesAvailable =
            (!supportsRequestInvokerProvider || HasTypedInvokerFactory(compilation, CqrsRequestInvokerDescriptorMetadataName, stream: false)) &&
            (!supportsStreamInvokerProvider || HasTypedInvokerFactory(compilation, CqrsStreamInvokerDescriptorMetadataName, stream: true));

        var supportsDirectDispatchRuntime =
            compilation.GetTypeByMetadataName(ICqrsDirectDispatchRuntimeMetadataName) is not null &&
            compilation.GetTypeByMetadataName(CqrsDirectNotificationModeMetadataName) is not null;

        var supportsDirectNotificationInvokerFactory =
            supportsNotificationInvokerProvider &&
            HasNotificationInvokerDirectFactory(compilation, CqrsNotificationInvokerDescriptorMetadataName);

        return new GenerationEnvironment(
            generationEnabled, supportsRequestInvokerProvider, supportsStreamInvokerProvider,
            supportsNotificationInvokerProvider, typedInvokerFactoriesAvailable, assemblyHandlerLifetime,
            generateMediator, mediatorTypeName, mediatorNamespace, supportsDirectDispatchRuntime,
            supportsDirectNotificationInvokerFactory);
    }

    private static bool IsGenerationEnabled(Compilation compilation)
    {
        return compilation.GetTypeByMetadataName(IRequestHandlerMetadataName) is not null &&
               compilation.GetTypeByMetadataName(INotificationHandlerMetadataName) is not null &&
               compilation.GetTypeByMetadataName(IStreamRequestHandlerMetadataName) is not null &&
               compilation.GetTypeByMetadataName(ICqrsHandlerRegistryMetadataName) is not null &&
               compilation.GetTypeByMetadataName(CqrsHandlerRegistryAttributeMetadataName) is not null &&
               compilation.GetTypeByMetadataName(ILoggerMetadataName) is not null &&
               compilation.GetTypeByMetadataName(IServiceCollectionMetadataName) is not null;
    }

    private static bool HasInvokerProviderContracts(
        Compilation compilation,
        string providerMetadataName,
        string enumeratorMetadataName,
        string descriptorMetadataName,
        string entryMetadataName)
    {
        return compilation.GetTypeByMetadataName(providerMetadataName) is not null &&
               compilation.GetTypeByMetadataName(enumeratorMetadataName) is not null &&
               compilation.GetTypeByMetadataName(descriptorMetadataName) is not null &&
               compilation.GetTypeByMetadataName(entryMetadataName) is not null;
    }

    private static bool IsHandlerCandidate(SyntaxNode node)
    {
        if (node is not (ClassDeclarationSyntax or StructDeclarationSyntax or RecordDeclarationSyntax))
            return false;

        var typeDeclaration = (TypeDeclarationSyntax)node;
        if (typeDeclaration.BaseList is not { Types.Count: > 0 })
            return false;

        if (typeDeclaration.TypeParameterList is { Parameters.Count: > 0 })
            return false;

        foreach (var modifier in typeDeclaration.Modifiers)
        {
            if (modifier.IsKind(SyntaxKind.AbstractKeyword))
                return false;
        }

        return true;
    }

    private static HandlerCandidateAnalysis? TransformHandlerCandidate(GeneratorSyntaxContext context)
    {
        if (context.Node is not TypeDeclarationSyntax typeDeclaration)
            return null;

        if (context.SemanticModel.GetDeclaredSymbol(typeDeclaration) is not INamedTypeSymbol type)
            return null;

        if (!IsConcreteHandlerType(type))
            return null;

        var handlerInterfaces = GetSupportedHandlerInterfaces(type);

        if (handlerInterfaces.IsDefaultOrEmpty)
            return null;

        return CreateHandlerCandidateAnalysis(context.SemanticModel.Compilation, type, handlerInterfaces);
    }

    /// <summary>
    ///     收集当前实现类型已经关闭的 CQRS handler 接口，并按稳定显示名排序以保证生成输出可重复。
    /// </summary>
    private static ImmutableArray<INamedTypeSymbol> GetSupportedHandlerInterfaces(INamedTypeSymbol type)
    {
        List<INamedTypeSymbol>? matches = null;
        foreach (var interfaceType in type.AllInterfaces)
        {
            if (!IsSupportedHandlerInterface(interfaceType))
                continue;

            matches ??= [];
            matches.Add(interfaceType);
        }

        if (matches is null)
            return [];

        if (matches.Count > 1)
        {
            matches.Sort(static (left, right) =>
                StringComparer.Ordinal.Compare(GetTypeSortKey(left), GetTypeSortKey(right)));
        }

        return [.. matches];
    }

    /// <summary>
    ///     将单个实现类型的 handler 接口拆分为直接注册、实现类型反射注册、精确反射注册与不可静态表示四类结果。
    /// </summary>
    private static HandlerCandidateAnalysis CreateHandlerCandidateAnalysis(
        Compilation compilation,
        INamedTypeSymbol type,
        ImmutableArray<INamedTypeSymbol> handlerInterfaces)
    {
        var implementationTypeDisplayName = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var implementationLogName = GetLogDisplayName(type);
        var canReferenceImplementation = CanReferenceFromGeneratedRegistry(compilation, type);
        var registrations = ImmutableArray.CreateBuilder<HandlerRegistrationSpec>(handlerInterfaces.Length);
        var reflectedImplementationRegistrations =
            ImmutableArray.CreateBuilder<ReflectedImplementationRegistrationSpec>(handlerInterfaces.Length);
        var preciseReflectedRegistrations =
            ImmutableArray.CreateBuilder<PreciseReflectedRegistrationSpec>(handlerInterfaces.Length);
        string? unsupportedHandlerTypeMetadataName = null;
        foreach (var handlerInterface in handlerInterfaces)
        {
            if (TryAddStaticHandlerRegistration(
                    compilation,
                    handlerInterface,
                    canReferenceImplementation,
                    implementationTypeDisplayName,
                    implementationLogName,
                    registrations,
                    reflectedImplementationRegistrations,
                    preciseReflectedRegistrations))
            {
                continue;
            }

            unsupportedHandlerTypeMetadataName ??= GetReflectionTypeMetadataName(type);
        }

        int? explicitLifetime = TryReadHandlerLifetimeAttribute(type.GetAttributes(), out var classLifetime)
            ? classLifetime
            : null;
        return new HandlerCandidateAnalysis(
            implementationTypeDisplayName,
            implementationLogName,
            registrations.ToImmutable(),
            reflectedImplementationRegistrations.ToImmutable(),
            preciseReflectedRegistrations.ToImmutable(),
            canReferenceImplementation ? null : GetReflectionTypeMetadataName(type),
            unsupportedHandlerTypeMetadataName,
            explicitLifetime);
    }

    /// <summary>
    ///     尝试为单个 handler 接口选择可静态生成的注册表示。
    /// </summary>
    private static bool TryAddStaticHandlerRegistration(
        Compilation compilation,
        INamedTypeSymbol handlerInterface,
        bool canReferenceImplementation,
        string implementationTypeDisplayName,
        string implementationLogName,
        ImmutableArray<HandlerRegistrationSpec>.Builder registrations,
        ImmutableArray<ReflectedImplementationRegistrationSpec>.Builder reflectedImplementationRegistrations,
        ImmutableArray<PreciseReflectedRegistrationSpec>.Builder preciseReflectedRegistrations)
    {
        var canReferenceHandlerInterface = CanReferenceFromGeneratedRegistry(compilation, handlerInterface);
        if (canReferenceImplementation && canReferenceHandlerInterface)
        {
            registrations.Add(new HandlerRegistrationSpec(
                handlerInterface.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                implementationTypeDisplayName,
                GetLogDisplayName(handlerInterface),
                implementationLogName,
                TryCreateRequestInvokerRegistrationSpec(handlerInterface, out var requestInvokerRegistration)
                    ? requestInvokerRegistration
                    : null,
                TryCreateStreamInvokerRegistrationSpec(handlerInterface, out var streamInvokerRegistration)
                    ? streamInvokerRegistration
                    : null,
                TryCreateNotificationInvokerRegistrationSpec(handlerInterface, out var notificationInvokerRegistration)
                    ? notificationInvokerRegistration
                    : null));
            return true;
        }

        if (!canReferenceImplementation && canReferenceHandlerInterface)
        {
            reflectedImplementationRegistrations.Add(new ReflectedImplementationRegistrationSpec(
                handlerInterface.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                GetLogDisplayName(handlerInterface),
                TryCreateRequestInvokerRegistrationSpec(handlerInterface, out var requestInvokerRegistration)
                    ? requestInvokerRegistration
                    : null,
                TryCreateStreamInvokerRegistrationSpec(handlerInterface, out var streamInvokerRegistration)
                    ? streamInvokerRegistration
                    : null,
                TryCreateNotificationInvokerRegistrationSpec(handlerInterface, out var notificationInvokerRegistration)
                    ? notificationInvokerRegistration
                    : null));
            return true;
        }

        if (!TryCreatePreciseReflectedRegistration(compilation, handlerInterface, out var preciseReflectedRegistration))
            return false;

        preciseReflectedRegistrations.Add(preciseReflectedRegistration);
        return true;
    }

    /// <summary>
    ///     当当前直接注册项属于请求处理器时，提取 request invoker provider 所需的请求/响应类型显示名。
    /// </summary>
    private static bool TryCreateRequestInvokerRegistrationSpec(
        INamedTypeSymbol handlerInterface,
        out RequestInvokerRegistrationSpec requestInvokerRegistration)
    {
        var original = handlerInterface.OriginalDefinition;
        if (handlerInterface.TypeArguments.Length != 2 ||
            !string.Equals(original.Name, "IRequestHandler", StringComparison.Ordinal) ||
            original.ContainingType is not null ||
            !IsCqrsContractsNamespace(original.ContainingNamespace))
        {
            requestInvokerRegistration = default;
            return false;
        }

        var requestType = handlerInterface.TypeArguments[0];
        requestInvokerRegistration = new RequestInvokerRegistrationSpec(
            requestType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            handlerInterface.TypeArguments[1].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            IsPubliclyAccessibleType(requestType) &&
            IsPubliclyAccessibleType(handlerInterface.TypeArguments[1]),
            requestType.IsSealed,
            requestType.IsValueType);
        return true;
    }

    /// <summary>
    ///     当当前直接注册项属于流式请求处理器时，提取 stream invoker provider 所需的请求/响应类型显示名。
    /// </summary>
    private static bool TryCreateStreamInvokerRegistrationSpec(
        INamedTypeSymbol handlerInterface,
        out StreamInvokerRegistrationSpec streamInvokerRegistration)
    {
        var original = handlerInterface.OriginalDefinition;
        if (handlerInterface.TypeArguments.Length != 2 ||
            !string.Equals(original.Name, "IStreamRequestHandler", StringComparison.Ordinal) ||
            original.ContainingType is not null ||
            !IsCqrsContractsNamespace(original.ContainingNamespace))
        {
            streamInvokerRegistration = default;
            return false;
        }

        var streamRequestType = handlerInterface.TypeArguments[0];
        streamInvokerRegistration = new StreamInvokerRegistrationSpec(
            streamRequestType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            handlerInterface.TypeArguments[1].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            IsPubliclyAccessibleType(streamRequestType) &&
            IsPubliclyAccessibleType(handlerInterface.TypeArguments[1]),
            streamRequestType.IsSealed,
            streamRequestType.IsValueType);
        return true;
    }

    /// <summary>
    ///     当当前直接注册项属于通知处理器时，提取 notification invoker provider 所需的通知类型显示名。
    /// </summary>
    private static bool TryCreateNotificationInvokerRegistrationSpec(
        INamedTypeSymbol handlerInterface,
        out NotificationInvokerRegistrationSpec notificationInvokerRegistration)
    {
        var original = handlerInterface.OriginalDefinition;
        if (handlerInterface.TypeArguments.Length != 1 ||
            !string.Equals(original.Name, "INotificationHandler", StringComparison.Ordinal) ||
            original.ContainingType is not null ||
            !IsCqrsContractsNamespace(original.ContainingNamespace))
        {
            notificationInvokerRegistration = default;
            return false;
        }

        var notificationType = handlerInterface.TypeArguments[0];
        notificationInvokerRegistration = new NotificationInvokerRegistrationSpec(
            notificationType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            IsPubliclyAccessibleType(notificationType),
            notificationType.IsSealed,
            notificationType.IsValueType);
        return true;
    }

    /// <summary>
    ///     执行 CQRS handler registry 生成管线的最终发射阶段，将候选 handler 汇总为 <c>CqrsHandlerRegistry.g.cs</c>。
    ///     若存在无法静态表示的 handler，报告 <c>GF_Cqrs_001</c> 并放弃生成，避免输出不完整的注册器。
    /// </summary>
    private static void Execute(
        SourceProductionContext context,
        GenerationEnvironment generationEnvironment,
        EquatableArray<HandlerCandidateAnalysis> candidates)
    {
        if (!generationEnvironment.GenerationEnabled)
            return;

        var registrations = CollectRegistrations(candidates);

        if (registrations.Count == 0)
            return;

        if (!generationEnvironment.TypedInvokerFactoriesAvailable)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                IncompatibleRuntimeContractDiagnostic,
                Location.None));
            return;
        }

        var unsupportedHandlerNames = registrations
            .Select(static registration => registration.UnsupportedHandlerTypeMetadataName)
            .Where(static typeMetadataName => !string.IsNullOrWhiteSpace(typeMetadataName))
            .Distinct(StringComparer.Ordinal)
            .OrderBy(static name => name, StringComparer.Ordinal)
            .Cast<string>()
            .ToArray();

        if (unsupportedHandlerNames.Length > 0)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                UnsupportedHandlerForStaticRegistrationDiagnostic,
                Location.None,
                string.Join(", ", unsupportedHandlerNames)));
            return;
        }

        context.AddSource(
            HintName,
            GenerateSource(generationEnvironment, registrations));

        if (generationEnvironment.GenerateMediator)
        {
            context.AddSource(
                MediatorHintName,
                GenerateMediatorSource(generationEnvironment, registrations));
        }
    }

    private static List<ImplementationRegistrationSpec> CollectRegistrations(
        EquatableArray<HandlerCandidateAnalysis> candidates)
    {
        var registrations = new List<ImplementationRegistrationSpec>();

        // Partial declarations surface the same symbol through multiple syntax nodes.
        // Collapse them by implementation type so direct and reflected registrations stay stable and duplicate-free.
        var uniqueCandidates = new Dictionary<string, HandlerCandidateAnalysis>(StringComparer.Ordinal);

        foreach (var candidate in candidates)
        {
            uniqueCandidates[candidate.ImplementationTypeDisplayName] = candidate;
        }

        foreach (var candidate in uniqueCandidates.Values)
        {
            registrations.Add(new ImplementationRegistrationSpec(
                candidate.ImplementationTypeDisplayName,
                candidate.ImplementationLogName,
                candidate.Registrations,
                candidate.ReflectedImplementationRegistrations,
                candidate.PreciseReflectedRegistrations,
                candidate.ReflectionTypeMetadataName,
                candidate.UnsupportedHandlerTypeMetadataName,
                candidate.ExplicitLifetime));
        }

        registrations.Sort(static (left, right) =>
            StringComparer.Ordinal.Compare(left.ImplementationLogName, right.ImplementationLogName));
        return registrations;
    }
}
