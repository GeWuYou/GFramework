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
        ImmutableArray<NotificationInvokerEmissionSpec> emissions,
        bool supportsDirectFactory)
    {
        AppendNotificationInvokerDescriptorArray(builder, emissions, supportsDirectFactory);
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
        ImmutableArray<NotificationInvokerEmissionSpec> emissions,
        bool supportsDirectFactory)
    {
        var factoryMethod = supportsDirectFactory ? "CreateDirect" : "Create";
        builder.AppendLine("    private static readonly global::GFramework.Cqrs.CqrsNotificationInvokerDescriptorEntry[] NotificationInvokerDescriptors =");
        builder.AppendLine("    [");
        for (var index = 0; index < emissions.Length; index++)
        {
            var emission = emissions[index];
            builder.Append("        new global::GFramework.Cqrs.CqrsNotificationInvokerDescriptorEntry(typeof(");
            builder.Append(emission.NotificationTypeDisplayName);
            builder.Append("), global::GFramework.Cqrs.CqrsNotificationInvokerDescriptor.");
            builder.Append(factoryMethod);
            builder.Append('<');
            builder.Append(emission.NotificationTypeDisplayName);
            builder.Append(">(typeof(");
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
        var requests = new Dictionary<string, RequestInvokerRegistrationSpec>(StringComparer.Ordinal);
        var streams = new Dictionary<string, StreamInvokerRegistrationSpec>(StringComparer.Ordinal);
        var notifications = new Dictionary<string, NotificationInvokerRegistrationSpec>(StringComparer.Ordinal);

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

        var emitDirect = environment.SupportsDirectDispatchRuntime &&
                         (requests.Count > 0 || notifications.Count > 0 || streams.Count > 0);
        var builder = new StringBuilder();
        AppendMediatorHeader(builder, environment, emitDirect);
        if (emitDirect)
        {
            AppendMediatorDirectRequestOverloads(builder, requests);
            AppendMediatorDirectNotificationOverloads(builder, notifications);
            AppendMediatorDirectStreamOverloads(builder, streams);
            AppendMediatorInterfaceMethods(builder);
            AppendMediatorDirectHelpers(builder, hasRequests: requests.Count > 0, hasNotifications: notifications.Count > 0);
        }
        else
        {
            AppendMediatorRequestOverloads(builder, requests);
            AppendMediatorNotificationOverloads(builder, notifications);
            AppendMediatorStreamOverloads(builder, streams);
            AppendMediatorInterfaceMethods(builder);
        }

        builder.AppendLine("}");
        return builder.ToString();
    }

    private static void AppendMediatorHeader(StringBuilder builder, GenerationEnvironment environment, bool emitDirect)
    {
        var directField = emitDirect
            ? $"\n    private readonly global::{CqrsContractsNamespace}.ICqrsDirectDispatchRuntime? _direct;"
            : string.Empty;
        var directAssign = emitDirect
            ? $"\n        _direct = runtime as global::{CqrsContractsNamespace}.ICqrsDirectDispatchRuntime;"
            : string.Empty;

        var header = $$"""
            // <auto-generated />
            #nullable enable

            namespace {{environment.MediatorNamespace}};

            /// <summary>Generated, monomorphized CQRS mediator forwarding directly to typed dispatch paths.</summary>
            public sealed class {{environment.MediatorTypeName}} : global::{{CqrsContractsNamespace}}.ICqrsTypedRuntime
            {
                private readonly global::{{CqrsContractsNamespace}}.ICqrsRuntime _runtime;
                private readonly global::{{CqrsContractsNamespace}}.ICqrsTypedRuntime? _typedRuntime;{{directField}}

                /// <summary>Initializes the generated mediator over the configured CQRS runtime.</summary>
                public {{environment.MediatorTypeName}}(global::{{CqrsContractsNamespace}}.ICqrsRuntime runtime)
                {
                    _runtime = runtime ?? throw new global::System.ArgumentNullException(nameof(runtime));
                    _typedRuntime = runtime as global::{{CqrsContractsNamespace}}.ICqrsTypedRuntime;{{directAssign}}
                }
            """;
        builder.AppendLine(header);
    }

    private static void AppendMediatorRequestOverloads(
        StringBuilder builder,
        Dictionary<string, RequestInvokerRegistrationSpec> requests)
    {
        foreach (var pair in requests.OrderBy(static item => item.Key, StringComparer.Ordinal))
        {
            var spec = pair.Value;
            builder.AppendLine();
            builder.AppendLine("    /// <summary>Dispatches this concrete request directly through the typed runtime fast path.</summary>");
            builder.Append("    public global::System.Threading.Tasks.ValueTask<");
            builder.Append(spec.ResponseTypeDisplayName);
            builder.Append("> SendAsync(");
            builder.Append(spec.RequestTypeDisplayName);
            builder.AppendLine(" request, global::System.Threading.CancellationToken cancellationToken = default)");
            builder.AppendLine("    {");
            builder.Append("        return _typedRuntime is not null ? _typedRuntime.SendAsync<");
            builder.Append(spec.RequestTypeDisplayName);
            builder.Append(", ");
            builder.Append(spec.ResponseTypeDisplayName);
            builder.Append(">(request, cancellationToken) : _runtime.SendAsync<");
            builder.Append(spec.ResponseTypeDisplayName);
            builder.AppendLine(">(request, cancellationToken);");
            builder.AppendLine("    }");
        }
    }

    private static void AppendMediatorNotificationOverloads(
        StringBuilder builder,
        Dictionary<string, NotificationInvokerRegistrationSpec> notifications)
    {
        foreach (var pair in notifications.OrderBy(static item => item.Key, StringComparer.Ordinal))
        {
            var notificationType = pair.Key;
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

    private static void AppendMediatorStreamOverloads(
        StringBuilder builder,
        Dictionary<string, StreamInvokerRegistrationSpec> streams)
    {
        foreach (var pair in streams.OrderBy(static item => item.Key, StringComparer.Ordinal))
        {
            var spec = pair.Value;
            builder.AppendLine();
            builder.AppendLine("    /// <summary>Creates a response stream directly through the typed runtime fast path.</summary>");
            builder.Append("    public global::System.Collections.Generic.IAsyncEnumerable<");
            builder.Append(spec.ResponseTypeDisplayName);
            builder.Append("> CreateStream(");
            builder.Append(spec.RequestTypeDisplayName);
            builder.AppendLine(" request, global::System.Threading.CancellationToken cancellationToken = default)");
            builder.AppendLine("    {");
            builder.Append("        return _typedRuntime is not null ? _typedRuntime.CreateStream<");
            builder.Append(spec.RequestTypeDisplayName);
            builder.Append(", ");
            builder.Append(spec.ResponseTypeDisplayName);
            builder.Append(">(request, cancellationToken) : _runtime.CreateStream<");
            builder.Append(spec.ResponseTypeDisplayName);
            builder.AppendLine(">(request, cancellationToken);");
            builder.AppendLine("    }");
        }
    }

    private static void AppendMediatorDirectRequestOverloads(
        StringBuilder builder,
        Dictionary<string, RequestInvokerRegistrationSpec> requests)
    {
        var index = 0;
        foreach (var pair in requests.OrderBy(static item => item.Key, StringComparer.Ordinal))
        {
            AppendSingleDirectRequestOverload(builder, pair.Value, "_req" + index.ToString(global::System.Globalization.CultureInfo.InvariantCulture));
            index++;
        }
    }

    private static void AppendSingleDirectRequestOverload(
        StringBuilder builder,
        RequestInvokerRegistrationSpec spec,
        string fieldName)
    {
        var guards = BuildRequestGuards(spec);
        builder.AppendLine();
        var member = $$"""
                private global::System.Func<{{spec.RequestTypeDisplayName}}, global::System.Threading.CancellationToken, global::System.Threading.Tasks.ValueTask<{{spec.ResponseTypeDisplayName}}>>? {{fieldName}};

                /// <summary>Dispatches this concrete request directly through the cached direct delegate fast path.</summary>
                public global::System.Threading.Tasks.ValueTask<{{spec.ResponseTypeDisplayName}}> SendAsync({{spec.RequestTypeDisplayName}} request, global::System.Threading.CancellationToken cancellationToken = default)
                {
                    var direct = _direct;
                    if (direct is not null && !direct.IsDisposed)
                    {{{guards}}
                        var invoker = {{fieldName}};
                        if (invoker is not null)
                        {
                            try
                            {
                                return invoker(request, cancellationToken);
                            }
                            catch (global::System.OperationCanceledException exception)
                            {
                                return global::System.Threading.Tasks.ValueTask.FromCanceled<{{spec.ResponseTypeDisplayName}}>(ResolveCanceledToken(exception, cancellationToken));
                            }
                            catch (global::System.Exception exception)
                            {
                                return global::System.Threading.Tasks.ValueTask.FromException<{{spec.ResponseTypeDisplayName}}>(exception);
                            }
                        }

                        return SendDirectSlow<{{spec.RequestTypeDisplayName}}, {{spec.ResponseTypeDisplayName}}>(ref {{fieldName}}, direct, _typedRuntime, _runtime, request, cancellationToken);
                    }

                    return _typedRuntime is not null ? _typedRuntime.SendAsync<{{spec.RequestTypeDisplayName}}, {{spec.ResponseTypeDisplayName}}>(request, cancellationToken) : _runtime.SendAsync<{{spec.ResponseTypeDisplayName}}>(request, cancellationToken);
                }
            """;
        builder.AppendLine(member);
    }

    private static string BuildRequestGuards(RequestInvokerRegistrationSpec spec)
    {
        if (spec.IsValueType)
            return string.Empty;

        var nullGuard = $"\n            if (request is null)\n                return global::System.Threading.Tasks.ValueTask.FromException<{spec.ResponseTypeDisplayName}>(new global::System.ArgumentNullException(nameof(request)));";
        var typeGuard = spec.IsSealed
            ? string.Empty
            : $"\n            if (request.GetType() != typeof({spec.RequestTypeDisplayName}))\n                return _runtime.SendAsync<{spec.ResponseTypeDisplayName}>(request, cancellationToken);";
        return nullGuard + typeGuard + "\n";
    }

    private static void AppendMediatorDirectNotificationOverloads(
        StringBuilder builder,
        Dictionary<string, NotificationInvokerRegistrationSpec> notifications)
    {
        var index = 0;
        foreach (var pair in notifications.OrderBy(static item => item.Key, StringComparer.Ordinal))
        {
            AppendSingleDirectNotificationOverload(builder, pair.Value, index);
            index++;
        }
    }

    private static void AppendSingleDirectNotificationOverload(
        StringBuilder builder,
        NotificationInvokerRegistrationSpec spec,
        int index)
    {
        var indexText = index.ToString(global::System.Globalization.CultureInfo.InvariantCulture);
        var singleField = "_singleNotif" + indexText;
        var handlersField = "_notifHandlers" + indexText;
        var modeField = "_notifMode" + indexText;
        var guards = BuildNotificationGuards(spec);

        builder.AppendLine();
        var member = $$"""
                private global::{{CqrsContractsNamespace}}.INotificationHandler<{{spec.NotificationTypeDisplayName}}>? {{singleField}};
                private global::{{CqrsContractsNamespace}}.INotificationHandler<{{spec.NotificationTypeDisplayName}}>[]? {{handlersField}};
                private global::{{CqrsContractsNamespace}}.CqrsDirectNotificationMode {{modeField}};

                /// <summary>Publishes this concrete notification directly through cached handler references when available.</summary>
                public global::System.Threading.Tasks.ValueTask PublishAsync({{spec.NotificationTypeDisplayName}} notification, global::System.Threading.CancellationToken cancellationToken = default)
                {
                    var direct = _direct;
                    if (direct is not null && !direct.IsDisposed)
                    {{{guards}}
                        var single = {{singleField}};
                        if (single is not null)
                        {
                            try
                            {
                                return single.Handle(notification, cancellationToken);
                            }
                            catch (global::System.OperationCanceledException exception)
                            {
                                return global::System.Threading.Tasks.ValueTask.FromCanceled(ResolveCanceledToken(exception, cancellationToken));
                            }
                            catch (global::System.Exception exception)
                            {
                                return global::System.Threading.Tasks.ValueTask.FromException(exception);
                            }
                        }

                        var handlers = global::System.Threading.Volatile.Read(ref {{handlersField}});
                        if (handlers is not null)
                        {
                            return DispatchCachedNotification(notification, handlers, {{modeField}}, cancellationToken);
                        }

                        return PublishDirectSlow(direct, _runtime, notification, ref {{singleField}}, ref {{handlersField}}, ref {{modeField}}, cancellationToken);
                    }

                    return _runtime.PublishAsync<{{spec.NotificationTypeDisplayName}}>(notification, cancellationToken);
                }
            """;
        builder.AppendLine(member);
    }

    private static string BuildNotificationGuards(NotificationInvokerRegistrationSpec spec)
    {
        if (spec.IsValueType)
            return string.Empty;

        var nullGuard = "\n            if (notification is null)\n                return global::System.Threading.Tasks.ValueTask.FromException(new global::System.ArgumentNullException(nameof(notification)));";
        var typeGuard = spec.IsSealed
            ? string.Empty
            : $"\n            if (notification.GetType() != typeof({spec.NotificationTypeDisplayName}))\n                return _runtime.PublishAsync<{spec.NotificationTypeDisplayName}>(notification, cancellationToken);";
        return nullGuard + typeGuard + "\n";
    }

    private static void AppendMediatorDirectStreamOverloads(
        StringBuilder builder,
        Dictionary<string, StreamInvokerRegistrationSpec> streams)
    {
        var index = 0;
        foreach (var pair in streams.OrderBy(static item => item.Key, StringComparer.Ordinal))
        {
            AppendSingleDirectStreamOverload(builder, pair.Value, "_stream" + index.ToString(global::System.Globalization.CultureInfo.InvariantCulture));
            index++;
        }
    }

    private static void AppendSingleDirectStreamOverload(
        StringBuilder builder,
        StreamInvokerRegistrationSpec spec,
        string fieldName)
    {
        var guards = BuildStreamGuards(spec);
        builder.AppendLine();
        var member = $$"""
                private global::System.Func<{{spec.RequestTypeDisplayName}}, global::System.Threading.CancellationToken, global::System.Collections.Generic.IAsyncEnumerable<{{spec.ResponseTypeDisplayName}}>>? {{fieldName}};

                /// <summary>Creates a response stream directly through the cached direct delegate fast path.</summary>
                public global::System.Collections.Generic.IAsyncEnumerable<{{spec.ResponseTypeDisplayName}}> CreateStream({{spec.RequestTypeDisplayName}} request, global::System.Threading.CancellationToken cancellationToken = default)
                {
                    var direct = _direct;
                    if (direct is not null && !direct.IsDisposed)
                    {{{guards}}
                        var invoker = {{fieldName}};
                        if (invoker is not null)
                            return invoker(request, cancellationToken);

                        if (direct.TryGetDirectStreamDelegate<{{spec.RequestTypeDisplayName}}, {{spec.ResponseTypeDisplayName}}>(out invoker) && invoker is not null && !direct.IsDisposed)
                        {
                            global::System.Threading.Volatile.Write(ref {{fieldName}}, invoker);
                            return invoker(request, cancellationToken);
                        }
                    }

                    return _typedRuntime is not null ? _typedRuntime.CreateStream<{{spec.RequestTypeDisplayName}}, {{spec.ResponseTypeDisplayName}}>(request, cancellationToken) : _runtime.CreateStream<{{spec.ResponseTypeDisplayName}}>(request, cancellationToken);
                }
            """;
        builder.AppendLine(member);
    }

    private static string BuildStreamGuards(StreamInvokerRegistrationSpec spec)
    {
        if (spec.IsValueType)
            return string.Empty;

        var nullGuard = "\n            if (request is null)\n                throw new global::System.ArgumentNullException(nameof(request));";
        var typeGuard = spec.IsSealed
            ? string.Empty
            : $"\n            if (request.GetType() != typeof({spec.RequestTypeDisplayName}))\n                return _runtime.CreateStream<{spec.ResponseTypeDisplayName}>(request, cancellationToken);";
        return nullGuard + typeGuard + "\n";
    }

    private static void AppendMediatorDirectHelpers(
        StringBuilder builder,
        bool hasRequests,
        bool hasNotifications)
    {
        if (!hasRequests && !hasNotifications)
            return;

        AppendResolveCanceledTokenHelper(builder);
        if (hasRequests)
            AppendSendDirectSlowHelper(builder);
        if (hasNotifications)
        {
            AppendPublishDirectHelpers(builder);
            AppendTaskWhenAllHelpers(builder);
        }
    }

    private static void AppendResolveCanceledTokenHelper(StringBuilder builder)
    {
        builder.AppendLine();
        builder.AppendLine("""
                private static global::System.Threading.CancellationToken ResolveCanceledToken(global::System.OperationCanceledException exception, global::System.Threading.CancellationToken cancellationToken)
                {
                    return exception.CancellationToken.IsCancellationRequested
                        ? exception.CancellationToken
                        : cancellationToken.IsCancellationRequested
                            ? cancellationToken
                            : new global::System.Threading.CancellationToken(canceled: true);
                }
            """);
    }

    private static void AppendSendDirectSlowHelper(StringBuilder builder)
    {
        builder.AppendLine();
        builder.AppendLine($$"""
                private static global::System.Threading.Tasks.ValueTask<TResponse> SendDirectSlow<TRequest, TResponse>(
                    ref global::System.Func<TRequest, global::System.Threading.CancellationToken, global::System.Threading.Tasks.ValueTask<TResponse>>? cache,
                    global::{{CqrsContractsNamespace}}.ICqrsDirectDispatchRuntime direct,
                    global::{{CqrsContractsNamespace}}.ICqrsTypedRuntime? typedRuntime,
                    global::{{CqrsContractsNamespace}}.ICqrsRuntime runtime,
                    TRequest request,
                    global::System.Threading.CancellationToken cancellationToken)
                    where TRequest : global::{{CqrsContractsNamespace}}.IRequest<TResponse>
                {
                    try
                    {
                        if (direct.TryGetDirectRequestDelegate<TRequest, TResponse>(out var invoker) && invoker is not null && !direct.IsDisposed)
                        {
                            global::System.Threading.Volatile.Write(ref cache, invoker);
                            return invoker(request, cancellationToken);
                        }
                    }
                    catch (global::System.OperationCanceledException exception)
                    {
                        return global::System.Threading.Tasks.ValueTask.FromCanceled<TResponse>(ResolveCanceledToken(exception, cancellationToken));
                    }
                    catch (global::System.Exception exception)
                    {
                        return global::System.Threading.Tasks.ValueTask.FromException<TResponse>(exception);
                    }

                    return typedRuntime is not null ? typedRuntime.SendAsync<TRequest, TResponse>(request, cancellationToken) : runtime.SendAsync<TResponse>(request, cancellationToken);
                }
            """);
    }

    private static void AppendPublishDirectHelpers(StringBuilder builder)
    {
        AppendPublishDirectSlowHelper(builder);
        AppendDispatchCachedNotificationHelper(builder);
        AppendSequentialNotificationHelpers(builder);
    }

    private static void AppendPublishDirectSlowHelper(StringBuilder builder)
    {
        builder.AppendLine();
        builder.AppendLine($$"""
                private static global::System.Threading.Tasks.ValueTask PublishDirectSlow<TNotification>(
                    global::{{CqrsContractsNamespace}}.ICqrsDirectDispatchRuntime direct,
                    global::{{CqrsContractsNamespace}}.ICqrsRuntime runtime,
                    TNotification notification,
                    ref global::{{CqrsContractsNamespace}}.INotificationHandler<TNotification>? singleCache,
                    ref global::{{CqrsContractsNamespace}}.INotificationHandler<TNotification>[]? handlersCache,
                    ref global::{{CqrsContractsNamespace}}.CqrsDirectNotificationMode modeCache,
                    global::System.Threading.CancellationToken cancellationToken)
                    where TNotification : global::{{CqrsContractsNamespace}}.INotification
                {
                    try
                    {
                        if (direct.TryGetDirectNotificationHandlers<TNotification>(out var handlers, out var mode) &&
                            handlers is not null && !direct.IsDisposed &&
                            (mode == global::{{CqrsContractsNamespace}}.CqrsDirectNotificationMode.Sequential ||
                             mode == global::{{CqrsContractsNamespace}}.CqrsDirectNotificationMode.TaskWhenAll))
                        {
                            if (handlers.Length == 0)
                            {
                                modeCache = mode;
                                global::System.Threading.Volatile.Write(ref handlersCache, handlers);
                                return global::System.Threading.Tasks.ValueTask.CompletedTask;
                            }

                            if (handlers.Length == 1)
                            {
                                var single = handlers[0];
                                global::System.Threading.Volatile.Write(ref singleCache, single);
                                return single.Handle(notification, cancellationToken);
                            }

                            modeCache = mode;
                            global::System.Threading.Volatile.Write(ref handlersCache, handlers);
                            return DispatchCachedNotification(notification, handlers, mode, cancellationToken);
                        }
                    }
                    catch (global::System.OperationCanceledException exception)
                    {
                        return global::System.Threading.Tasks.ValueTask.FromCanceled(ResolveCanceledToken(exception, cancellationToken));
                    }
                    catch (global::System.Exception exception)
                    {
                        return global::System.Threading.Tasks.ValueTask.FromException(exception);
                    }

                    return runtime.PublishAsync<TNotification>(notification, cancellationToken);
                }
            """);
    }

    private static void AppendDispatchCachedNotificationHelper(StringBuilder builder)
    {
        builder.AppendLine();
        builder.AppendLine($$"""
                private static global::System.Threading.Tasks.ValueTask DispatchCachedNotification<TNotification>(
                    TNotification notification,
                    global::{{CqrsContractsNamespace}}.INotificationHandler<TNotification>[] handlers,
                    global::{{CqrsContractsNamespace}}.CqrsDirectNotificationMode mode,
                    global::System.Threading.CancellationToken cancellationToken)
                    where TNotification : global::{{CqrsContractsNamespace}}.INotification
                {
                    if (handlers.Length == 0)
                        return global::System.Threading.Tasks.ValueTask.CompletedTask;

                    return mode == global::{{CqrsContractsNamespace}}.CqrsDirectNotificationMode.TaskWhenAll
                        ? DispatchTaskWhenAll(notification, handlers, cancellationToken)
                        : DispatchSequential(notification, handlers, cancellationToken);
                }
            """);
    }

    private static void AppendSequentialNotificationHelpers(StringBuilder builder)
    {
        builder.AppendLine();
        builder.AppendLine($$"""
                private static global::System.Threading.Tasks.ValueTask DispatchSequential<TNotification>(
                    TNotification notification,
                    global::{{CqrsContractsNamespace}}.INotificationHandler<TNotification>[] handlers,
                    global::System.Threading.CancellationToken cancellationToken)
                    where TNotification : global::{{CqrsContractsNamespace}}.INotification
                {
                    try
                    {
                        for (var i = 0; i < handlers.Length; i++)
                        {
                            var task = handlers[i].Handle(notification, cancellationToken);
                            if (!task.IsCompletedSuccessfully)
                                return ContinueSequentialAsync(task, notification, handlers, i + 1, cancellationToken);

                            task.GetAwaiter().GetResult();
                        }

                        return global::System.Threading.Tasks.ValueTask.CompletedTask;
                    }
                    catch (global::System.OperationCanceledException exception)
                    {
                        return global::System.Threading.Tasks.ValueTask.FromCanceled(ResolveCanceledToken(exception, cancellationToken));
                    }
                    catch (global::System.Exception exception)
                    {
                        return global::System.Threading.Tasks.ValueTask.FromException(exception);
                    }
                }

                private static async global::System.Threading.Tasks.ValueTask ContinueSequentialAsync<TNotification>(
                    global::System.Threading.Tasks.ValueTask pendingTask,
                    TNotification notification,
                    global::{{CqrsContractsNamespace}}.INotificationHandler<TNotification>[] handlers,
                    int nextIndex,
                    global::System.Threading.CancellationToken cancellationToken)
                    where TNotification : global::{{CqrsContractsNamespace}}.INotification
                {
                    await pendingTask.ConfigureAwait(false);

                    for (var i = nextIndex; i < handlers.Length; i++)
                    {
                        await handlers[i].Handle(notification, cancellationToken).ConfigureAwait(false);
                    }
                }
            """);
    }

    private static void AppendTaskWhenAllHelpers(StringBuilder builder)
    {
        AppendDispatchTaskWhenAllHelper(builder);
        AppendStartRemainingHandlersHelper(builder);
        AppendAwaitPendingHandlersHelper(builder);
        AppendWhenAllCompletionHelpers(builder);
    }

    private static void AppendDispatchTaskWhenAllHelper(StringBuilder builder)
    {
        builder.AppendLine();
        builder.AppendLine($$"""
                private static global::System.Threading.Tasks.ValueTask DispatchTaskWhenAll<TNotification>(
                    TNotification notification,
                    global::{{CqrsContractsNamespace}}.INotificationHandler<TNotification>[] handlers,
                    global::System.Threading.CancellationToken cancellationToken)
                    where TNotification : global::{{CqrsContractsNamespace}}.INotification
                {
                    global::System.Exception? firstException = null;
                    global::System.Collections.Generic.List<global::System.Exception>? exceptions = null;
                    global::System.OperationCanceledException? firstCancellation = null;

                    for (var i = 0; i < handlers.Length; i++)
                    {
                        global::System.Threading.Tasks.ValueTask task;
                        try
                        {
                            task = handlers[i].Handle(notification, cancellationToken);
                        }
                        catch (global::System.Exception exception)
                        {
                            RecordOutcome(exception, ref firstException, ref exceptions, ref firstCancellation);
                            continue;
                        }

                        if (task.IsCompletedSuccessfully)
                        {
                            task.GetAwaiter().GetResult();
                            continue;
                        }

                        if (task.IsCompleted)
                        {
                            try
                            {
                                task.GetAwaiter().GetResult();
                            }
                            catch (global::System.Exception exception)
                            {
                                RecordOutcome(exception, ref firstException, ref exceptions, ref firstCancellation);
                            }

                            continue;
                        }

                        var pendingTasks = StartRemainingHandlers(notification, handlers, i + 1, ref firstException, ref exceptions, ref firstCancellation, cancellationToken);
                        return AwaitPendingHandlersAsync(task, pendingTasks, exceptions, firstException, firstCancellation);
                    }

                    return CompleteSynchronousWhenAll(firstException, exceptions, firstCancellation);
                }
            """);
    }

    private static void AppendStartRemainingHandlersHelper(StringBuilder builder)
    {
        builder.AppendLine();
        builder.AppendLine($$"""
                private static global::System.Collections.Generic.List<global::System.Threading.Tasks.ValueTask>? StartRemainingHandlers<TNotification>(
                    TNotification notification,
                    global::{{CqrsContractsNamespace}}.INotificationHandler<TNotification>[] handlers,
                    int nextIndex,
                    ref global::System.Exception? firstException,
                    ref global::System.Collections.Generic.List<global::System.Exception>? exceptions,
                    ref global::System.OperationCanceledException? firstCancellation,
                    global::System.Threading.CancellationToken cancellationToken)
                    where TNotification : global::{{CqrsContractsNamespace}}.INotification
                {
                    global::System.Collections.Generic.List<global::System.Threading.Tasks.ValueTask>? pendingTasks = null;

                    for (var i = nextIndex; i < handlers.Length; i++)
                    {
                        global::System.Threading.Tasks.ValueTask task;
                        try
                        {
                            task = handlers[i].Handle(notification, cancellationToken);
                        }
                        catch (global::System.Exception exception)
                        {
                            RecordOutcome(exception, ref firstException, ref exceptions, ref firstCancellation);
                            continue;
                        }

                        if (task.IsCompletedSuccessfully)
                        {
                            task.GetAwaiter().GetResult();
                            continue;
                        }

                        if (task.IsCompleted)
                        {
                            try
                            {
                                task.GetAwaiter().GetResult();
                            }
                            catch (global::System.Exception exception)
                            {
                                RecordOutcome(exception, ref firstException, ref exceptions, ref firstCancellation);
                            }

                            continue;
                        }

                        if (pendingTasks is null)
                            pendingTasks = new global::System.Collections.Generic.List<global::System.Threading.Tasks.ValueTask>();
                        pendingTasks.Add(task);
                    }

                    return pendingTasks;
                }
            """);
    }

    private static void AppendAwaitPendingHandlersHelper(StringBuilder builder)
    {
        builder.AppendLine();
        builder.AppendLine("""
                private static async global::System.Threading.Tasks.ValueTask AwaitPendingHandlersAsync(
                    global::System.Threading.Tasks.ValueTask firstPending,
                    global::System.Collections.Generic.List<global::System.Threading.Tasks.ValueTask>? pendingTasks,
                    global::System.Collections.Generic.List<global::System.Exception>? exceptions,
                    global::System.Exception? firstException,
                    global::System.OperationCanceledException? firstCancellation)
                {
                    try
                    {
                        await firstPending.ConfigureAwait(false);
                    }
                    catch (global::System.Exception exception)
                    {
                        RecordOutcome(exception, ref firstException, ref exceptions, ref firstCancellation);
                    }

                    if (pendingTasks is not null)
                    {
                        for (var i = 0; i < pendingTasks.Count; i++)
                        {
                            try
                            {
                                await pendingTasks[i].ConfigureAwait(false);
                            }
                            catch (global::System.Exception exception)
                            {
                                RecordOutcome(exception, ref firstException, ref exceptions, ref firstCancellation);
                            }
                        }
                    }

                    if (exceptions is not null)
                        throw new global::System.AggregateException(exceptions);

                    if (firstException is not null)
                        global::System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(firstException).Throw();

                    if (firstCancellation is not null)
                        global::System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(firstCancellation).Throw();
                }
            """);
    }

    private static void AppendWhenAllCompletionHelpers(StringBuilder builder)
    {
        builder.AppendLine();
        builder.AppendLine("""
                private static global::System.Threading.Tasks.ValueTask CompleteSynchronousWhenAll(
                    global::System.Exception? firstException,
                    global::System.Collections.Generic.List<global::System.Exception>? exceptions,
                    global::System.OperationCanceledException? firstCancellation)
                {
                    if (exceptions is not null)
                        return global::System.Threading.Tasks.ValueTask.FromException(new global::System.AggregateException(exceptions));

                    if (firstException is not null)
                        return global::System.Threading.Tasks.ValueTask.FromException(firstException);

                    if (firstCancellation is not null)
                        return ThrowCanceledAsync(firstCancellation);

                    return global::System.Threading.Tasks.ValueTask.CompletedTask;
                }

                private static async global::System.Threading.Tasks.ValueTask ThrowCanceledAsync(
                    global::System.OperationCanceledException exception)
                {
                    await global::System.Threading.Tasks.Task.CompletedTask.ConfigureAwait(false);
                    global::System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception).Throw();
                }

                private static void RecordOutcome(
                    global::System.Exception exception,
                    ref global::System.Exception? firstException,
                    ref global::System.Collections.Generic.List<global::System.Exception>? exceptions,
                    ref global::System.OperationCanceledException? firstCancellation)
                {
                    if (exception is global::System.OperationCanceledException canceledException)
                    {
                        if (firstCancellation is null)
                            firstCancellation = canceledException;
                        return;
                    }

                    if (exceptions is not null)
                    {
                        exceptions.Add(exception);
                        return;
                    }

                    if (firstException is null)
                    {
                        firstException = exception;
                        return;
                    }

                    exceptions = new global::System.Collections.Generic.List<global::System.Exception> { firstException, exception };
                    firstException = null;
                }
            """);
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
        Dictionary<string, RequestInvokerRegistrationSpec> requests,
        Dictionary<string, StreamInvokerRegistrationSpec> streams,
        Dictionary<string, NotificationInvokerRegistrationSpec> notifications)
    {
        if (requestSpec is { IsPubliclyAccessible: true } req && !requests.ContainsKey(req.RequestTypeDisplayName))
            requests.Add(req.RequestTypeDisplayName, req);

        if (streamSpec is { IsPubliclyAccessible: true } stream && !streams.ContainsKey(stream.RequestTypeDisplayName))
            streams.Add(stream.RequestTypeDisplayName, stream);

        if (notificationSpec is { IsPubliclyAccessible: true } notification &&
            !notifications.ContainsKey(notification.NotificationTypeDisplayName))
        {
            notifications.Add(notification.NotificationTypeDisplayName, notification);
        }
    }
}
