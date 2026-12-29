// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Cqrs.SourceGenerators.Cqrs;

/// <summary>
///     承载 CQRS 处理器零反射直接注册源码发射逻辑。
/// </summary>
public sealed partial class CqrsHandlerRegistryGenerator
{
    private static void AppendDirectRegistrations(
        StringBuilder builder,
        ImplementationRegistrationSpec registration,
        int assemblyHandlerLifetime)
    {
        var lifetime = registration.ExplicitLifetime ?? assemblyHandlerLifetime;
        foreach (var directRegistration in registration.DirectRegistrations)
        {
            AppendServiceRegistration(
                builder,
                $"typeof({directRegistration.HandlerInterfaceDisplayName})",
                $"typeof({directRegistration.ImplementationTypeDisplayName})",
                lifetime,
                "        ");
            AppendRegistrationLog(
                builder,
                directRegistration.ImplementationLogName,
                directRegistration.HandlerInterfaceLogName,
                "        ");
        }
    }

    /// <summary>
    ///     发射 <c>AddTransient</c> / <c>AddScoped</c> / <c>AddSingleton</c> 调用。
    /// </summary>
    private static void AppendServiceRegistration(
        StringBuilder builder,
        string serviceTypeExpression,
        string implementationTypeExpression,
        int lifetime,
        string indent)
    {
        var methodName = lifetime switch
        {
            1 => "AddScoped",
            2 => "AddSingleton",
            _ => "AddTransient",
        };
        builder.Append(indent);
        builder.Append("global::Microsoft.Extensions.DependencyInjection.ServiceCollectionServiceExtensions.");
        builder.Append(methodName);
        builder.AppendLine("(");
        builder.Append(indent);
        builder.AppendLine("    services,");
        builder.Append(indent);
        builder.Append("    ");
        builder.Append(serviceTypeExpression);
        builder.AppendLine(",");
        builder.Append(indent);
        builder.Append("    ");
        builder.Append(implementationTypeExpression);
        builder.AppendLine(");");
    }

    /// <summary>
    ///     发射与注册语句配套的调试日志。
    /// </summary>
    /// <param name="builder">生成源码构造器。</param>
    /// <param name="implementationLogName">实现类型日志名。</param>
    /// <param name="handlerInterfaceLogName">handler 接口日志名。</param>
    /// <param name="indent">当前生成语句的缩进。</param>
    private static void AppendRegistrationLog(
        StringBuilder builder,
        string implementationLogName,
        string handlerInterfaceLogName,
        string indent)
    {
        builder.Append(indent);
        builder.Append("global::Microsoft.Extensions.Logging.LoggerExtensions.LogDebug(logger, \"Registered CQRS handler ");
        builder.Append(EscapeStringLiteral(implementationLogName));
        builder.Append(" as ");
        builder.Append(EscapeStringLiteral(handlerInterfaceLogName));
        builder.AppendLine(".\");");
    }

    private static string EscapeStringLiteral(string value)
    {
        return value.Replace("\\", "\\\\")
            .Replace("\"", "\\\"")
            .Replace("\n", "\\n")
            .Replace("\r", "\\r");
    }
}
