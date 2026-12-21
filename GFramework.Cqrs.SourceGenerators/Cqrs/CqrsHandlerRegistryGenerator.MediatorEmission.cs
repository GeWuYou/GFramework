// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Cqrs.SourceGenerators.Cqrs;

/// <summary>Emits notification invoker metadata and optional monomorphized CQRS mediator source.</summary>
public sealed partial class CqrsHandlerRegistryGenerator
{
    private const string MediatorHintName = "CqrsMediator.g.cs";
    private const string DefaultMediatorNamespace = "GFramework.Generated.Cqrs";
    private const string DefaultMediatorTypeName = "CqrsMediator";

    private static bool TryReadHandlerLifetimeAttribute(ImmutableArray<AttributeData> attributes, out int lifetime)
    {
        foreach (var attribute in attributes)
        {
            if (attribute.AttributeClass is not { } attributeClass)
                continue;

            if (!string.Equals(attributeClass.Name, "CqrsHandlerLifetimeAttribute", StringComparison.Ordinal) ||
                !IsCqrsContractsNamespace(attributeClass.ContainingNamespace))
            {
                continue;
            }

            if (attribute.ConstructorArguments.Length == 1 &&
                attribute.ConstructorArguments[0].Value is int value)
            {
                // Match runtime reflection fallback (CqrsHandlerRegistrar.ResolveHandlerLifetime):
                // unrecognized enum casts explicitly fall back to Transient (0) rather than inheriting assembly lifetime.
                lifetime = value is 1 or 2 ? value : 0;
                return true;
            }
        }

        lifetime = 0;
        return false;
    }

    private static void TryReadGenerateMediatorAttribute(
        Compilation compilation,
        out bool generateMediator,
        out string mediatorTypeName,
        out string mediatorNamespace)
    {
        generateMediator = false;
        mediatorTypeName = DefaultMediatorTypeName;
        mediatorNamespace = DefaultMediatorNamespace;

        if (compilation.GetTypeByMetadataName(ICqrsTypedRuntimeMetadataName) is null)
            return;

        foreach (var attribute in compilation.Assembly.GetAttributes())
        {
            if (attribute.AttributeClass is not { } attributeClass)
                continue;

            if (!string.Equals(attributeClass.Name, "GenerateCqrsMediatorAttribute", StringComparison.Ordinal) ||
                !IsCqrsContractsNamespace(attributeClass.ContainingNamespace))
            {
                continue;
            }

            var typeName = DefaultMediatorTypeName;
            var ns = DefaultMediatorNamespace;

            foreach (var namedArgument in attribute.NamedArguments)
            {
                if (string.Equals(namedArgument.Key, "TypeName", StringComparison.Ordinal) &&
                    namedArgument.Value.Value is string rawTypeName &&
                    !string.IsNullOrWhiteSpace(rawTypeName))
                {
                    if (!SyntaxFacts.IsValidIdentifier(rawTypeName))
                        return;

                    typeName = rawTypeName;
                }
                else if (string.Equals(namedArgument.Key, "Namespace", StringComparison.Ordinal) &&
                         namedArgument.Value.Value is string rawNamespace &&
                         !string.IsNullOrWhiteSpace(rawNamespace))
                {
                    if (!IsValidNamespaceName(rawNamespace))
                        return;

                    ns = rawNamespace;
                }
            }

            generateMediator = true;
            mediatorTypeName = typeName;
            mediatorNamespace = ns;
            return;
        }
    }

    private static bool IsValidNamespaceName(string value)
    {
        var segments = value.Split('.');
        if (segments.Length == 0)
            return false;

        foreach (var segment in segments)
        {
            if (!SyntaxFacts.IsValidIdentifier(segment))
                return false;
        }

        return true;
    }

    private static bool IsPubliclyAccessibleType(ITypeSymbol type)
    {
        if (type.TypeKind is TypeKind.Error or TypeKind.Dynamic)
            return false;

        switch (type)
        {
            case IArrayTypeSymbol arrayType:
                return IsPubliclyAccessibleType(arrayType.ElementType);
            case INamedTypeSymbol namedType:
                for (var current = namedType; current is not null; current = current.ContainingType)
                {
                    if (current.DeclaredAccessibility != Accessibility.Public)
                        return false;

                    foreach (var typeArgument in current.TypeArguments)
                    {
                        if (!IsPubliclyAccessibleType(typeArgument))
                            return false;
                    }
                }

                return true;
            case IPointerTypeSymbol:
            case IFunctionPointerTypeSymbol:
            case ITypeParameterSymbol:
                return false;
            default:
                return true;
        }
    }

    private static ImmutableArray<NotificationInvokerEmissionSpec> CreateNotificationInvokerEmissions(
        bool supportsNotificationInvokerProvider,
        IReadOnlyList<ImplementationRegistrationSpec> registrations)
    {
        if (!supportsNotificationInvokerProvider)
            return [];

        var builder = ImmutableArray.CreateBuilder<NotificationInvokerEmissionSpec>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var methodIndex = 0;

        foreach (var registration in registrations)
        {
            foreach (var directRegistration in registration.DirectRegistrations)
            {
                if (directRegistration.NotificationInvokerRegistration is not { } spec)
                    continue;

                if (!seen.Add(spec.NotificationTypeDisplayName))
                    continue;

                builder.Add(new NotificationInvokerEmissionSpec(
                    spec.NotificationTypeDisplayName,
                    directRegistration.HandlerInterfaceDisplayName,
                    methodIndex++));
            }

            foreach (var reflectedRegistration in registration.ReflectedImplementationRegistrations)
            {
                if (reflectedRegistration.NotificationInvokerRegistration is not { } spec)
                    continue;

                if (!seen.Add(spec.NotificationTypeDisplayName))
                    continue;

                builder.Add(new NotificationInvokerEmissionSpec(
                    spec.NotificationTypeDisplayName,
                    reflectedRegistration.HandlerInterfaceDisplayName,
                    methodIndex++));
            }
        }

        return builder.ToImmutable();
    }

    private static void AppendNotificationInvokerProviderMembers(
        StringBuilder builder,
        ImmutableArray<NotificationInvokerEmissionSpec> emissions)
    {
        AppendNotificationInvokerDescriptorArray(builder, emissions);
        builder.AppendLine();
        AppendNotificationInvokerProviderMethods(builder);

        for (var index = 0; index < emissions.Length; index++)
        {
            builder.AppendLine();
            AppendNotificationInvokerMethod(builder, emissions[index]);
        }
    }

    private static void AppendNotificationInvokerDescriptorArray(
        StringBuilder builder,
        ImmutableArray<NotificationInvokerEmissionSpec> emissions)
    {
        builder.AppendLine("    private static readonly global::GFramework.Cqrs.CqrsNotificationInvokerDescriptorEntry[] NotificationInvokerDescriptors =");
        builder.AppendLine("    [");
        for (var index = 0; index < emissions.Length; index++)
        {
            var emission = emissions[index];
            builder.Append("        new global::GFramework.Cqrs.CqrsNotificationInvokerDescriptorEntry(typeof(");
            builder.Append(emission.NotificationTypeDisplayName);
            builder.Append("), global::GFramework.Cqrs.CqrsNotificationInvokerDescriptor.Create(typeof(");
            builder.Append(emission.HandlerInterfaceDisplayName);
            builder.Append("), InvokeNotificationHandler");
            builder.Append(emission.MethodIndex);
            builder.Append("))");
            builder.AppendLine(index == emissions.Length - 1 ? string.Empty : ",");
        }
        builder.AppendLine("    ];");
    }

    private static void AppendNotificationInvokerProviderMethods(StringBuilder builder)
    {
        builder.Append("    global::System.Collections.Generic.IReadOnlyList<global::");
        builder.Append(CqrsRuntimeNamespace);
        builder.Append(".CqrsNotificationInvokerDescriptorEntry> global::");
        builder.Append(CqrsRuntimeNamespace);
        builder.AppendLine(".IEnumeratesCqrsNotificationInvokerDescriptors.GetDescriptors()");
        builder.AppendLine("    {");
        builder.AppendLine("        return NotificationInvokerDescriptors;");
        builder.AppendLine("    }");
        builder.AppendLine();
        builder.Append("    public bool TryGetDescriptor(global::System.Type notificationType, out global::");
        builder.Append(CqrsRuntimeNamespace);
        builder.AppendLine(".CqrsNotificationInvokerDescriptor? descriptor)");
        builder.AppendLine("    {");
        builder.AppendLine("        if (notificationType is null)");
        builder.AppendLine("            throw new global::System.ArgumentNullException(nameof(notificationType));");
        builder.AppendLine();
        builder.AppendLine("        foreach (var entry in NotificationInvokerDescriptors)");
        builder.AppendLine("        {");
        builder.AppendLine("            if (entry.NotificationType == notificationType)");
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

    private static void AppendNotificationInvokerMethod(
        StringBuilder builder,
        NotificationInvokerEmissionSpec emission)
    {
        builder.Append("    private static global::System.Threading.Tasks.ValueTask InvokeNotificationHandler");
        builder.Append(emission.MethodIndex);
        builder.AppendLine("(object handler, object notification, global::System.Threading.CancellationToken cancellationToken)");
        builder.AppendLine("    {");
        builder.Append("        var typedHandler = (");
        builder.Append(emission.HandlerInterfaceDisplayName);
        builder.AppendLine(")handler;");
        builder.Append("        var typedNotification = (");
        builder.Append(emission.NotificationTypeDisplayName);
        builder.AppendLine(")notification;");
        builder.AppendLine("        return typedHandler.Handle(typedNotification, cancellationToken);");
        builder.AppendLine("    }");
    }

    private static string GenerateMediatorSource(
        GenerationEnvironment environment,
        IReadOnlyList<ImplementationRegistrationSpec> registrations)
    {
        var requests = new Dictionary<string, string>(StringComparer.Ordinal);
        var streams = new Dictionary<string, string>(StringComparer.Ordinal);
        var notifications = new HashSet<string>(StringComparer.Ordinal);

        foreach (var registration in registrations)
        {
            foreach (var direct in registration.DirectRegistrations)
            {
                CollectMediatorOverloads(
                    direct.RequestInvokerRegistration,
                    direct.StreamInvokerRegistration,
                    direct.NotificationInvokerRegistration,
                    requests,
                    streams,
                    notifications);
            }

            foreach (var reflected in registration.ReflectedImplementationRegistrations)
            {
                CollectMediatorOverloads(
                    reflected.RequestInvokerRegistration,
                    reflected.StreamInvokerRegistration,
                    reflected.NotificationInvokerRegistration,
                    requests,
                    streams,
                    notifications);
            }
        }

        var builder = new StringBuilder();
        AppendMediatorHeader(builder, environment);
        AppendMediatorRequestOverloads(builder, requests);
        AppendMediatorNotificationOverloads(builder, notifications);
        AppendMediatorStreamOverloads(builder, streams);
        AppendMediatorInterfaceMethods(builder);
        builder.AppendLine("}");
        return builder.ToString();
    }

    private static void AppendMediatorHeader(StringBuilder builder, GenerationEnvironment environment)
    {
        builder.AppendLine("// <auto-generated />");
        builder.AppendLine("#nullable enable");
        builder.AppendLine();
        builder.Append("namespace ");
        builder.Append(environment.MediatorNamespace);
        builder.AppendLine(";");
        builder.AppendLine();
        builder.AppendLine("/// <summary>Generated, monomorphized CQRS mediator forwarding directly to typed dispatch paths.</summary>");
        builder.Append("public sealed class ");
        builder.Append(environment.MediatorTypeName);
        builder.Append(" : global::");
        builder.Append(CqrsContractsNamespace);
        builder.AppendLine(".ICqrsTypedRuntime");
        builder.AppendLine("{");
        builder.Append("    private readonly global::");
        builder.Append(CqrsContractsNamespace);
        builder.AppendLine(".ICqrsRuntime _runtime;");
        builder.Append("    private readonly global::");
        builder.Append(CqrsContractsNamespace);
        builder.AppendLine(".ICqrsTypedRuntime? _typedRuntime;");
        builder.AppendLine();
        builder.AppendLine("    /// <summary>Initializes the generated mediator over the configured CQRS runtime.</summary>");
        builder.Append("    public ");
        builder.Append(environment.MediatorTypeName);
        builder.Append("(global::");
        builder.Append(CqrsContractsNamespace);
        builder.AppendLine(".ICqrsRuntime runtime)");
        builder.AppendLine("    {");
        builder.AppendLine("        _runtime = runtime ?? throw new global::System.ArgumentNullException(nameof(runtime));");
        builder.Append("        _typedRuntime = runtime as global::");
        builder.Append(CqrsContractsNamespace);
        builder.AppendLine(".ICqrsTypedRuntime;");
        builder.AppendLine("    }");
    }

    private static void AppendMediatorRequestOverloads(StringBuilder builder, Dictionary<string, string> requests)
    {
        foreach (var pair in requests.OrderBy(static item => item.Key, StringComparer.Ordinal))
        {
            builder.AppendLine();
            builder.AppendLine("    /// <summary>Dispatches this concrete request directly through the typed runtime fast path.</summary>");
            builder.Append("    public global::System.Threading.Tasks.ValueTask<");
            builder.Append(pair.Value);
            builder.Append("> SendAsync(");
            builder.Append(pair.Key);
            builder.AppendLine(" request, global::System.Threading.CancellationToken cancellationToken = default)");
            builder.AppendLine("    {");
            builder.Append("        return _typedRuntime is not null ? _typedRuntime.SendAsync<");
            builder.Append(pair.Key);
            builder.Append(", ");
            builder.Append(pair.Value);
            builder.Append(">(request, cancellationToken) : _runtime.SendAsync<");
            builder.Append(pair.Value);
            builder.AppendLine(">(request, cancellationToken);");
            builder.AppendLine("    }");
        }
    }

    private static void AppendMediatorNotificationOverloads(StringBuilder builder, HashSet<string> notifications)
    {
        foreach (var notificationType in notifications.OrderBy(static item => item, StringComparer.Ordinal))
        {
            builder.AppendLine();
            builder.AppendLine("    /// <summary>Publishes this concrete notification through the configured runtime.</summary>");
            builder.Append("    public global::System.Threading.Tasks.ValueTask PublishAsync(");
            builder.Append(notificationType);
            builder.AppendLine(" notification, global::System.Threading.CancellationToken cancellationToken = default)");
            builder.AppendLine("    {");
            builder.Append("        return _runtime.PublishAsync<");
            builder.Append(notificationType);
            builder.AppendLine(">(notification, cancellationToken);");
            builder.AppendLine("    }");
        }
    }

    private static void AppendMediatorStreamOverloads(StringBuilder builder, Dictionary<string, string> streams)
    {
        foreach (var pair in streams.OrderBy(static item => item.Key, StringComparer.Ordinal))
        {
            builder.AppendLine();
            builder.AppendLine("    /// <summary>Creates a response stream directly through the typed runtime fast path.</summary>");
            builder.Append("    public global::System.Collections.Generic.IAsyncEnumerable<");
            builder.Append(pair.Value);
            builder.Append("> CreateStream(");
            builder.Append(pair.Key);
            builder.AppendLine(" request, global::System.Threading.CancellationToken cancellationToken = default)");
            builder.AppendLine("    {");
            builder.Append("        return _typedRuntime is not null ? _typedRuntime.CreateStream<");
            builder.Append(pair.Key);
            builder.Append(", ");
            builder.Append(pair.Value);
            builder.Append(">(request, cancellationToken) : _runtime.CreateStream<");
            builder.Append(pair.Value);
            builder.AppendLine(">(request, cancellationToken);");
            builder.AppendLine("    }");
        }
    }

    private static void AppendMediatorInterfaceMethods(StringBuilder builder)
    {
        builder.AppendLine();
        builder.AppendLine("    /// <inheritdoc />");
        builder.Append("    public global::System.Threading.Tasks.ValueTask<TResponse> SendAsync<TResponse>(global::");
        builder.Append(CqrsContractsNamespace);
        builder.AppendLine(".IRequest<TResponse> request, global::System.Threading.CancellationToken cancellationToken = default)");
        builder.AppendLine("        => _runtime.SendAsync(request, cancellationToken);");
        builder.AppendLine();
        builder.AppendLine("    /// <inheritdoc />");
        builder.Append("    public global::System.Threading.Tasks.ValueTask<TResponse> SendAsync<TRequest, TResponse>(TRequest request, global::System.Threading.CancellationToken cancellationToken = default) where TRequest : global::");
        builder.Append(CqrsContractsNamespace);
        builder.AppendLine(".IRequest<TResponse>");
        builder.AppendLine("        => _typedRuntime is not null ? _typedRuntime.SendAsync<TRequest, TResponse>(request, cancellationToken) : _runtime.SendAsync<TResponse>(request, cancellationToken);");
        builder.AppendLine();
        builder.AppendLine("    /// <inheritdoc />");
        builder.Append("    public global::System.Threading.Tasks.ValueTask PublishAsync<TNotification>(TNotification notification, global::System.Threading.CancellationToken cancellationToken = default) where TNotification : global::");
        builder.Append(CqrsContractsNamespace);
        builder.AppendLine(".INotification");
        builder.AppendLine("        => _runtime.PublishAsync(notification, cancellationToken);");
        builder.AppendLine();
        builder.AppendLine("    /// <inheritdoc />");
        builder.Append("    public global::System.Collections.Generic.IAsyncEnumerable<TResponse> CreateStream<TResponse>(global::");
        builder.Append(CqrsContractsNamespace);
        builder.AppendLine(".IStreamRequest<TResponse> request, global::System.Threading.CancellationToken cancellationToken = default)");
        builder.AppendLine("        => _runtime.CreateStream(request, cancellationToken);");
        builder.AppendLine();
        builder.AppendLine("    /// <inheritdoc />");
        builder.Append("    public global::System.Collections.Generic.IAsyncEnumerable<TResponse> CreateStream<TRequest, TResponse>(TRequest request, global::System.Threading.CancellationToken cancellationToken = default) where TRequest : global::");
        builder.Append(CqrsContractsNamespace);
        builder.AppendLine(".IStreamRequest<TResponse>");
        builder.AppendLine("        => _typedRuntime is not null ? _typedRuntime.CreateStream<TRequest, TResponse>(request, cancellationToken) : _runtime.CreateStream<TResponse>(request, cancellationToken);");
    }

    private static void CollectMediatorOverloads(
        RequestInvokerRegistrationSpec? requestSpec,
        StreamInvokerRegistrationSpec? streamSpec,
        NotificationInvokerRegistrationSpec? notificationSpec,
        Dictionary<string, string> requests,
        Dictionary<string, string> streams,
        HashSet<string> notifications)
    {
        if (requestSpec is { IsPubliclyAccessible: true } req && !requests.ContainsKey(req.RequestTypeDisplayName))
            requests.Add(req.RequestTypeDisplayName, req.ResponseTypeDisplayName);

        if (streamSpec is { IsPubliclyAccessible: true } stream && !streams.ContainsKey(stream.RequestTypeDisplayName))
            streams.Add(stream.RequestTypeDisplayName, stream.ResponseTypeDisplayName);

        if (notificationSpec is { IsPubliclyAccessible: true } notification)
            notifications.Add(notification.NotificationTypeDisplayName);
    }
}
