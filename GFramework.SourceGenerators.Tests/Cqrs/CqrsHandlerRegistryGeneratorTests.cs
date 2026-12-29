// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Reflection;
using GFramework.Cqrs.SourceGenerators.Cqrs;
using GFramework.SourceGenerators.Tests.Core;

namespace GFramework.SourceGenerators.Tests.Cqrs;

/// <summary>
///     验证 CQRS 处理器注册生成器的输出与回退边界。
/// </summary>
[TestFixture]
public partial class CqrsHandlerRegistryGeneratorTests
{
    private const string HiddenNestedHandlerSelfRegistrationSource = """
                                                                    using System;

                                                                    namespace Microsoft.Extensions.DependencyInjection
                                                                    {
                                                                        public interface IServiceCollection { }

                                                                        public static class ServiceCollectionServiceExtensions
                                                                        {
                                                                            public static void AddTransient(IServiceCollection services, Type serviceType, Type implementationType) { }
                                                                        }
                                                                    }

                                                                    namespace Microsoft.Extensions.Logging
                                                                    {
                                                                        public interface ILogger { }
                                                                        public static class LoggerExtensions
                                                                        {
                                                                            public static void LogDebug(ILogger logger, string message, params object[] args) { }
                                                                        }
                                                                    }

                                                                    namespace GFramework.Cqrs.Abstractions.Cqrs
                                                                    {
                                                                        public interface IRequest<TResponse> { }
                                                                        public interface INotification { }
                                                                        public interface IStreamRequest<TResponse> { }

                                                                        public interface IRequestHandler<in TRequest, TResponse> where TRequest : IRequest<TResponse> { }
                                                                        public interface INotificationHandler<in TNotification> where TNotification : INotification { }
                                                                        public interface IStreamRequestHandler<in TRequest, out TResponse> where TRequest : IStreamRequest<TResponse> { }
                                                                    }

                                                                    namespace GFramework.Cqrs
                                                                    {
                                                                        public interface ICqrsHandlerRegistry
                                                                        {
                                                                            void Register(Microsoft.Extensions.DependencyInjection.IServiceCollection services, Microsoft.Extensions.Logging.ILogger logger);
                                                                        }

                                                                        [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
                                                                        public sealed class CqrsHandlerRegistryAttribute : Attribute
                                                                        {
                                                                            public CqrsHandlerRegistryAttribute(Type registryType) { }
                                                                        }

                                                                        [AttributeUsage(AttributeTargets.Assembly)]
                                                                        public sealed class CqrsReflectionFallbackAttribute : Attribute
                                                                        {
                                                                            public CqrsReflectionFallbackAttribute(params string[] fallbackHandlerTypeNames) { }
                                                                        }
                                                                    }

                                                                    namespace TestApp
                                                                    {
                                                                        using GFramework.Cqrs.Abstractions.Cqrs;

                                                                        public sealed record VisibleRequest() : IRequest<string>;

                                                                        public sealed class Container
                                                                        {
                                                                            private sealed record HiddenRequest() : IRequest<string>;

                                                                            private sealed class HiddenHandler : IRequestHandler<HiddenRequest, string> { }
                                                                        }

                                                                        public sealed class VisibleHandler : IRequestHandler<VisibleRequest, string> { }
                                                                    }
                                                                    """;

    private const string HiddenImplementationDirectInterfaceRegistrationSource = """
                                                                              using System;

                                                                              namespace Microsoft.Extensions.DependencyInjection
                                                                              {
                                                                                  public interface IServiceCollection { }

                                                                                  public static class ServiceCollectionServiceExtensions
                                                                                  {
                                                                                      public static void AddTransient(IServiceCollection services, Type serviceType, Type implementationType) { }
                                                                                  }
                                                                              }

                                                                              namespace Microsoft.Extensions.Logging
                                                                              {
                                                                                  public interface ILogger { }
                                                                                  public static class LoggerExtensions
                                                                                  {
                                                                                      public static void LogDebug(ILogger logger, string message, params object[] args) { }
                                                                                  }
                                                                              }

                                                                              namespace GFramework.Cqrs.Abstractions.Cqrs
                                                                              {
                                                                                  public interface IRequest<TResponse> { }
                                                                                  public interface INotification { }
                                                                                  public interface IStreamRequest<TResponse> { }

                                                                                  public interface IRequestHandler<in TRequest, TResponse> where TRequest : IRequest<TResponse> { }
                                                                                  public interface INotificationHandler<in TNotification> where TNotification : INotification { }
                                                                                  public interface IStreamRequestHandler<in TRequest, out TResponse> where TRequest : IStreamRequest<TResponse> { }
                                                                              }

                                                                              namespace GFramework.Cqrs
                                                                              {
                                                                                  public interface ICqrsHandlerRegistry
                                                                                  {
                                                                                      void Register(Microsoft.Extensions.DependencyInjection.IServiceCollection services, Microsoft.Extensions.Logging.ILogger logger);
                                                                                  }

                                                                                  [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
                                                                                  public sealed class CqrsHandlerRegistryAttribute : Attribute
                                                                                  {
                                                                                      public CqrsHandlerRegistryAttribute(Type registryType) { }
                                                                                  }
                                                                              }

                                                                              namespace TestApp
                                                                              {
                                                                                  using GFramework.Cqrs.Abstractions.Cqrs;

                                                                                  public sealed record VisibleRequest() : IRequest<string>;

                                                                                  public sealed class Container
                                                                                  {
                                                                                      private sealed class HiddenHandler : IRequestHandler<VisibleRequest, string> { }
                                                                                  }
                                                                              }
                                                                              """;

    private const string HiddenArrayResponseFallbackSource = """
                                                            using System;

                                                            namespace Microsoft.Extensions.DependencyInjection
                                                            {
                                                                public interface IServiceCollection { }

                                                                public static class ServiceCollectionServiceExtensions
                                                                {
                                                                    public static void AddTransient(IServiceCollection services, Type serviceType, Type implementationType) { }
                                                                }
                                                            }

                                                            namespace Microsoft.Extensions.Logging
                                                            {
                                                                public interface ILogger { }
                                                                public static class LoggerExtensions
                                                                {
                                                                    public static void LogDebug(ILogger logger, string message, params object[] args) { }
                                                                }
                                                            }

                                                            namespace GFramework.Cqrs.Abstractions.Cqrs
                                                            {
                                                                public interface IRequest<TResponse> { }
                                                                public interface INotification { }
                                                                public interface IStreamRequest<TResponse> { }

                                                                public interface IRequestHandler<in TRequest, TResponse> where TRequest : IRequest<TResponse> { }
                                                                public interface INotificationHandler<in TNotification> where TNotification : INotification { }
                                                                public interface IStreamRequestHandler<in TRequest, out TResponse> where TRequest : IStreamRequest<TResponse> { }
                                                            }

                                                            namespace GFramework.Cqrs
                                                            {
                                                                public interface ICqrsHandlerRegistry
                                                                {
                                                                    void Register(Microsoft.Extensions.DependencyInjection.IServiceCollection services, Microsoft.Extensions.Logging.ILogger logger);
                                                                }

                                                                [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
                                                                public sealed class CqrsHandlerRegistryAttribute : Attribute
                                                                {
                                                                    public CqrsHandlerRegistryAttribute(Type registryType) { }
                                                                }
                                                            }

                                                            namespace TestApp
                                                            {
                                                                using GFramework.Cqrs.Abstractions.Cqrs;

                                                                public sealed class Container
                                                                {
                                                                    private sealed record HiddenResponse();

                                                                    private sealed record HiddenRequest() : IRequest<HiddenResponse[]>;

                                                                    private sealed class HiddenHandler : IRequestHandler<HiddenRequest, HiddenResponse[]> { }
                                                                }
                                                            }
                                                            """;

    private const string HiddenMultiDimensionalArrayResponseSource = """
                                                                      using System;

                                                                      namespace Microsoft.Extensions.DependencyInjection
                                                                      {
                                                                          public interface IServiceCollection { }

                                                                          public static class ServiceCollectionServiceExtensions
                                                                          {
                                                                              public static void AddTransient(IServiceCollection services, Type serviceType, Type implementationType) { }
                                                                          }
                                                                      }

                                                                      namespace Microsoft.Extensions.Logging
                                                                      {
                                                                          public interface ILogger { }
                                                                          public static class LoggerExtensions
                                                                          {
                                                                              public static void LogDebug(ILogger logger, string message, params object[] args) { }
                                                                          }
                                                                      }

                                                                      namespace GFramework.Cqrs.Abstractions.Cqrs
                                                                      {
                                                                          public interface IRequest<TResponse> { }
                                                                          public interface INotification { }
                                                                          public interface IStreamRequest<TResponse> { }

                                                                          public interface IRequestHandler<in TRequest, TResponse> where TRequest : IRequest<TResponse> { }
                                                                          public interface INotificationHandler<in TNotification> where TNotification : INotification { }
                                                                          public interface IStreamRequestHandler<in TRequest, out TResponse> where TRequest : IStreamRequest<TResponse> { }
                                                                      }

                                                                      namespace GFramework.Cqrs
                                                                      {
                                                                          public interface ICqrsHandlerRegistry
                                                                          {
                                                                              void Register(Microsoft.Extensions.DependencyInjection.IServiceCollection services, Microsoft.Extensions.Logging.ILogger logger);
                                                                          }

                                                                          [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
                                                                          public sealed class CqrsHandlerRegistryAttribute : Attribute
                                                                          {
                                                                              public CqrsHandlerRegistryAttribute(Type registryType) { }
                                                                          }
                                                                      }

                                                                      namespace TestApp
                                                                      {
                                                                          using GFramework.Cqrs.Abstractions.Cqrs;

                                                                          public sealed class Container
                                                                          {
                                                                              private sealed record HiddenResponse();

                                                                              private sealed record HiddenRequest() : IRequest<HiddenResponse[,]>;

                                                                              private sealed class HiddenHandler : IRequestHandler<HiddenRequest, HiddenResponse[,]> { }
                                                                          }
                                                                      }
                                                                      """;

    private const string HiddenJaggedArrayResponseSource = """
                                                             using System;

                                                             namespace Microsoft.Extensions.DependencyInjection
                                                             {
                                                                 public interface IServiceCollection { }

                                                                 public static class ServiceCollectionServiceExtensions
                                                                 {
                                                                     public static void AddTransient(IServiceCollection services, Type serviceType, Type implementationType) { }
                                                                 }
                                                             }

                                                             namespace Microsoft.Extensions.Logging
                                                             {
                                                                 public interface ILogger { }
                                                                 public static class LoggerExtensions
                                                                 {
                                                                     public static void LogDebug(ILogger logger, string message, params object[] args) { }
                                                                 }
                                                             }

                                                             namespace GFramework.Cqrs.Abstractions.Cqrs
                                                             {
                                                                 public interface IRequest<TResponse> { }
                                                                 public interface INotification { }
                                                                 public interface IStreamRequest<TResponse> { }

                                                                 public interface IRequestHandler<in TRequest, TResponse> where TRequest : IRequest<TResponse> { }
                                                                 public interface INotificationHandler<in TNotification> where TNotification : INotification { }
                                                                 public interface IStreamRequestHandler<in TRequest, out TResponse> where TRequest : IStreamRequest<TResponse> { }
                                                             }

                                                             namespace GFramework.Cqrs
                                                             {
                                                                 public interface ICqrsHandlerRegistry
                                                                 {
                                                                     void Register(Microsoft.Extensions.DependencyInjection.IServiceCollection services, Microsoft.Extensions.Logging.ILogger logger);
                                                                 }

                                                                 [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
                                                                 public sealed class CqrsHandlerRegistryAttribute : Attribute
                                                                 {
                                                                     public CqrsHandlerRegistryAttribute(Type registryType) { }
                                                                 }
                                                             }

                                                             namespace TestApp
                                                             {
                                                                 using GFramework.Cqrs.Abstractions.Cqrs;

                                                                 public sealed class Container
                                                                 {
                                                                     private sealed record HiddenResponse();

                                                                     private sealed record HiddenRequest() : IRequest<HiddenResponse[][]>;

                                                                     private sealed class HiddenHandler : IRequestHandler<HiddenRequest, HiddenResponse[][]> { }
                                                                 }
                                                             }
                                                             """;

    private const string HiddenGenericEnvelopeResponseSource = """
                                                               using System;

                                                               namespace Microsoft.Extensions.DependencyInjection
                                                               {
                                                                   public interface IServiceCollection { }

                                                                   public static class ServiceCollectionServiceExtensions
                                                                   {
                                                                       public static void AddTransient(IServiceCollection services, Type serviceType, Type implementationType) { }
                                                                   }
                                                               }

                                                               namespace Microsoft.Extensions.Logging
                                                               {
                                                                   public interface ILogger { }
                                                                   public static class LoggerExtensions
                                                                   {
                                                                       public static void LogDebug(ILogger logger, string message, params object[] args) { }
                                                                   }
                                                               }

                                                               namespace GFramework.Cqrs.Abstractions.Cqrs
                                                               {
                                                                   public interface IRequest<TResponse> { }
                                                                   public interface INotification { }
                                                                   public interface IStreamRequest<TResponse> { }

                                                                   public interface IRequestHandler<in TRequest, TResponse> where TRequest : IRequest<TResponse> { }
                                                                   public interface INotificationHandler<in TNotification> where TNotification : INotification { }
                                                                   public interface IStreamRequestHandler<in TRequest, out TResponse> where TRequest : IStreamRequest<TResponse> { }
                                                               }

                                                               namespace GFramework.Cqrs
                                                               {
                                                                   public interface ICqrsHandlerRegistry
                                                                   {
                                                                       void Register(Microsoft.Extensions.DependencyInjection.IServiceCollection services, Microsoft.Extensions.Logging.ILogger logger);
                                                                   }

                                                                   [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
                                                                   public sealed class CqrsHandlerRegistryAttribute : Attribute
                                                                   {
                                                                       public CqrsHandlerRegistryAttribute(Type registryType) { }
                                                                   }
                                                               }

                                                               namespace TestApp
                                                               {
                                                                   using GFramework.Cqrs.Abstractions.Cqrs;

                                                                   public sealed class Container
                                                                   {
                                                                       private sealed class HiddenEnvelope<T> { }

                                                                       private sealed record HiddenRequest() : IRequest<HiddenEnvelope<string>>;

                                                                       private sealed class HiddenHandler : IRequestHandler<HiddenRequest, HiddenEnvelope<string>> { }
                                                                   }
                                                               }
                                                               """;

    private const string AssemblyLevelCqrsHandlerRegistrySource = """
                                                                  using System;
                                                                  using System.Collections.Generic;

                                                                  namespace Microsoft.Extensions.DependencyInjection
                                                                  {
                                                                      public interface IServiceCollection { }

                                                                      public static class ServiceCollectionServiceExtensions
                                                                      {
                                                                          public static void AddTransient(IServiceCollection services, Type serviceType, Type implementationType) { }
                                                                      }
                                                                  }

                                                                  namespace Microsoft.Extensions.Logging
                                                                  {
                                                                      public interface ILogger { }
                                                                      public static class LoggerExtensions
                                                                      {
                                                                          public static void LogDebug(ILogger logger, string message, params object[] args) { }
                                                                      }
                                                                  }

                                                                  namespace GFramework.Cqrs.Abstractions.Cqrs
                                                                  {
                                                                      public interface IRequest<TResponse> { }
                                                                      public interface INotification { }
                                                                      public interface IStreamRequest<TResponse> { }

                                                                      public interface IRequestHandler<in TRequest, TResponse> where TRequest : IRequest<TResponse> { }
                                                                      public interface INotificationHandler<in TNotification> where TNotification : INotification { }
                                                                      public interface IStreamRequestHandler<in TRequest, out TResponse> where TRequest : IStreamRequest<TResponse> { }
                                                                  }

                                                                  namespace GFramework.Cqrs
                                                                  {
                                                                      public interface ICqrsHandlerRegistry
                                                                      {
                                                                          void Register(Microsoft.Extensions.DependencyInjection.IServiceCollection services, Microsoft.Extensions.Logging.ILogger logger);
                                                                      }

                                                                      [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
                                                                      public sealed class CqrsHandlerRegistryAttribute : Attribute
                                                                      {
                                                                          public CqrsHandlerRegistryAttribute(Type registryType) { }
                                                                      }

                                                                      [AttributeUsage(AttributeTargets.Assembly)]
                                                                      public sealed class CqrsReflectionFallbackAttribute : Attribute
                                                                      {
                                                                          public CqrsReflectionFallbackAttribute(params string[] fallbackHandlerTypeNames) { }
                                                                      }
                                                                  }

                                                                  namespace TestApp
                                                                  {
                                                                      using GFramework.Cqrs.Abstractions.Cqrs;

                                                                      public sealed record PingQuery() : IRequest<string>;
                                                                      public sealed record DomainEvent() : INotification;
                                                                      public sealed record NumberStream() : IStreamRequest<int>;

                                                                      public sealed class ZetaNotificationHandler : INotificationHandler<DomainEvent> { }
                                                                      public sealed class AlphaQueryHandler : IRequestHandler<PingQuery, string> { }
                                                                      public sealed class StreamHandler : IStreamRequestHandler<NumberStream, int> { }
                                                                  }
                                                                  """;

    private const string AssemblyLevelCqrsHandlerRegistryExpected = """
                                                                    // <auto-generated />
                                                                    #nullable enable

                                                                    [assembly: global::GFramework.Cqrs.CqrsHandlerRegistryAttribute(typeof(global::GFramework.Generated.Cqrs.__GFrameworkGeneratedCqrsHandlerRegistry))]

                                                                    namespace GFramework.Generated.Cqrs;

                                                                    internal sealed class __GFrameworkGeneratedCqrsHandlerRegistry : global::GFramework.Cqrs.ICqrsHandlerRegistry
                                                                    {
                                                                        public void Register(global::Microsoft.Extensions.DependencyInjection.IServiceCollection services, global::Microsoft.Extensions.Logging.ILogger logger)
                                                                        {
                                                                            if (services is null)
                                                                                throw new global::System.ArgumentNullException(nameof(services));
                                                                            if (logger is null)
                                                                                throw new global::System.ArgumentNullException(nameof(logger));

                                                                            global::Microsoft.Extensions.DependencyInjection.ServiceCollectionServiceExtensions.AddTransient(
                                                                                services,
                                                                                typeof(global::GFramework.Cqrs.Abstractions.Cqrs.IRequestHandler<global::TestApp.PingQuery, string>),
                                                                                typeof(global::TestApp.AlphaQueryHandler));
                                                                            global::Microsoft.Extensions.Logging.LoggerExtensions.LogDebug(logger, "Registered CQRS handler TestApp.AlphaQueryHandler as GFramework.Cqrs.Abstractions.Cqrs.IRequestHandler<TestApp.PingQuery, string>.");
                                                                            global::Microsoft.Extensions.DependencyInjection.ServiceCollectionServiceExtensions.AddTransient(
                                                                                services,
                                                                                typeof(global::GFramework.Cqrs.Abstractions.Cqrs.IStreamRequestHandler<global::TestApp.NumberStream, int>),
                                                                                typeof(global::TestApp.StreamHandler));
                                                                            global::Microsoft.Extensions.Logging.LoggerExtensions.LogDebug(logger, "Registered CQRS handler TestApp.StreamHandler as GFramework.Cqrs.Abstractions.Cqrs.IStreamRequestHandler<TestApp.NumberStream, int>.");
                                                                            global::Microsoft.Extensions.DependencyInjection.ServiceCollectionServiceExtensions.AddTransient(
                                                                                services,
                                                                                typeof(global::GFramework.Cqrs.Abstractions.Cqrs.INotificationHandler<global::TestApp.DomainEvent>),
                                                                                typeof(global::TestApp.ZetaNotificationHandler));
                                                                            global::Microsoft.Extensions.Logging.LoggerExtensions.LogDebug(logger, "Registered CQRS handler TestApp.ZetaNotificationHandler as GFramework.Cqrs.Abstractions.Cqrs.INotificationHandler<TestApp.DomainEvent>.");
                                                                        }
                                                                    }

                                                                    /// <summary>Creates this consumer assembly's generated registration without assembly scanning.</summary>
                                                                    internal static class CqrsRegistration
                                                                    {
                                                                        /// <summary>Returns the complete AOT-safe generated handler registry.</summary>
                                                                        public static global::GFramework.Cqrs.ICqrsHandlerRegistry CreateRegistry() =>
                                                                            new __GFrameworkGeneratedCqrsHandlerRegistry();
                                                                    }

                                                                    """;

    // Keep large source fixtures at class scope so MA0051 reduction stays behavior-neutral for generator tests.
    private const string HiddenPointerResponseCompilationErrorSource = """
                                                                       using System;

                                                                       namespace Microsoft.Extensions.DependencyInjection
                                                                       {
                                                                           public interface IServiceCollection { }

                                                                           public static class ServiceCollectionServiceExtensions
                                                                           {
                                                                               public static void AddTransient(IServiceCollection services, Type serviceType, Type implementationType) { }
                                                                           }
                                                                       }

                                                                       namespace Microsoft.Extensions.Logging
                                                                       {
                                                                           public interface ILogger { }
                                                                           public static class LoggerExtensions
                                                                           {
                                                                               public static void LogDebug(ILogger logger, string message, params object[] args) { }
                                                                           }
                                                                       }

                                                                       namespace GFramework.Cqrs.Abstractions.Cqrs
                                                                       {
                                                                           public interface IRequest<TResponse> { }
                                                                           public interface INotification { }
                                                                           public interface IStreamRequest<TResponse> { }

                                                                           public interface IRequestHandler<in TRequest, TResponse> where TRequest : IRequest<TResponse> { }
                                                                           public interface INotificationHandler<in TNotification> where TNotification : INotification { }
                                                                           public interface IStreamRequestHandler<in TRequest, out TResponse> where TRequest : IStreamRequest<TResponse> { }
                                                                       }

                                                                       namespace GFramework.Cqrs
                                                                       {
                                                                           public interface ICqrsHandlerRegistry
                                                                           {
                                                                               void Register(Microsoft.Extensions.DependencyInjection.IServiceCollection services, Microsoft.Extensions.Logging.ILogger logger);
                                                                           }

                                                                           [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
                                                                           public sealed class CqrsHandlerRegistryAttribute : Attribute
                                                                           {
                                                                               public CqrsHandlerRegistryAttribute(Type registryType) { }
                                                                           }
                                                                       }

                                                                       namespace TestApp
                                                                       {
                                                                           using GFramework.Cqrs.Abstractions.Cqrs;

                                                                           public sealed class Container
                                                                           {
                                                                               private unsafe struct HiddenResponse
                                                                               {
                                                                               }

                                                                               private unsafe sealed record HiddenRequest() : IRequest<HiddenResponse*>;

                                                                               public unsafe sealed class HiddenHandler : IRequestHandler<HiddenRequest, HiddenResponse*>
                                                                               {
                                                                               }
                                                                           }
                                                                       }
                                                                       """;

    private const string MixedDirectAndPreciseRegistrationsSource = """
                                                                     using System;

                                                                     namespace Microsoft.Extensions.DependencyInjection
                                                                     {
                                                                         public interface IServiceCollection { }

                                                                         public static class ServiceCollectionServiceExtensions
                                                                         {
                                                                             public static void AddTransient(IServiceCollection services, Type serviceType, Type implementationType) { }
                                                                         }
                                                                     }

                                                                     namespace Microsoft.Extensions.Logging
                                                                     {
                                                                         public interface ILogger { }
                                                                         public static class LoggerExtensions
                                                                         {
                                                                             public static void LogDebug(ILogger logger, string message, params object[] args) { }
                                                                         }
                                                                     }

                                                                     namespace GFramework.Cqrs.Abstractions.Cqrs
                                                                     {
                                                                         public interface IRequest<TResponse> { }
                                                                         public interface INotification { }
                                                                         public interface IStreamRequest<TResponse> { }

                                                                         public interface IRequestHandler<in TRequest, TResponse> where TRequest : IRequest<TResponse> { }
                                                                         public interface INotificationHandler<in TNotification> where TNotification : INotification { }
                                                                         public interface IStreamRequestHandler<in TRequest, out TResponse> where TRequest : IStreamRequest<TResponse> { }
                                                                     }

                                                                     namespace GFramework.Cqrs
                                                                     {
                                                                         public interface ICqrsHandlerRegistry
                                                                         {
                                                                             void Register(Microsoft.Extensions.DependencyInjection.IServiceCollection services, Microsoft.Extensions.Logging.ILogger logger);
                                                                         }

                                                                         [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
                                                                         public sealed class CqrsHandlerRegistryAttribute : Attribute
                                                                         {
                                                                             public CqrsHandlerRegistryAttribute(Type registryType) { }
                                                                         }
                                                                     }

                                                                     namespace TestApp
                                                                     {
                                                                         using GFramework.Cqrs.Abstractions.Cqrs;

                                                                         public sealed record VisibleRequest() : IRequest<string>;

                                                                         public sealed class Container
                                                                         {
                                                                             private sealed record HiddenResponse();

                                                                             private sealed record HiddenRequest() : IRequest<HiddenResponse[]>;

                                                                             public sealed class MixedHandler :
                                                                                 IRequestHandler<HiddenRequest, HiddenResponse[]>,
                                                                                 IRequestHandler<VisibleRequest, string>
                                                                             {
                                                                             }
                                                                         }
                                                                     }
                                                                     """;

    private const string MixedReflectedImplementationAndPreciseRegistrationsSource = """
                                                                                     using System;

                                                                                     namespace Microsoft.Extensions.DependencyInjection
                                                                                     {
                                                                                         public interface IServiceCollection { }

                                                                                         public static class ServiceCollectionServiceExtensions
                                                                                         {
                                                                                             public static void AddTransient(IServiceCollection services, Type serviceType, Type implementationType) { }
                                                                                         }
                                                                                     }

                                                                                     namespace Microsoft.Extensions.Logging
                                                                                     {
                                                                                         public interface ILogger { }
                                                                                         public static class LoggerExtensions
                                                                                         {
                                                                                             public static void LogDebug(ILogger logger, string message, params object[] args) { }
                                                                                         }
                                                                                     }

                                                                                     namespace GFramework.Cqrs.Abstractions.Cqrs
                                                                                     {
                                                                                         public interface IRequest<TResponse> { }
                                                                                         public interface INotification { }
                                                                                         public interface IStreamRequest<TResponse> { }

                                                                                         public interface IRequestHandler<in TRequest, TResponse> where TRequest : IRequest<TResponse> { }
                                                                                         public interface INotificationHandler<in TNotification> where TNotification : INotification { }
                                                                                         public interface IStreamRequestHandler<in TRequest, out TResponse> where TRequest : IStreamRequest<TResponse> { }
                                                                                     }

                                                                                     namespace GFramework.Cqrs
                                                                                     {
                                                                                         public interface ICqrsHandlerRegistry
                                                                                         {
                                                                                             void Register(Microsoft.Extensions.DependencyInjection.IServiceCollection services, Microsoft.Extensions.Logging.ILogger logger);
                                                                                         }

                                                                                         [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
                                                                                         public sealed class CqrsHandlerRegistryAttribute : Attribute
                                                                                         {
                                                                                             public CqrsHandlerRegistryAttribute(Type registryType) { }
                                                                                         }
                                                                                     }

                                                                                     namespace TestApp
                                                                                     {
                                                                                         using GFramework.Cqrs.Abstractions.Cqrs;

                                                                                         public sealed record VisibleRequest() : IRequest<string>;

                                                                                         public sealed class Container
                                                                                         {
                                                                                             private sealed record HiddenResponse();

                                                                                             private sealed record HiddenRequest() : IRequest<HiddenResponse[]>;

                                                                                             private sealed class HiddenMixedHandler :
                                                                                                 IRequestHandler<HiddenRequest, HiddenResponse[]>,
                                                                                                 IRequestHandler<VisibleRequest, string>
                                                                                             {
                                                                                             }
                                                                                         }
                                                                                     }
                                                                                     """;

    private const string ExternalProtectedTypeContractsSource = """
                                                                 namespace GFramework.Cqrs.Abstractions.Cqrs
                                                                 {
                                                                     public interface IRequest<TResponse> { }
                                                                     public interface INotification { }
                                                                     public interface IStreamRequest<TResponse> { }

                                                                     public interface IRequestHandler<in TRequest, TResponse> where TRequest : IRequest<TResponse> { }
                                                                     public interface INotificationHandler<in TNotification> where TNotification : INotification { }
                                                                     public interface IStreamRequestHandler<in TRequest, out TResponse> where TRequest : IStreamRequest<TResponse> { }
                                                                 }
                                                                 """;

    private const string ExternalProtectedTypeDependencySource = """
                                                                  using GFramework.Cqrs.Abstractions.Cqrs;

                                                                  namespace Dep;

                                                                  public sealed record VisibleRequest() : IRequest<string>;

                                                                  public abstract class VisibilityScope
                                                                  {
                                                                      protected internal sealed record ProtectedResponse();

                                                                      protected internal sealed record ProtectedRequest() : IRequest<ProtectedResponse[]>;
                                                                  }

                                                                  public abstract class HandlerBase :
                                                                      VisibilityScope,
                                                                      IRequestHandler<VisibleRequest, string>,
                                                                      IRequestHandler<VisibilityScope.ProtectedRequest, VisibilityScope.ProtectedResponse[]>
                                                                  {
                                                                  }
                                                                  """;

    private const string ExternalProtectedTypeLookupSource = """
                                                              using System;
                                                              using Dep;

                                                              namespace Microsoft.Extensions.DependencyInjection
                                                              {
                                                                  public interface IServiceCollection { }

                                                                  public static class ServiceCollectionServiceExtensions
                                                                  {
                                                                      public static void AddTransient(IServiceCollection services, Type serviceType, Type implementationType) { }
                                                                  }
                                                              }

                                                              namespace Microsoft.Extensions.Logging
                                                              {
                                                                  public interface ILogger { }
                                                                  public static class LoggerExtensions
                                                                  {
                                                                      public static void LogDebug(ILogger logger, string message, params object[] args) { }
                                                                  }
                                                              }

                                                              namespace GFramework.Cqrs
                                                              {
                                                                  public interface ICqrsHandlerRegistry
                                                                  {
                                                                      void Register(Microsoft.Extensions.DependencyInjection.IServiceCollection services, Microsoft.Extensions.Logging.ILogger logger);
                                                                  }

                                                                  [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
                                                                  public sealed class CqrsHandlerRegistryAttribute : Attribute
                                                                  {
                                                                      public CqrsHandlerRegistryAttribute(Type registryType) { }
                                                                  }
                                                              }

                                                              namespace TestApp
                                                              {
                                                                  public sealed class DerivedHandler : HandlerBase
                                                                  {
                                                                  }
                                                              }
                                                              """;

    private const string ExternalProtectedMultiDimensionalTypeDependencySource = """
                                                                                  using GFramework.Cqrs.Abstractions.Cqrs;

                                                                                  namespace Dep;

                                                                                  public abstract class VisibilityScope
                                                                                  {
                                                                                      protected internal sealed record ProtectedResponse();

                                                                                      protected internal sealed record ProtectedRequest() : IRequest<ProtectedResponse[,]>;
                                                                                  }

                                                                                  public abstract class HandlerBase :
                                                                                      IRequestHandler<VisibilityScope.ProtectedRequest, VisibilityScope.ProtectedResponse[,]>
                                                                                  {
                                                                                  }
                                                                                  """;

    private const string ExternalProtectedGenericDefinitionDependencySource = """
                                                                              using GFramework.Cqrs.Abstractions.Cqrs;

                                                                              namespace Dep;

                                                                              public abstract class VisibilityScope
                                                                              {
                                                                                  protected internal sealed class ProtectedEnvelope<T>
                                                                                  {
                                                                                  }

                                                                                  protected internal sealed record ProtectedRequest() : IRequest<ProtectedEnvelope<string>>;
                                                                              }

                                                                              public abstract class HandlerBase :
                                                                                  IRequestHandler<VisibilityScope.ProtectedRequest, VisibilityScope.ProtectedEnvelope<string>>
                                                                              {
                                                                              }
                                                                              """;

    private const string LegacyFallbackMarkerHiddenHandlerSource = """
                                                                    using System;

                                                                    namespace Microsoft.Extensions.DependencyInjection
                                                                    {
                                                                        public interface IServiceCollection { }

                                                                        public static class ServiceCollectionServiceExtensions
                                                                        {
                                                                            public static void AddTransient(IServiceCollection services, Type serviceType, Type implementationType) { }
                                                                        }
                                                                    }

                                                                    namespace Microsoft.Extensions.Logging
                                                                    {
                                                                        public interface ILogger { }
                                                                        public static class LoggerExtensions
                                                                        {
                                                                            public static void LogDebug(ILogger logger, string message, params object[] args) { }
                                                                        }
                                                                    }

                                                                    namespace GFramework.Cqrs.Abstractions.Cqrs
                                                                    {
                                                                        public interface IRequest<TResponse> { }
                                                                        public interface INotification { }
                                                                        public interface IStreamRequest<TResponse> { }

                                                                        public interface IRequestHandler<in TRequest, TResponse> where TRequest : IRequest<TResponse> { }
                                                                        public interface INotificationHandler<in TNotification> where TNotification : INotification { }
                                                                        public interface IStreamRequestHandler<in TRequest, out TResponse> where TRequest : IStreamRequest<TResponse> { }
                                                                    }

                                                                    namespace GFramework.Cqrs
                                                                    {
                                                                        public interface ICqrsHandlerRegistry
                                                                        {
                                                                            void Register(Microsoft.Extensions.DependencyInjection.IServiceCollection services, Microsoft.Extensions.Logging.ILogger logger);
                                                                        }

                                                                        [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
                                                                        public sealed class CqrsHandlerRegistryAttribute : Attribute
                                                                        {
                                                                            public CqrsHandlerRegistryAttribute(Type registryType) { }
                                                                        }

                                                                        [AttributeUsage(AttributeTargets.Assembly)]
                                                                        public sealed class CqrsReflectionFallbackAttribute : Attribute
                                                                        {
                                                                            public CqrsReflectionFallbackAttribute() { }
                                                                        }
                                                                    }

                                                                    namespace TestApp
                                                                    {
                                                                        using GFramework.Cqrs.Abstractions.Cqrs;

                                                                        public sealed record VisibleRequest() : IRequest<string>;

                                                                        public sealed class Container
                                                                        {
                                                                            private sealed record HiddenRequest() : IRequest<string>;

                                                                            private sealed class HiddenHandler : IRequestHandler<HiddenRequest, string> { }
                                                                        }

                                                                        public sealed class VisibleHandler : IRequestHandler<VisibleRequest, string> { }
                                                                    }
                                                                    """;

    private const string FallbackMarkerUnavailableHiddenHandlerSource = """
                                                                        using System;

                                                                        namespace Microsoft.Extensions.DependencyInjection
                                                                        {
                                                                            public interface IServiceCollection { }

                                                                            public static class ServiceCollectionServiceExtensions
                                                                            {
                                                                                public static void AddTransient(IServiceCollection services, Type serviceType, Type implementationType) { }
                                                                            }
                                                                        }

                                                                        namespace Microsoft.Extensions.Logging
                                                                        {
                                                                            public interface ILogger { }
                                                                            public static class LoggerExtensions
                                                                            {
                                                                                public static void LogDebug(ILogger logger, string message, params object[] args) { }
                                                                            }
                                                                        }

                                                                        namespace GFramework.Cqrs.Abstractions.Cqrs
                                                                        {
                                                                            public interface IRequest<TResponse> { }
                                                                            public interface INotification { }
                                                                            public interface IStreamRequest<TResponse> { }

                                                                            public interface IRequestHandler<in TRequest, TResponse> where TRequest : IRequest<TResponse> { }
                                                                            public interface INotificationHandler<in TNotification> where TNotification : INotification { }
                                                                            public interface IStreamRequestHandler<in TRequest, out TResponse> where TRequest : IStreamRequest<TResponse> { }
                                                                        }

                                                                        namespace GFramework.Cqrs
                                                                        {
                                                                            public interface ICqrsHandlerRegistry
                                                                            {
                                                                                void Register(Microsoft.Extensions.DependencyInjection.IServiceCollection services, Microsoft.Extensions.Logging.ILogger logger);
                                                                            }

                                                                            [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
                                                                            public sealed class CqrsHandlerRegistryAttribute : Attribute
                                                                            {
                                                                                public CqrsHandlerRegistryAttribute(Type registryType) { }
                                                                            }
                                                                        }

                                                                        namespace TestApp
                                                                        {
                                                                            using GFramework.Cqrs.Abstractions.Cqrs;

                                                                            public sealed record VisibleRequest() : IRequest<string>;

                                                                            public sealed class Container
                                                                            {
                                                                                private sealed record HiddenRequest() : IRequest<string>;

                                                                                private sealed class HiddenHandler : IRequestHandler<HiddenRequest, string> { }
                                                                            }

                                                                            public sealed class VisibleHandler : IRequestHandler<VisibleRequest, string> { }
                                                                        }
                                                                        """;

    private const string MissingFallbackAttributeDiagnosticSource = """
                                                                    using System;

                                                                    namespace Microsoft.Extensions.DependencyInjection
                                                                    {
                                                                        public interface IServiceCollection { }

                                                                        public static class ServiceCollectionServiceExtensions
                                                                        {
                                                                            public static void AddTransient(IServiceCollection services, Type serviceType, Type implementationType) { }
                                                                        }
                                                                    }

                                                                    namespace Microsoft.Extensions.Logging
                                                                    {
                                                                        public interface ILogger { }
                                                                        public static class LoggerExtensions
                                                                        {
                                                                            public static void LogDebug(ILogger logger, string message, params object[] args) { }
                                                                        }
                                                                    }

                                                                    namespace GFramework.Cqrs.Abstractions.Cqrs
                                                                    {
                                                                        public interface IRequest<TResponse> { }
                                                                        public interface INotification { }
                                                                        public interface IStreamRequest<TResponse> { }

                                                                        public interface IRequestHandler<in TRequest, TResponse> where TRequest : IRequest<TResponse> { }
                                                                        public interface INotificationHandler<in TNotification> where TNotification : INotification { }
                                                                        public interface IStreamRequestHandler<in TRequest, out TResponse> where TRequest : IStreamRequest<TResponse> { }
                                                                    }

                                                                    namespace GFramework.Cqrs
                                                                    {
                                                                        public interface ICqrsHandlerRegistry
                                                                        {
                                                                            void Register(Microsoft.Extensions.DependencyInjection.IServiceCollection services, Microsoft.Extensions.Logging.ILogger logger);
                                                                        }

                                                                        [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
                                                                        public sealed class CqrsHandlerRegistryAttribute : Attribute
                                                                        {
                                                                            public CqrsHandlerRegistryAttribute(Type registryType) { }
                                                                        }
                                                                    }

                                                                    namespace TestApp
                                                                    {
                                                                        using GFramework.Cqrs.Abstractions.Cqrs;

                                                                        public sealed class Container
                                                                        {
                                                                            private unsafe struct HiddenResponse
                                                                            {
                                                                            }

                                                                            private unsafe sealed record HiddenRequest() : IRequest<delegate* unmanaged<HiddenResponse>>;

                                                                            public unsafe sealed class HiddenHandler : IRequestHandler<HiddenRequest, delegate* unmanaged<HiddenResponse>>
                                                                            {
                                                                            }
                                                                        }
                                                                    }
                                                                    """;

    private const string UnresolvedErrorTypeRuntimeLookupSource = """
                                                                  using System;

                                                                  namespace Microsoft.Extensions.DependencyInjection
                                                                  {
                                                                      public interface IServiceCollection { }

                                                                      public static class ServiceCollectionServiceExtensions
                                                                      {
                                                                          public static void AddTransient(IServiceCollection services, Type serviceType, Type implementationType) { }
                                                                      }
                                                                  }

                                                                  namespace Microsoft.Extensions.Logging
                                                                  {
                                                                      public interface ILogger { }
                                                                      public static class LoggerExtensions
                                                                      {
                                                                          public static void LogDebug(ILogger logger, string message, params object[] args) { }
                                                                      }
                                                                  }

                                                                  namespace GFramework.Cqrs.Abstractions.Cqrs
                                                                  {
                                                                      public interface IRequest<TResponse> { }
                                                                      public interface INotification { }
                                                                      public interface IStreamRequest<TResponse> { }

                                                                      public interface IRequestHandler<in TRequest, TResponse> where TRequest : IRequest<TResponse> { }
                                                                      public interface INotificationHandler<in TNotification> where TNotification : INotification { }
                                                                      public interface IStreamRequestHandler<in TRequest, out TResponse> where TRequest : IStreamRequest<TResponse> { }
                                                                  }

                                                                  namespace GFramework.Cqrs
                                                                  {
                                                                      public interface ICqrsHandlerRegistry
                                                                      {
                                                                          void Register(Microsoft.Extensions.DependencyInjection.IServiceCollection services, Microsoft.Extensions.Logging.ILogger logger);
                                                                      }

                                                                      [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
                                                                      public sealed class CqrsHandlerRegistryAttribute : Attribute
                                                                      {
                                                                          public CqrsHandlerRegistryAttribute(Type registryType) { }
                                                                      }

                                                                      [AttributeUsage(AttributeTargets.Assembly)]
                                                                      public sealed class CqrsReflectionFallbackAttribute : Attribute
                                                                      {
                                                                          public CqrsReflectionFallbackAttribute(params string[] fallbackHandlerTypeNames) { }
                                                                      }
                                                                  }

                                                                  namespace TestApp
                                                                  {
                                                                      using GFramework.Cqrs.Abstractions.Cqrs;

                                                                      public sealed record BrokenRequest() : IRequest<MissingResponse>;

                                                                      public sealed class BrokenHandler : IRequestHandler<BrokenRequest, MissingResponse>
                                                                      {
                                                                      }
                                                                  }
                                                                  """;

    private const string DynamicResponseNormalizationSource = """
                                                              using System;

                                                              namespace Microsoft.Extensions.DependencyInjection
                                                              {
                                                                  public interface IServiceCollection { }

                                                                  public static class ServiceCollectionServiceExtensions
                                                                  {
                                                                      public static void AddTransient(IServiceCollection services, Type serviceType, Type implementationType) { }
                                                                  }
                                                              }

                                                              namespace Microsoft.Extensions.Logging
                                                              {
                                                                  public interface ILogger { }
                                                                  public static class LoggerExtensions
                                                                  {
                                                                      public static void LogDebug(ILogger logger, string message, params object[] args) { }
                                                                  }
                                                              }

                                                              namespace GFramework.Cqrs.Abstractions.Cqrs
                                                              {
                                                                  public interface IRequest<TResponse> { }
                                                                  public interface INotification { }
                                                                  public interface IStreamRequest<TResponse> { }

                                                                  public interface IRequestHandler<in TRequest, TResponse> where TRequest : IRequest<TResponse> { }
                                                                  public interface INotificationHandler<in TNotification> where TNotification : INotification { }
                                                                  public interface IStreamRequestHandler<in TRequest, out TResponse> where TRequest : IStreamRequest<TResponse> { }
                                                              }

                                                              namespace GFramework.Cqrs
                                                              {
                                                                  public interface ICqrsHandlerRegistry
                                                                  {
                                                                      void Register(Microsoft.Extensions.DependencyInjection.IServiceCollection services, Microsoft.Extensions.Logging.ILogger logger);
                                                                  }

                                                                  [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
                                                                  public sealed class CqrsHandlerRegistryAttribute : Attribute
                                                                  {
                                                                      public CqrsHandlerRegistryAttribute(Type registryType) { }
                                                                  }
                                                              }

                                                              namespace TestApp
                                                              {
                                                                  using GFramework.Cqrs.Abstractions.Cqrs;

                                                                  public sealed record DynamicRequest() : IRequest<dynamic>;

                                                                  public sealed class DynamicHandler : IRequestHandler<DynamicRequest, dynamic>
                                                                  {
                                                                  }
                                                              }
                                                              """;

    private const string AssemblyLevelFallbackMetadataSource = """
                                                               using System;

                                                               namespace Microsoft.Extensions.DependencyInjection
                                                               {
                                                                   public interface IServiceCollection { }

                                                                   public static class ServiceCollectionServiceExtensions
                                                                   {
                                                                       public static void AddTransient(IServiceCollection services, Type serviceType, Type implementationType) { }
                                                                   }
                                                               }

                                                               namespace Microsoft.Extensions.Logging
                                                               {
                                                                   public interface ILogger { }
                                                                   public static class LoggerExtensions
                                                                   {
                                                                       public static void LogDebug(ILogger logger, string message, params object[] args) { }
                                                                   }
                                                               }

                                                               namespace GFramework.Cqrs.Abstractions.Cqrs
                                                               {
                                                                   public interface IRequest<TResponse> { }
                                                                   public interface INotification { }
                                                                   public interface IStreamRequest<TResponse> { }

                                                                   public interface IRequestHandler<in TRequest, TResponse> where TRequest : IRequest<TResponse> { }
                                                                   public interface INotificationHandler<in TNotification> where TNotification : INotification { }
                                                                   public interface IStreamRequestHandler<in TRequest, out TResponse> where TRequest : IStreamRequest<TResponse> { }
                                                               }

                                                               namespace GFramework.Cqrs
                                                               {
                                                                   public interface ICqrsHandlerRegistry
                                                                   {
                                                                       void Register(Microsoft.Extensions.DependencyInjection.IServiceCollection services, Microsoft.Extensions.Logging.ILogger logger);
                                                                   }

                                                                   [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
                                                                   public sealed class CqrsHandlerRegistryAttribute : Attribute
                                                                   {
                                                                       public CqrsHandlerRegistryAttribute(Type registryType) { }
                                                                   }

                                                                   [AttributeUsage(AttributeTargets.Assembly)]
                                                                   public sealed class CqrsReflectionFallbackAttribute : Attribute
                                                                   {
                                                                       public CqrsReflectionFallbackAttribute(params string[] fallbackHandlerTypeNames) { }
                                                                   }
                                                               }

                                                               namespace TestApp
                                                               {
                                                                   using GFramework.Cqrs.Abstractions.Cqrs;

                                                                   public sealed class Container
                                                                   {
                                                                       private unsafe struct AlphaResponse
                                                                       {
                                                                       }

                                                                       private unsafe struct BetaResponse
                                                                       {
                                                                       }

                                                                       private unsafe sealed record AlphaRequest() : IRequest<delegate* unmanaged<AlphaResponse>>;

                                                                       private unsafe sealed record BetaRequest() : IRequest<delegate* unmanaged<BetaResponse>>;

                                                                       public unsafe sealed class BetaHandler : IRequestHandler<BetaRequest, delegate* unmanaged<BetaResponse>>
                                                                       {
                                                                       }

                                                                       public unsafe sealed class AlphaHandler : IRequestHandler<AlphaRequest, delegate* unmanaged<AlphaResponse>>
                                                                       {
                                                                       }
                                                                   }
                                                               }
                                                               """;

    private const string AssemblyLevelDirectFallbackMetadataSource = """
                                                                     using System;

                                                                     namespace Microsoft.Extensions.DependencyInjection
                                                                     {
                                                                         public interface IServiceCollection { }

                                                                         public static class ServiceCollectionServiceExtensions
                                                                         {
                                                                             public static void AddTransient(IServiceCollection services, Type serviceType, Type implementationType) { }
                                                                         }
                                                                     }

                                                                     namespace Microsoft.Extensions.Logging
                                                                     {
                                                                         public interface ILogger { }
                                                                         public static class LoggerExtensions
                                                                         {
                                                                             public static void LogDebug(ILogger logger, string message, params object[] args) { }
                                                                         }
                                                                     }

                                                                     namespace GFramework.Cqrs.Abstractions.Cqrs
                                                                     {
                                                                         public interface IRequest<TResponse> { }
                                                                         public interface INotification { }
                                                                         public interface IStreamRequest<TResponse> { }

                                                                         public interface IRequestHandler<in TRequest, TResponse> where TRequest : IRequest<TResponse> { }
                                                                         public interface INotificationHandler<in TNotification> where TNotification : INotification { }
                                                                         public interface IStreamRequestHandler<in TRequest, out TResponse> where TRequest : IStreamRequest<TResponse> { }
                                                                     }

                                                                     namespace GFramework.Cqrs
                                                                     {
                                                                         public interface ICqrsHandlerRegistry
                                                                         {
                                                                             void Register(Microsoft.Extensions.DependencyInjection.IServiceCollection services, Microsoft.Extensions.Logging.ILogger logger);
                                                                         }

                                                                         [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
                                                                         public sealed class CqrsHandlerRegistryAttribute : Attribute
                                                                         {
                                                                             public CqrsHandlerRegistryAttribute(Type registryType) { }
                                                                         }

                                                                         [AttributeUsage(AttributeTargets.Assembly)]
                                                                         public sealed class CqrsReflectionFallbackAttribute : Attribute
                                                                         {
                                                                             public CqrsReflectionFallbackAttribute(params string[] fallbackHandlerTypeNames) { }

                                                                             public CqrsReflectionFallbackAttribute(params Type[] fallbackHandlerTypes) { }
                                                                         }
                                                                     }

                                                                     namespace TestApp
                                                                     {
                                                                         using GFramework.Cqrs.Abstractions.Cqrs;

                                                                         public sealed class Container
                                                                         {
                                                                             private unsafe struct AlphaResponse
                                                                             {
                                                                             }

                                                                             private unsafe struct BetaResponse
                                                                             {
                                                                             }

                                                                             private unsafe sealed record AlphaRequest() : IRequest<delegate* unmanaged<AlphaResponse>>;

                                                                             private unsafe sealed record BetaRequest() : IRequest<delegate* unmanaged<BetaResponse>>;

                                                                             public unsafe sealed class BetaHandler : IRequestHandler<BetaRequest, delegate* unmanaged<BetaResponse>>
                                                                             {
                                                                             }

                                                                             public unsafe sealed class AlphaHandler : IRequestHandler<AlphaRequest, delegate* unmanaged<AlphaResponse>>
                                                                             {
                                                                             }
                                                                         }
                                                                     }
                                                                     """;

    private const string AssemblyLevelMixedFallbackMetadataSource = """
                                                                    using System;

                                                                    namespace Microsoft.Extensions.DependencyInjection
                                                                    {
                                                                        public interface IServiceCollection { }

                                                                        public static class ServiceCollectionServiceExtensions
                                                                        {
                                                                            public static void AddTransient(IServiceCollection services, Type serviceType, Type implementationType) { }
                                                                        }
                                                                    }

                                                                    namespace Microsoft.Extensions.Logging
                                                                    {
                                                                        public interface ILogger { }
                                                                        public static class LoggerExtensions
                                                                        {
                                                                            public static void LogDebug(ILogger logger, string message, params object[] args) { }
                                                                        }
                                                                    }

                                                                    namespace GFramework.Cqrs.Abstractions.Cqrs
                                                                    {
                                                                        public interface IRequest<TResponse> { }
                                                                        public interface INotification { }
                                                                        public interface IStreamRequest<TResponse> { }

                                                                        public interface IRequestHandler<in TRequest, TResponse> where TRequest : IRequest<TResponse> { }
                                                                        public interface INotificationHandler<in TNotification> where TNotification : INotification { }
                                                                        public interface IStreamRequestHandler<in TRequest, out TResponse> where TRequest : IStreamRequest<TResponse> { }
                                                                    }

                                                                    namespace GFramework.Cqrs
                                                                    {
                                                                        public interface ICqrsHandlerRegistry
                                                                        {
                                                                            void Register(Microsoft.Extensions.DependencyInjection.IServiceCollection services, Microsoft.Extensions.Logging.ILogger logger);
                                                                        }

                                                                        [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
                                                                        public sealed class CqrsHandlerRegistryAttribute : Attribute
                                                                        {
                                                                            public CqrsHandlerRegistryAttribute(Type registryType) { }
                                                                        }

                                                                        [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
                                                                        public sealed class CqrsReflectionFallbackAttribute : Attribute
                                                                        {
                                                                            public CqrsReflectionFallbackAttribute(params string[] fallbackHandlerTypeNames) { }

                                                                            public CqrsReflectionFallbackAttribute(params Type[] fallbackHandlerTypes) { }
                                                                        }
                                                                    }

                                                                    namespace TestApp
                                                                    {
                                                                        using GFramework.Cqrs.Abstractions.Cqrs;

                                                                        public sealed class Container
                                                                        {
                                                                            private unsafe struct AlphaResponse
                                                                            {
                                                                            }

                                                                            private unsafe struct BetaResponse
                                                                            {
                                                                            }

                                                                            private unsafe sealed record AlphaRequest() : IRequest<delegate* unmanaged<AlphaResponse>>;

                                                                            private unsafe sealed record BetaRequest() : IRequest<delegate* unmanaged<BetaResponse>>;

                                                                            public unsafe sealed class AlphaHandler : IRequestHandler<AlphaRequest, delegate* unmanaged<AlphaResponse>>
                                                                            {
                                                                            }

                                                                            private unsafe sealed class BetaHandler : IRequestHandler<BetaRequest, delegate* unmanaged<BetaResponse>>
                                                                            {
                                                                            }
                                                                        }
                                                                    }
                                                                    """;

    private const string RequestInvokerProviderSource = """
                                                        using System;
                                                        using System.Collections.Generic;
                                                        using System.Reflection;
                                                        using System.Threading;
                                                        using System.Threading.Tasks;

                                                        namespace Microsoft.Extensions.DependencyInjection
                                                        {
                                                            public interface IServiceCollection { }

                                                            public static class ServiceCollectionServiceExtensions
                                                            {
                                                                public static void AddTransient(IServiceCollection services, Type serviceType, Type implementationType) { }
                                                            }
                                                        }

                                                        namespace Microsoft.Extensions.Logging
                                                        {
                                                            public interface ILogger { }
                                                            public static class LoggerExtensions
                                                            {
                                                                public static void LogDebug(ILogger logger, string message, params object[] args) { }
                                                            }
                                                        }

                                                        namespace GFramework.Cqrs.Abstractions.Cqrs
                                                        {
                                                            public interface IRequest<TResponse> { }
                                                            public interface INotification { }
                                                            public interface IStreamRequest<TResponse> { }

                                                            public interface IRequestHandler<in TRequest, TResponse> where TRequest : IRequest<TResponse>
                                                            {
                                                                ValueTask<TResponse> Handle(TRequest request, CancellationToken cancellationToken);
                                                            }

                                                            public interface INotificationHandler<in TNotification> where TNotification : INotification { }
                                                            public interface IStreamRequestHandler<in TRequest, out TResponse> where TRequest : IStreamRequest<TResponse> { }
                                                        }

                                                        namespace GFramework.Cqrs
                                                        {
                                                            public interface ICqrsHandlerRegistry
                                                            {
                                                                void Register(Microsoft.Extensions.DependencyInjection.IServiceCollection services, Microsoft.Extensions.Logging.ILogger logger);
                                                            }

                                                            public interface ICqrsRequestInvokerProvider
                                                            {
                                                                bool TryGetDescriptor(Type requestType, Type responseType, out CqrsRequestInvokerDescriptor? descriptor);
                                                            }

                                                            public interface IEnumeratesCqrsRequestInvokerDescriptors
                                                            {
                                                                IReadOnlyList<CqrsRequestInvokerDescriptorEntry> GetDescriptors();
                                                            }

                                                            public sealed class CqrsRequestInvokerDescriptor
                                                            {
                                                                public CqrsRequestInvokerDescriptor(Type handlerType, MethodInfo invokerMethod) { }
                                                                public static CqrsRequestInvokerDescriptor Create<TRequest, TResponse>(Type handlerType,
                                                                    global::System.Func<object, object, global::System.Threading.CancellationToken, global::System.Threading.Tasks.ValueTask<TResponse>> invoker) =>
                                                                    new CqrsRequestInvokerDescriptor(handlerType, invoker.Method);

                                                            }

                                                            public sealed class CqrsRequestInvokerDescriptorEntry
                                                            {
                                                                public CqrsRequestInvokerDescriptorEntry(Type requestType, Type responseType, CqrsRequestInvokerDescriptor descriptor)
                                                                {
                                                                    RequestType = requestType;
                                                                    ResponseType = responseType;
                                                                    Descriptor = descriptor;
                                                                }

                                                                public Type RequestType { get; }

                                                                public Type ResponseType { get; }

                                                                public CqrsRequestInvokerDescriptor Descriptor { get; }
                                                            }

                                                            [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
                                                            public sealed class CqrsHandlerRegistryAttribute : Attribute
                                                            {
                                                                public CqrsHandlerRegistryAttribute(Type registryType) { }
                                                            }
                                                        }

                                                        namespace TestApp
                                                        {
                                                            using GFramework.Cqrs.Abstractions.Cqrs;

                                                            public sealed record VisibleRequest(string Value) : IRequest<string>;

                                                            public sealed class VisibleHandler : IRequestHandler<VisibleRequest, string>
                                                            {
                                                                public ValueTask<string> Handle(VisibleRequest request, CancellationToken cancellationToken)
                                                                {
                                                                    return ValueTask.FromResult(request.Value);
                                                                }
                                                            }
                                                        }
                                                        """;

    private const string StreamInvokerProviderSource = """
                                                       using System;
                                                       using System.Collections.Generic;
                                                       using System.Reflection;
                                                       using System.Threading;
                                                       using System.Threading.Tasks;

                                                       namespace Microsoft.Extensions.DependencyInjection
                                                       {
                                                           public interface IServiceCollection { }

                                                           public static class ServiceCollectionServiceExtensions
                                                           {
                                                               public static void AddTransient(IServiceCollection services, Type serviceType, Type implementationType) { }
                                                           }
                                                       }

                                                       namespace Microsoft.Extensions.Logging
                                                       {
                                                           public interface ILogger { }
                                                           public static class LoggerExtensions
                                                           {
                                                               public static void LogDebug(ILogger logger, string message, params object[] args) { }
                                                           }
                                                       }

                                                       namespace GFramework.Cqrs.Abstractions.Cqrs
                                                       {
                                                           public interface IRequest<TResponse> { }
                                                           public interface INotification { }
                                                           public interface IStreamRequest<TResponse> { }

                                                           public interface IRequestHandler<in TRequest, TResponse> where TRequest : IRequest<TResponse>
                                                           {
                                                               ValueTask<TResponse> Handle(TRequest request, CancellationToken cancellationToken);
                                                           }

                                                           public interface INotificationHandler<in TNotification> where TNotification : INotification { }

                                                           public interface IStreamRequestHandler<in TRequest, out TResponse> where TRequest : IStreamRequest<TResponse>
                                                           {
                                                               IAsyncEnumerable<TResponse> Handle(TRequest request, CancellationToken cancellationToken);
                                                           }
                                                       }

                                                       namespace GFramework.Cqrs
                                                       {
                                                           public interface ICqrsHandlerRegistry
                                                           {
                                                               void Register(Microsoft.Extensions.DependencyInjection.IServiceCollection services, Microsoft.Extensions.Logging.ILogger logger);
                                                           }

                                                           public interface ICqrsStreamInvokerProvider
                                                           {
                                                               bool TryGetDescriptor(Type requestType, Type responseType, out CqrsStreamInvokerDescriptor? descriptor);
                                                           }

                                                           public interface IEnumeratesCqrsStreamInvokerDescriptors
                                                           {
                                                               IReadOnlyList<CqrsStreamInvokerDescriptorEntry> GetDescriptors();
                                                           }

                                                           public sealed class CqrsStreamInvokerDescriptor
                                                           {
                                                               public CqrsStreamInvokerDescriptor(Type handlerType, MethodInfo invokerMethod) { }
                                                               public static CqrsStreamInvokerDescriptor Create<TRequest, TResponse>(Type handlerType,
                                                                   global::System.Func<object, object, global::System.Threading.CancellationToken, global::System.Collections.Generic.IAsyncEnumerable<TResponse>> invoker) =>
                                                                   new CqrsStreamInvokerDescriptor(handlerType, invoker.Method);

                                                           }

                                                           public sealed class CqrsStreamInvokerDescriptorEntry
                                                           {
                                                               public CqrsStreamInvokerDescriptorEntry(Type requestType, Type responseType, CqrsStreamInvokerDescriptor descriptor)
                                                               {
                                                                   RequestType = requestType;
                                                                   ResponseType = responseType;
                                                                   Descriptor = descriptor;
                                                               }

                                                               public Type RequestType { get; }

                                                               public Type ResponseType { get; }

                                                               public CqrsStreamInvokerDescriptor Descriptor { get; }
                                                           }

                                                           [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
                                                           public sealed class CqrsHandlerRegistryAttribute : Attribute
                                                           {
                                                               public CqrsHandlerRegistryAttribute(Type registryType) { }
                                                           }
                                                       }

                                                       namespace TestApp
                                                       {
                                                           using GFramework.Cqrs.Abstractions.Cqrs;

                                                           public sealed record VisibleStream(int Count) : IStreamRequest<int>;

                                                           public sealed class VisibleStreamHandler : IStreamRequestHandler<VisibleStream, int>
                                                           {
                                                               public async IAsyncEnumerable<int> Handle(VisibleStream request, CancellationToken cancellationToken)
                                                               {
                                                                   yield return request.Count;
                                                                   await Task.CompletedTask;
                                                               }
                                                           }
                                                       }
                                                       """;

    private const string HiddenImplementationRequestInvokerProviderSource = """
                                                                           using System;
                                                                           using System.Collections.Generic;
                                                                           using System.Reflection;
                                                                           using System.Threading;
                                                                           using System.Threading.Tasks;

                                                                           namespace Microsoft.Extensions.DependencyInjection
                                                                           {
                                                                               public interface IServiceCollection { }

                                                                               public static class ServiceCollectionServiceExtensions
                                                                               {
                                                                                   public static void AddTransient(IServiceCollection services, Type serviceType, Type implementationType) { }
                                                                               }
                                                                           }

                                                                           namespace Microsoft.Extensions.Logging
                                                                           {
                                                                               public interface ILogger { }
                                                                               public static class LoggerExtensions
                                                                               {
                                                                                   public static void LogDebug(ILogger logger, string message, params object[] args) { }
                                                                               }
                                                                           }

                                                                           namespace GFramework.Cqrs.Abstractions.Cqrs
                                                                           {
                                                                               public interface IRequest<TResponse> { }
                                                                               public interface INotification { }
                                                                               public interface IStreamRequest<TResponse> { }

                                                                               public interface IRequestHandler<in TRequest, TResponse> where TRequest : IRequest<TResponse>
                                                                               {
                                                                                   ValueTask<TResponse> Handle(TRequest request, CancellationToken cancellationToken);
                                                                               }

                                                                               public interface INotificationHandler<in TNotification> where TNotification : INotification { }
                                                                               public interface IStreamRequestHandler<in TRequest, out TResponse> where TRequest : IStreamRequest<TResponse> { }
                                                                           }

                                                                           namespace GFramework.Cqrs
                                                                           {
                                                                               public interface ICqrsHandlerRegistry
                                                                               {
                                                                                   void Register(Microsoft.Extensions.DependencyInjection.IServiceCollection services, Microsoft.Extensions.Logging.ILogger logger);
                                                                               }

                                                                               public interface ICqrsRequestInvokerProvider
                                                                               {
                                                                                   bool TryGetDescriptor(Type requestType, Type responseType, out CqrsRequestInvokerDescriptor? descriptor);
                                                                               }

                                                                               public interface IEnumeratesCqrsRequestInvokerDescriptors
                                                                               {
                                                                                   IReadOnlyList<CqrsRequestInvokerDescriptorEntry> GetDescriptors();
                                                                               }

                                                                               public sealed class CqrsRequestInvokerDescriptor
                                                                               {
                                                                                   public CqrsRequestInvokerDescriptor(Type handlerType, MethodInfo invokerMethod) { }
                                                                                   public static CqrsRequestInvokerDescriptor Create<TRequest, TResponse>(Type handlerType,
                                                                                       global::System.Func<object, object, global::System.Threading.CancellationToken, global::System.Threading.Tasks.ValueTask<TResponse>> invoker) =>
                                                                                       new CqrsRequestInvokerDescriptor(handlerType, invoker.Method);

                                                                               }

                                                                               public sealed class CqrsRequestInvokerDescriptorEntry
                                                                               {
                                                                                   public CqrsRequestInvokerDescriptorEntry(Type requestType, Type responseType, CqrsRequestInvokerDescriptor descriptor)
                                                                                   {
                                                                                       RequestType = requestType;
                                                                                       ResponseType = responseType;
                                                                                       Descriptor = descriptor;
                                                                                   }

                                                                                   public Type RequestType { get; }

                                                                                   public Type ResponseType { get; }

                                                                                   public CqrsRequestInvokerDescriptor Descriptor { get; }
                                                                               }

                                                                               [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
                                                                               public sealed class CqrsHandlerRegistryAttribute : Attribute
                                                                               {
                                                                                   public CqrsHandlerRegistryAttribute(Type registryType) { }
                                                                               }
                                                                           }

                                                                           namespace TestApp
                                                                           {
                                                                               using GFramework.Cqrs.Abstractions.Cqrs;

                                                                               public sealed record VisibleRequest() : IRequest<string>;

                                                                               public sealed class Container
                                                                               {
                                                                                   private sealed class HiddenHandler : IRequestHandler<VisibleRequest, string>
                                                                                   {
                                                                                       public ValueTask<string> Handle(VisibleRequest request, CancellationToken cancellationToken)
                                                                                       {
                                                                                           return ValueTask.FromResult(string.Empty);
                                                                                       }
                                                                                   }
                                                                               }
                                                                           }
                                                                           """;

    private const string MixedRequestInvokerProviderSource = """
                                                            using System;
                                                            using System.Collections.Generic;
                                                            using System.Reflection;
                                                            using System.Threading;
                                                            using System.Threading.Tasks;

                                                            namespace Microsoft.Extensions.DependencyInjection
                                                            {
                                                                public interface IServiceCollection { }

                                                                public static class ServiceCollectionServiceExtensions
                                                                {
                                                                    public static void AddTransient(IServiceCollection services, Type serviceType, Type implementationType) { }
                                                                }
                                                            }

                                                            namespace Microsoft.Extensions.Logging
                                                            {
                                                                public interface ILogger { }
                                                                public static class LoggerExtensions
                                                                {
                                                                    public static void LogDebug(ILogger logger, string message, params object[] args) { }
                                                                }
                                                            }

                                                            namespace GFramework.Cqrs.Abstractions.Cqrs
                                                            {
                                                                public interface IRequest<TResponse> { }
                                                                public interface INotification { }
                                                                public interface IStreamRequest<TResponse> { }

                                                                public interface IRequestHandler<in TRequest, TResponse> where TRequest : IRequest<TResponse>
                                                                {
                                                                    ValueTask<TResponse> Handle(TRequest request, CancellationToken cancellationToken);
                                                                }

                                                                public interface INotificationHandler<in TNotification> where TNotification : INotification { }
                                                                public interface IStreamRequestHandler<in TRequest, out TResponse> where TRequest : IStreamRequest<TResponse> { }
                                                            }

                                                            namespace GFramework.Cqrs
                                                            {
                                                                public interface ICqrsHandlerRegistry
                                                                {
                                                                    void Register(Microsoft.Extensions.DependencyInjection.IServiceCollection services, Microsoft.Extensions.Logging.ILogger logger);
                                                                }

                                                                public interface ICqrsRequestInvokerProvider
                                                                {
                                                                    bool TryGetDescriptor(Type requestType, Type responseType, out CqrsRequestInvokerDescriptor? descriptor);
                                                                }

                                                                public interface IEnumeratesCqrsRequestInvokerDescriptors
                                                                {
                                                                    IReadOnlyList<CqrsRequestInvokerDescriptorEntry> GetDescriptors();
                                                                }

                                                                public sealed class CqrsRequestInvokerDescriptor
                                                                {
                                                                    public CqrsRequestInvokerDescriptor(Type handlerType, MethodInfo invokerMethod) { }
                                                                    public static CqrsRequestInvokerDescriptor Create<TRequest, TResponse>(Type handlerType,
                                                                        global::System.Func<object, object, global::System.Threading.CancellationToken, global::System.Threading.Tasks.ValueTask<TResponse>> invoker) =>
                                                                        new CqrsRequestInvokerDescriptor(handlerType, invoker.Method);

                                                                }

                                                                public sealed class CqrsRequestInvokerDescriptorEntry
                                                                {
                                                                    public CqrsRequestInvokerDescriptorEntry(Type requestType, Type responseType, CqrsRequestInvokerDescriptor descriptor)
                                                                    {
                                                                        RequestType = requestType;
                                                                        ResponseType = responseType;
                                                                        Descriptor = descriptor;
                                                                    }

                                                                    public Type RequestType { get; }

                                                                    public Type ResponseType { get; }

                                                                    public CqrsRequestInvokerDescriptor Descriptor { get; }
                                                                }

                                                                [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
                                                                public sealed class CqrsHandlerRegistryAttribute : Attribute
                                                                {
                                                                    public CqrsHandlerRegistryAttribute(Type registryType) { }
                                                                }
                                                            }

                                                            namespace TestApp
                                                            {
                                                                using GFramework.Cqrs.Abstractions.Cqrs;

                                                                public sealed record AlphaRequest() : IRequest<string>;

                                                                public sealed record BetaRequest() : IRequest<int>;

                                                                public sealed class AlphaHandler : IRequestHandler<AlphaRequest, string>
                                                                {
                                                                    public ValueTask<string> Handle(AlphaRequest request, CancellationToken cancellationToken)
                                                                    {
                                                                        return ValueTask.FromResult("alpha");
                                                                    }
                                                                }

                                                                public sealed class Container
                                                                {
                                                                    internal sealed class HiddenBetaHandler : IRequestHandler<BetaRequest, int>
                                                                    {
                                                                        public ValueTask<int> Handle(BetaRequest request, CancellationToken cancellationToken)
                                                                        {
                                                                            return ValueTask.FromResult(42);
                                                                        }
                                                                    }
                                                                }
                                                            }
                                                            """;

    private const string HiddenImplementationStreamInvokerProviderSource = """
                                                                          using System;
                                                                          using System.Collections.Generic;
                                                                          using System.Reflection;
                                                                          using System.Threading;
                                                                          using System.Threading.Tasks;

                                                                          namespace Microsoft.Extensions.DependencyInjection
                                                                          {
                                                                              public interface IServiceCollection { }

                                                                              public static class ServiceCollectionServiceExtensions
                                                                              {
                                                                                  public static void AddTransient(IServiceCollection services, Type serviceType, Type implementationType) { }
                                                                              }
                                                                          }

                                                                          namespace Microsoft.Extensions.Logging
                                                                          {
                                                                              public interface ILogger { }
                                                                              public static class LoggerExtensions
                                                                              {
                                                                                  public static void LogDebug(ILogger logger, string message, params object[] args) { }
                                                                              }
                                                                          }

                                                                          namespace GFramework.Cqrs.Abstractions.Cqrs
                                                                          {
                                                                              public interface IRequest<TResponse> { }
                                                                              public interface INotification { }
                                                                              public interface IStreamRequest<TResponse> { }

                                                                              public interface IRequestHandler<in TRequest, TResponse> where TRequest : IRequest<TResponse> { }
                                                                              public interface INotificationHandler<in TNotification> where TNotification : INotification { }

                                                                              public interface IStreamRequestHandler<in TRequest, out TResponse> where TRequest : IStreamRequest<TResponse>
                                                                              {
                                                                                  IAsyncEnumerable<TResponse> Handle(TRequest request, CancellationToken cancellationToken);
                                                                              }
                                                                          }

                                                                          namespace GFramework.Cqrs
                                                                          {
                                                                              public interface ICqrsHandlerRegistry
                                                                              {
                                                                                  void Register(Microsoft.Extensions.DependencyInjection.IServiceCollection services, Microsoft.Extensions.Logging.ILogger logger);
                                                                              }

                                                                              public interface ICqrsStreamInvokerProvider
                                                                              {
                                                                                  bool TryGetDescriptor(Type requestType, Type responseType, out CqrsStreamInvokerDescriptor? descriptor);
                                                                              }

                                                                              public interface IEnumeratesCqrsStreamInvokerDescriptors
                                                                              {
                                                                                  IReadOnlyList<CqrsStreamInvokerDescriptorEntry> GetDescriptors();
                                                                              }

                                                                              public sealed class CqrsStreamInvokerDescriptor
                                                                              {
                                                                                  public CqrsStreamInvokerDescriptor(Type handlerType, MethodInfo invokerMethod) { }
                                                                                  public static CqrsStreamInvokerDescriptor Create<TRequest, TResponse>(Type handlerType,
                                                                                      global::System.Func<object, object, global::System.Threading.CancellationToken, global::System.Collections.Generic.IAsyncEnumerable<TResponse>> invoker) =>
                                                                                      new CqrsStreamInvokerDescriptor(handlerType, invoker.Method);

                                                                              }

                                                                              public sealed class CqrsStreamInvokerDescriptorEntry
                                                                              {
                                                                                  public CqrsStreamInvokerDescriptorEntry(Type requestType, Type responseType, CqrsStreamInvokerDescriptor descriptor)
                                                                                  {
                                                                                      RequestType = requestType;
                                                                                      ResponseType = responseType;
                                                                                      Descriptor = descriptor;
                                                                                  }

                                                                                  public Type RequestType { get; }

                                                                                  public Type ResponseType { get; }

                                                                                  public CqrsStreamInvokerDescriptor Descriptor { get; }
                                                                              }

                                                                              [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
                                                                              public sealed class CqrsHandlerRegistryAttribute : Attribute
                                                                              {
                                                                                  public CqrsHandlerRegistryAttribute(Type registryType) { }
                                                                              }
                                                                          }

                                                                          namespace TestApp
                                                                          {
                                                                              using GFramework.Cqrs.Abstractions.Cqrs;

                                                                              public sealed record VisibleStream() : IStreamRequest<int>;

                                                                              public sealed class Container
                                                                              {
                                                                                  private sealed class HiddenHandler : IStreamRequestHandler<VisibleStream, int>
                                                                                  {
                                                                                      public async IAsyncEnumerable<int> Handle(VisibleStream request, CancellationToken cancellationToken)
                                                                                      {
                                                                                          yield return 1;
                                                                                          await Task.CompletedTask;
                                                                                      }
                                                                                  }
                                                                              }
                                                                          }
                                                                          """;

    private const string MixedStreamInvokerProviderSource = """
                                                           using System;
                                                           using System.Collections.Generic;
                                                           using System.Reflection;
                                                           using System.Threading;
                                                           using System.Threading.Tasks;

                                                           namespace Microsoft.Extensions.DependencyInjection
                                                           {
                                                               public interface IServiceCollection { }

                                                               public static class ServiceCollectionServiceExtensions
                                                               {
                                                                   public static void AddTransient(IServiceCollection services, Type serviceType, Type implementationType) { }
                                                               }
                                                           }

                                                           namespace Microsoft.Extensions.Logging
                                                           {
                                                               public interface ILogger { }
                                                               public static class LoggerExtensions
                                                               {
                                                                   public static void LogDebug(ILogger logger, string message, params object[] args) { }
                                                               }
                                                           }

                                                           namespace GFramework.Cqrs.Abstractions.Cqrs
                                                           {
                                                               public interface IRequest<TResponse> { }
                                                               public interface INotification { }
                                                               public interface IStreamRequest<TResponse> { }

                                                               public interface IRequestHandler<in TRequest, TResponse> where TRequest : IRequest<TResponse> { }
                                                               public interface INotificationHandler<in TNotification> where TNotification : INotification { }

                                                               public interface IStreamRequestHandler<in TRequest, out TResponse> where TRequest : IStreamRequest<TResponse>
                                                               {
                                                                   IAsyncEnumerable<TResponse> Handle(TRequest request, CancellationToken cancellationToken);
                                                               }
                                                           }

                                                           namespace GFramework.Cqrs
                                                           {
                                                               public interface ICqrsHandlerRegistry
                                                               {
                                                                   void Register(Microsoft.Extensions.DependencyInjection.IServiceCollection services, Microsoft.Extensions.Logging.ILogger logger);
                                                               }

                                                               public interface ICqrsStreamInvokerProvider
                                                               {
                                                                   bool TryGetDescriptor(Type requestType, Type responseType, out CqrsStreamInvokerDescriptor? descriptor);
                                                               }

                                                               public interface IEnumeratesCqrsStreamInvokerDescriptors
                                                               {
                                                                   IReadOnlyList<CqrsStreamInvokerDescriptorEntry> GetDescriptors();
                                                               }

                                                               public sealed class CqrsStreamInvokerDescriptor
                                                               {
                                                                   public CqrsStreamInvokerDescriptor(Type handlerType, MethodInfo invokerMethod) { }
                                                                   public static CqrsStreamInvokerDescriptor Create<TRequest, TResponse>(Type handlerType,
                                                                       global::System.Func<object, object, global::System.Threading.CancellationToken, global::System.Collections.Generic.IAsyncEnumerable<TResponse>> invoker) =>
                                                                       new CqrsStreamInvokerDescriptor(handlerType, invoker.Method);

                                                               }

                                                               public sealed class CqrsStreamInvokerDescriptorEntry
                                                               {
                                                                   public CqrsStreamInvokerDescriptorEntry(Type requestType, Type responseType, CqrsStreamInvokerDescriptor descriptor)
                                                                   {
                                                                       RequestType = requestType;
                                                                       ResponseType = responseType;
                                                                       Descriptor = descriptor;
                                                                   }

                                                                   public Type RequestType { get; }

                                                                   public Type ResponseType { get; }

                                                                   public CqrsStreamInvokerDescriptor Descriptor { get; }
                                                               }

                                                               [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
                                                               public sealed class CqrsHandlerRegistryAttribute : Attribute
                                                               {
                                                                   public CqrsHandlerRegistryAttribute(Type registryType) { }
                                                               }
                                                           }

                                                           namespace TestApp
                                                           {
                                                               using GFramework.Cqrs.Abstractions.Cqrs;

                                                               public sealed record AlphaStream() : IStreamRequest<int>;

                                                               public sealed record BetaStream() : IStreamRequest<string>;

                                                               public sealed class AlphaStreamHandler : IStreamRequestHandler<AlphaStream, int>
                                                               {
                                                                   public async IAsyncEnumerable<int> Handle(AlphaStream request, CancellationToken cancellationToken)
                                                                   {
                                                                       yield return 1;
                                                                       await Task.CompletedTask;
                                                                   }
                                                               }

                                                               public sealed class Container
                                                               {
                                                                   internal sealed class HiddenBetaStreamHandler : IStreamRequestHandler<BetaStream, string>
                                                                   {
                                                                       public async IAsyncEnumerable<string> Handle(BetaStream request, CancellationToken cancellationToken)
                                                                       {
                                                                           yield return "beta";
                                                                           await Task.CompletedTask;
                                                                       }
                                                                   }
                                                               }
                                                           }
                                                           """;

    private const string PreciseReflectedRequestInvokerProviderBoundarySource = """
                                                                                using System;
                                                                                using System.Collections.Generic;
                                                                                using System.Reflection;
                                                                                using System.Threading;
                                                                                using System.Threading.Tasks;

                                                                                namespace Microsoft.Extensions.DependencyInjection
                                                                                {
                                                                                    public interface IServiceCollection { }

                                                                                    public static class ServiceCollectionServiceExtensions
                                                                                    {
                                                                                        public static void AddTransient(IServiceCollection services, Type serviceType, Type implementationType) { }
                                                                                    }
                                                                                }

                                                                                namespace Microsoft.Extensions.Logging
                                                                                {
                                                                                    public interface ILogger { }
                                                                                    public static class LoggerExtensions
                                                                                    {
                                                                                        public static void LogDebug(ILogger logger, string message, params object[] args) { }
                                                                                    }
                                                                                }

                                                                                namespace GFramework.Cqrs.Abstractions.Cqrs
                                                                                {
                                                                                    public interface IRequest<TResponse> { }
                                                                                    public interface INotification { }
                                                                                    public interface IStreamRequest<TResponse> { }

                                                                                    public interface IRequestHandler<in TRequest, TResponse> where TRequest : IRequest<TResponse>
                                                                                    {
                                                                                        ValueTask<TResponse> Handle(TRequest request, CancellationToken cancellationToken);
                                                                                    }

                                                                                    public interface INotificationHandler<in TNotification> where TNotification : INotification { }
                                                                                    public interface IStreamRequestHandler<in TRequest, out TResponse> where TRequest : IStreamRequest<TResponse> { }
                                                                                }

                                                                                namespace GFramework.Cqrs
                                                                                {
                                                                                    public interface ICqrsHandlerRegistry
                                                                                    {
                                                                                        void Register(Microsoft.Extensions.DependencyInjection.IServiceCollection services, Microsoft.Extensions.Logging.ILogger logger);
                                                                                    }

                                                                                    public interface ICqrsRequestInvokerProvider
                                                                                    {
                                                                                        bool TryGetDescriptor(Type requestType, Type responseType, out CqrsRequestInvokerDescriptor? descriptor);
                                                                                    }

                                                                                    public interface IEnumeratesCqrsRequestInvokerDescriptors
                                                                                    {
                                                                                        IReadOnlyList<CqrsRequestInvokerDescriptorEntry> GetDescriptors();
                                                                                    }

                                                                                    public sealed class CqrsRequestInvokerDescriptor
                                                                                    {
                                                                                        public CqrsRequestInvokerDescriptor(Type handlerType, MethodInfo invokerMethod) { }
                                                                                        public static CqrsRequestInvokerDescriptor Create<TRequest, TResponse>(Type handlerType,
                                                                                            global::System.Func<object, object, global::System.Threading.CancellationToken, global::System.Threading.Tasks.ValueTask<TResponse>> invoker) =>
                                                                                            new CqrsRequestInvokerDescriptor(handlerType, invoker.Method);

                                                                                    }

                                                                                    public sealed class CqrsRequestInvokerDescriptorEntry
                                                                                    {
                                                                                        public CqrsRequestInvokerDescriptorEntry(Type requestType, Type responseType, CqrsRequestInvokerDescriptor descriptor)
                                                                                        {
                                                                                            RequestType = requestType;
                                                                                            ResponseType = responseType;
                                                                                            Descriptor = descriptor;
                                                                                        }

                                                                                        public Type RequestType { get; }

                                                                                        public Type ResponseType { get; }

                                                                                        public CqrsRequestInvokerDescriptor Descriptor { get; }
                                                                                    }

                                                                                    [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
                                                                                    public sealed class CqrsHandlerRegistryAttribute : Attribute
                                                                                    {
                                                                                        public CqrsHandlerRegistryAttribute(Type registryType) { }
                                                                                    }
                                                                                }

                                                                                namespace TestApp
                                                                                {
                                                                                    using GFramework.Cqrs.Abstractions.Cqrs;

                                                                                    public sealed class Container
                                                                                    {
                                                                                        private sealed record HiddenResponse();

                                                                                        private sealed record HiddenRequest() : IRequest<HiddenResponse[]>;

                                                                                        private sealed class HiddenHandler : IRequestHandler<HiddenRequest, HiddenResponse[]>
                                                                                        {
                                                                                            public ValueTask<HiddenResponse[]> Handle(HiddenRequest request, CancellationToken cancellationToken)
                                                                                            {
                                                                                                return ValueTask.FromResult(Array.Empty<HiddenResponse>());
                                                                                            }
                                                                                        }
                                                                                    }
                                                                                }
                                                                                """;

    private const string PreciseReflectedStreamInvokerProviderBoundarySource = """
                                                                               using System;
                                                                               using System.Collections.Generic;
                                                                               using System.Reflection;
                                                                               using System.Threading;
                                                                               using System.Threading.Tasks;

                                                                               namespace Microsoft.Extensions.DependencyInjection
                                                                               {
                                                                                   public interface IServiceCollection { }

                                                                                   public static class ServiceCollectionServiceExtensions
                                                                                   {
                                                                                       public static void AddTransient(IServiceCollection services, Type serviceType, Type implementationType) { }
                                                                                   }
                                                                               }

                                                                               namespace Microsoft.Extensions.Logging
                                                                               {
                                                                                   public interface ILogger { }
                                                                                   public static class LoggerExtensions
                                                                                   {
                                                                                       public static void LogDebug(ILogger logger, string message, params object[] args) { }
                                                                                   }
                                                                               }

                                                                               namespace GFramework.Cqrs.Abstractions.Cqrs
                                                                               {
                                                                                   public interface IRequest<TResponse> { }
                                                                                   public interface INotification { }
                                                                                   public interface IStreamRequest<TResponse> { }

                                                                                   public interface IRequestHandler<in TRequest, TResponse> where TRequest : IRequest<TResponse> { }
                                                                                   public interface INotificationHandler<in TNotification> where TNotification : INotification { }

                                                                                   public interface IStreamRequestHandler<in TRequest, out TResponse> where TRequest : IStreamRequest<TResponse>
                                                                                   {
                                                                                       IAsyncEnumerable<TResponse> Handle(TRequest request, CancellationToken cancellationToken);
                                                                                   }
                                                                               }

                                                                               namespace GFramework.Cqrs
                                                                               {
                                                                                   public interface ICqrsHandlerRegistry
                                                                                   {
                                                                                       void Register(Microsoft.Extensions.DependencyInjection.IServiceCollection services, Microsoft.Extensions.Logging.ILogger logger);
                                                                                   }

                                                                                   public interface ICqrsStreamInvokerProvider
                                                                                   {
                                                                                       bool TryGetDescriptor(Type requestType, Type responseType, out CqrsStreamInvokerDescriptor? descriptor);
                                                                                   }

                                                                                   public interface IEnumeratesCqrsStreamInvokerDescriptors
                                                                                   {
                                                                                       IReadOnlyList<CqrsStreamInvokerDescriptorEntry> GetDescriptors();
                                                                                   }

                                                                                   public sealed class CqrsStreamInvokerDescriptor
                                                                                   {
                                                                                       public CqrsStreamInvokerDescriptor(Type handlerType, MethodInfo invokerMethod) { }
                                                                                       public static CqrsStreamInvokerDescriptor Create<TRequest, TResponse>(Type handlerType,
                                                                                           global::System.Func<object, object, global::System.Threading.CancellationToken, global::System.Collections.Generic.IAsyncEnumerable<TResponse>> invoker) =>
                                                                                           new CqrsStreamInvokerDescriptor(handlerType, invoker.Method);

                                                                                   }

                                                                                   public sealed class CqrsStreamInvokerDescriptorEntry
                                                                                   {
                                                                                       public CqrsStreamInvokerDescriptorEntry(Type requestType, Type responseType, CqrsStreamInvokerDescriptor descriptor)
                                                                                       {
                                                                                           RequestType = requestType;
                                                                                           ResponseType = responseType;
                                                                                           Descriptor = descriptor;
                                                                                       }

                                                                                       public Type RequestType { get; }

                                                                                       public Type ResponseType { get; }

                                                                                       public CqrsStreamInvokerDescriptor Descriptor { get; }
                                                                                   }

                                                                                   [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
                                                                                   public sealed class CqrsHandlerRegistryAttribute : Attribute
                                                                                   {
                                                                                       public CqrsHandlerRegistryAttribute(Type registryType) { }
                                                                                   }
                                                                               }

                                                                               namespace TestApp
                                                                               {
                                                                                   using GFramework.Cqrs.Abstractions.Cqrs;

                                                                                   public sealed class Container
                                                                                   {
                                                                                       private sealed record HiddenResponse();

                                                                                       private sealed record HiddenStream() : IStreamRequest<HiddenResponse[]>;

                                                                                       private sealed class HiddenHandler : IStreamRequestHandler<HiddenStream, HiddenResponse[]>
                                                                                       {
                                                                                           public async IAsyncEnumerable<HiddenResponse[]> Handle(HiddenStream request, CancellationToken cancellationToken)
                                                                                           {
                                                                                               yield return Array.Empty<HiddenResponse>();
                                                                                               await Task.CompletedTask;
                                                                                           }
                                                                                       }
                                                                                   }
                                                                               }
                                                                               """;

    /// <summary>
    ///     验证生成器会为当前程序集中的 request、notification 和 stream 处理器生成稳定顺序的注册器。
    /// </summary>
    [Test]
    public async Task Generates_Assembly_Level_Cqrs_Handler_Registry()
    {
        await GeneratorTest<CqrsHandlerRegistryGenerator>.RunAsync(
            AssemblyLevelCqrsHandlerRegistrySource,
            ("CqrsHandlerRegistry.g.cs", AssemblyLevelCqrsHandlerRegistryExpected));
    }

    /// <summary>
    ///     验证当 runtime 缺少 generated registry 需要依赖的基础合同时，
    ///     生成器会整体跳过发射，避免产出无法承载运行时注册合同的半成品源码。
    /// </summary>
    /// <param name="startMarker">待移除 runtime 合同块的起始标记。</param>
    /// <param name="endMarker">待移除 runtime 合同块之后的下一个稳定标记。</param>
    [TestCase(
        "public interface ICqrsHandlerRegistry",
        "[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]")]
    [TestCase(
        "public interface INotificationHandler",
        "public interface IStreamRequestHandler")]
    [TestCase(
        "public interface IRequestHandler",
        "rename:MissingIRequestHandler")]
    [TestCase(
        "public interface IStreamRequestHandler",
        "rename:MissingIStreamRequestHandler")]
    [TestCase(
        "[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]",
        "[AttributeUsage(AttributeTargets.Assembly)]")]
    [TestCase(
        "public interface ILogger",
        "rename:MissingILogger")]
    [TestCase(
        "public interface IServiceCollection",
        "rename:MissingServiceCollection")]
    public void Does_Not_Generate_Registry_When_Runtime_Lacks_Required_Generation_Contract(
        string startMarker,
        string endMarker)
    {
        var source = endMarker.StartsWith("rename:", StringComparison.Ordinal)
            ? RenameTypeIdentifier(
                HiddenNestedHandlerSelfRegistrationSource,
                startMarker.Replace("public interface ", string.Empty, StringComparison.Ordinal),
                endMarker["rename:".Length..])
            : RemoveBlock(
                HiddenNestedHandlerSelfRegistrationSource,
                startMarker,
                endMarker);
        var execution = ExecuteGenerator(source);
        var inputCompilationErrors = execution.InputCompilationDiagnostics
            .Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ToArray();
        var generatedCompilationErrors = execution.GeneratedCompilationDiagnostics
            .Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ToArray();
        var generatorErrors = execution.GeneratorDiagnostics
            .Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ToArray();

        Assert.Multiple(() =>
        {
            Assert.That(inputCompilationErrors, Is.Empty);
            Assert.That(generatedCompilationErrors, Is.Empty);
            Assert.That(generatorErrors, Is.Empty);
            Assert.That(execution.GeneratedSources, Is.Empty);
        });
    }

    /// <summary>
    ///     验证当程序集包含生成代码无法静态引用的私有嵌套处理器或消息类型时，
    ///     生成器会报告 <c>GF_Cqrs_001</c> 错误并拒绝发射反射注册代码。
    /// </summary>
    [Test]
    public void Reports_GF_Cqrs_001_When_Assembly_Contains_Private_Nested_Handler_And_Message()
    {
        AssertReportsUnsupportedStaticHandler(
            HiddenNestedHandlerSelfRegistrationSource,
            "TestApp.Container+HiddenHandler");
    }

    /// <summary>
    ///     验证当处理器实现类型为私有嵌套类（即便消息接口可见）时，
    ///     生成器会报告 <c>GF_Cqrs_001</c> 并拒绝发射 <c>Assembly.GetType</c> 反射代码。
    /// </summary>
    [Test]
    public void Reports_GF_Cqrs_001_When_Handler_Implementation_Is_Private_Nested()
    {
        AssertReportsUnsupportedStaticHandler(
            HiddenImplementationDirectInterfaceRegistrationSource,
            "TestApp.Container+HiddenHandler");
    }

    /// <summary>
    ///     验证包含不可访问数组响应类型的处理器会触发 <c>GF_Cqrs_001</c>，而不是发射反射 <c>MakeGenericType</c> 代码。
    /// </summary>
    [Test]
    public void Reports_GF_Cqrs_001_For_Hidden_Array_Type_Arguments()
    {
        AssertReportsUnsupportedStaticHandler(
            HiddenArrayResponseFallbackSource,
            "TestApp.Container+HiddenHandler");
    }

    /// <summary>
    ///     验证包含不可访问泛型定义的处理器会触发 <c>GF_Cqrs_001</c>，而不是发射反射 <c>MakeGenericType</c> 代码。
    /// </summary>
    [Test]
    public void Reports_GF_Cqrs_001_For_Hidden_Generic_Type_Definitions()
    {
        AssertReportsUnsupportedStaticHandler(
            HiddenGenericEnvelopeResponseSource,
            "TestApp.Container+HiddenHandler");
    }

    /// <summary>
    ///     验证包含不可访问多维数组响应类型的处理器会触发 <c>GF_Cqrs_001</c>。
    /// </summary>
    [Test]
    public void Reports_GF_Cqrs_001_For_Hidden_MultiDimensional_Array_Type_Arguments()
    {
        AssertReportsUnsupportedStaticHandler(
            HiddenMultiDimensionalArrayResponseSource,
            "TestApp.Container+HiddenHandler");
    }

    /// <summary>
    ///     验证包含不可访问交错数组响应类型的处理器会触发 <c>GF_Cqrs_001</c>。
    /// </summary>
    [Test]
    public void Reports_GF_Cqrs_001_For_Hidden_Jagged_Array_Type_Arguments()
    {
        AssertReportsUnsupportedStaticHandler(
            HiddenJaggedArrayResponseSource,
            "TestApp.Container+HiddenHandler");
    }

    /// <summary>
    ///     验证当 handler 合同把 pointer 响应类型放进 CQRS 泛型参数时，
    ///     生成器会保守报告 <c>GF_Cqrs_001</c> 而不是发射不可构造的注册代码。
    /// </summary>
    [Test]
    public void Reports_Compilation_Error_And_Skips_Precise_Registration_For_Hidden_Pointer_Response()
    {
        AssertReportsUnsupportedStaticHandler(
            HiddenPointerResponseCompilationErrorSource,
            "TestApp.Container+HiddenHandler",
            allowUnsafe: true,
            expectedInputErrorId: "CS0306");
    }

    /// <summary>
    ///     验证公开处理器实现不可访问嵌套消息类型时会触发 <c>GF_Cqrs_001</c> 并拒绝发射半成品或反射注册表。
    /// </summary>
    [Test]
    public void Reports_GF_Cqrs_001_When_Public_Handler_Uses_Inaccessible_Message_Type()
    {
        AssertReportsUnsupportedStaticHandler(
            MixedDirectAndPreciseRegistrationsSource,
            "TestApp.Container+MixedHandler");
    }

    /// <summary>
    ///     验证隐藏处理器混合可见与不可访问消息接口时会触发 <c>GF_Cqrs_001</c> 并拒绝生成注册表。
    /// </summary>
    [Test]
    public void Reports_GF_Cqrs_001_When_Hidden_Handler_Mixes_Visible_And_Inaccessible_Interfaces()
    {
        AssertReportsUnsupportedStaticHandler(
            MixedReflectedImplementationAndPreciseRegistrationsSource,
            "TestApp.Container+HiddenMixedHandler");
    }

    /// <summary>
    ///     验证当外部基类暴露的 handler interface 含有不可直接引用的 protected 类型时，
    ///     生成器会报告 <c>GF_Cqrs_001</c>，而不是输出 <c>ResolveReferencedAssemblyType</c> 反射代码。
    /// </summary>
    [Test]
    public void Reports_GF_Cqrs_001_For_Inaccessible_External_Protected_Types()
    {
        var contractsReference = MetadataReferenceTestBuilder.CreateFromSource(
            "Contracts",
            ExternalProtectedTypeContractsSource);
        var dependencyReference = MetadataReferenceTestBuilder.CreateFromSource(
            "Dependency",
            ExternalProtectedTypeDependencySource,
            contractsReference);

        AssertReportsUnsupportedStaticHandler(
            ExternalProtectedTypeLookupSource,
            "TestApp.DerivedHandler",
            additionalReferences: [contractsReference, dependencyReference]);
    }

    /// <summary>
    ///     验证当外部程序集不可访问元素类型以多维数组形式参与 CQRS 合同时，生成器会报告 <c>GF_Cqrs_001</c>。
    /// </summary>
    [Test]
    public void Reports_GF_Cqrs_001_For_Inaccessible_External_MultiDimensional_Array_Elements()
    {
        var contractsReference = MetadataReferenceTestBuilder.CreateFromSource(
            "Contracts",
            ExternalProtectedTypeContractsSource);
        var dependencyReference = MetadataReferenceTestBuilder.CreateFromSource(
            "Dependency",
            ExternalProtectedMultiDimensionalTypeDependencySource,
            contractsReference);

        AssertReportsUnsupportedStaticHandler(
            ExternalProtectedTypeLookupSource,
            "TestApp.DerivedHandler",
            additionalReferences: [contractsReference, dependencyReference]);
    }

    /// <summary>
    ///     验证当外部程序集不可访问泛型定义参与 CQRS 合同时，生成器会报告 <c>GF_Cqrs_001</c>。
    /// </summary>
    [Test]
    public void Reports_GF_Cqrs_001_For_Inaccessible_External_Generic_Definitions_With_Visible_Type_Arguments()
    {
        var contractsReference = MetadataReferenceTestBuilder.CreateFromSource(
            "Contracts",
            ExternalProtectedTypeContractsSource);
        var dependencyReference = MetadataReferenceTestBuilder.CreateFromSource(
            "Dependency",
            ExternalProtectedGenericDefinitionDependencySource,
            contractsReference);

        AssertReportsUnsupportedStaticHandler(
            ExternalProtectedTypeLookupSource,
            "TestApp.DerivedHandler",
            additionalReferences: [contractsReference, dependencyReference]);
    }

    /// <summary>
    ///     验证即使旧测试桩仍定义遗留特性类型，不可静态表示的隐藏处理器仍触发 <c>GF_Cqrs_001</c> 且不发射注册表。
    /// </summary>
    [Test]
    public void Reports_GF_Cqrs_001_For_Hidden_Handler_Even_When_Legacy_Fallback_Stub_Exists()
    {
        AssertReportsUnsupportedStaticHandler(
            LegacyFallbackMarkerHiddenHandlerSource,
            "TestApp.Container+HiddenHandler");
    }

    /// <summary>
    ///     验证不含遗留特性桩的运行时下，隐藏处理器同样触发 <c>GF_Cqrs_001</c> 且不发射反射注册表。
    /// </summary>
    [Test]
    public void Reports_GF_Cqrs_001_For_Hidden_Handler_When_Fallback_Marker_Is_Unavailable()
    {
        AssertReportsUnsupportedStaticHandler(
            FallbackMarkerUnavailableHiddenHandlerSource,
            "TestApp.Container+HiddenHandler");
    }

    /// <summary>
    ///     验证当处理器包含无法静态表示的指针响应类型时，生成器会给出 <c>GF_Cqrs_001</c> 诊断并停止输出注册器。
    /// </summary>
    [Test]
    public void
        Reports_Diagnostic_And_Skips_Registry_When_Fallback_Metadata_Is_Required_But_Runtime_Contract_Lacks_Fallback_Attribute()
    {
        AssertReportsUnsupportedStaticHandler(
            MissingFallbackAttributeDiagnosticSource,
            "TestApp.Container+HiddenHandler",
            allowUnsafe: true,
            expectedInputErrorId: "CS0306");
    }

    /// <summary>
    ///     验证 handler 合同里出现未解析错误类型时，生成器会报告 <c>GF_Cqrs_001</c> 并放弃发射，
    ///     不会发射非法 <c>typeof(MissingResponse)</c> 或反射查找代码。
    /// </summary>
    [Test]
    public void Reports_GF_Cqrs_001_When_Handler_Contract_Contains_Unresolved_Error_Types()
    {
        AssertReportsUnsupportedStaticHandler(
            UnresolvedErrorTypeRuntimeLookupSource,
            "TestApp.BrokenHandler",
            expectedInputErrorId: "CS0246");
    }

    /// <summary>
    ///     验证 handler 响应类型为非法 <see langword="dynamic" /> 时，生成器会报告 <c>GF_Cqrs_001</c> 并放弃发射。
    /// </summary>
    [Test]
    public void Reports_GF_Cqrs_001_When_Handler_Response_Uses_Dynamic()
    {
        AssertReportsUnsupportedStaticHandler(
            DynamicResponseNormalizationSource,
            "TestApp.DynamicHandler",
            expectedInputErrorId: "CS1966");
    }

    /// <summary>
    ///     验证当存在无法静态表示的 handler（例如指针类型响应）时，
    ///     生成器会报告 <c>GF_Cqrs_001</c> 错误并拒绝生成不完整的注册器，而不是发射反射回退元数据。
    /// </summary>
    [Test]
    public void Reports_GF_Cqrs_001_And_Skips_Registry_When_Handlers_Cannot_Be_Represented_Statically()
    {
        var execution = ExecuteGenerator(
            AssemblyLevelFallbackMetadataSource,
            allowUnsafe: true);
        var generatorErrors = execution.GeneratorDiagnostics
            .Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ToArray();
        var diagnostic = generatorErrors.SingleOrDefault(static item =>
            string.Equals(item.Id, "GF_Cqrs_001", StringComparison.Ordinal));

        Assert.Multiple(() =>
        {
            Assert.That(execution.GeneratedSources, Is.Empty);
            Assert.That(diagnostic, Is.Not.Null);
            Assert.That(diagnostic!.GetMessage(), Does.Contain("TestApp.Container+AlphaHandler"));
            Assert.That(diagnostic.GetMessage(), Does.Contain("TestApp.Container+BetaHandler"));
        });
    }

    /// <summary>
    ///     验证当 runtime 暴露 request invoker provider 契约时，生成器会让 generated registry 同时发射
    ///     request invoker 描述符与对应的开放静态 invoker 方法。
    /// </summary>
    [Test]
    public void Emits_Request_Invoker_Provider_Metadata_When_Runtime_Contract_Is_Available()
    {
        var execution = ExecuteGenerator(RequestInvokerProviderSource);
        var inputCompilationErrors = execution.InputCompilationDiagnostics
            .Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ToArray();
        var generatedCompilationErrors = execution.GeneratedCompilationDiagnostics
            .Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ToArray();
        var generatorErrors = execution.GeneratorDiagnostics
            .Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(inputCompilationErrors, Is.Empty);
            Assert.That(generatedCompilationErrors, Is.Empty);
            Assert.That(generatorErrors, Is.Empty);
            Assert.That(execution.GeneratedSources, Has.Length.EqualTo(1));
            Assert.That(execution.GeneratedSources[0].filename, Is.EqualTo("CqrsHandlerRegistry.g.cs"));
            var generatedSource = execution.GeneratedSources[0].content;
            Assert.That(
                generatedSource,
                Does.Contain(
                    "internal sealed class __GFrameworkGeneratedCqrsHandlerRegistry : global::GFramework.Cqrs.ICqrsHandlerRegistry, global::GFramework.Cqrs.ICqrsRequestInvokerProvider, global::GFramework.Cqrs.IEnumeratesCqrsRequestInvokerDescriptors"));
            Assert.That(
                generatedSource,
                Does.Contain(
                    "new global::GFramework.Cqrs.CqrsRequestInvokerDescriptorEntry(typeof(global::TestApp.VisibleRequest), typeof(string),"));
            Assert.That(
                generatedSource,
                Does.Contain(
                    "global::GFramework.Cqrs.CqrsRequestInvokerDescriptor.Create<global::TestApp.VisibleRequest, string>(typeof(global::GFramework.Cqrs.Abstractions.Cqrs.IRequestHandler<global::TestApp.VisibleRequest, string>), InvokeRequestHandler0)"));
            Assert.That(
                generatedSource,
                Does.Contain(
                    "private static global::System.Threading.Tasks.ValueTask<string> InvokeRequestHandler0(object handler, object request, global::System.Threading.CancellationToken cancellationToken)"));
            Assert.That(
                generatedSource,
                Does.Contain(
                    "global::System.Collections.Generic.IReadOnlyList<global::GFramework.Cqrs.CqrsRequestInvokerDescriptorEntry> global::GFramework.Cqrs.IEnumeratesCqrsRequestInvokerDescriptors.GetDescriptors()"));
        });
    }

    /// <summary>
    ///     验证当 request handler 实现类型不可静态访问时，生成器报告 <c>GF_Cqrs_001</c> 并拒绝生成反射注册代码。
    /// </summary>
    [Test]
    public void Reports_GF_Cqrs_001_For_Hidden_Request_Handler_Implementation()
    {
        AssertReportsUnsupportedStaticHandler(
            HiddenImplementationRequestInvokerProviderSource,
            "TestApp.Container+HiddenHandler");
    }

    /// <summary>
    ///     验证当同一轮生成包含顶层与嵌套可访问 request handler 时，
    ///     request invoker provider 会按稳定实现排序生成连续描述符和方法编号。
    /// </summary>
    [Test]
    public void Emits_Request_Invoker_Provider_Metadata_In_Stable_Order_For_TopLevel_And_Nested_Accessible_Handlers()
    {
        var generatedSource = RunGenerator(MixedRequestInvokerProviderSource);

        Assert.Multiple(() =>
        {
            Assert.That(
                generatedSource,
                Does.Contain(
                    "new global::GFramework.Cqrs.CqrsRequestInvokerDescriptorEntry(typeof(global::TestApp.AlphaRequest), typeof(string), global::GFramework.Cqrs.CqrsRequestInvokerDescriptor.Create<global::TestApp.AlphaRequest, string>(typeof(global::GFramework.Cqrs.Abstractions.Cqrs.IRequestHandler<global::TestApp.AlphaRequest, string>), InvokeRequestHandler0))"));
            Assert.That(
                generatedSource,
                Does.Contain(
                    "new global::GFramework.Cqrs.CqrsRequestInvokerDescriptorEntry(typeof(global::TestApp.BetaRequest), typeof(int), global::GFramework.Cqrs.CqrsRequestInvokerDescriptor.Create<global::TestApp.BetaRequest, int>(typeof(global::GFramework.Cqrs.Abstractions.Cqrs.IRequestHandler<global::TestApp.BetaRequest, int>), InvokeRequestHandler1))"));
            Assert.That(
                generatedSource,
                Does.Contain(
                    "private static global::System.Threading.Tasks.ValueTask<string> InvokeRequestHandler0(object handler, object request, global::System.Threading.CancellationToken cancellationToken)"));
            Assert.That(
                generatedSource,
                Does.Contain(
                    "private static global::System.Threading.Tasks.ValueTask<int> InvokeRequestHandler1(object handler, object request, global::System.Threading.CancellationToken cancellationToken)"));
            Assert.That(
                generatedSource,
                Does.Contain(
                    "var typedHandler = (global::GFramework.Cqrs.Abstractions.Cqrs.IRequestHandler<global::TestApp.BetaRequest, int>)handler;"));
        });
    }

    /// <summary>
    ///     验证当 runtime 缺少 <c>ICqrsRequestInvokerProvider</c> 时，
    ///     生成器会整体跳过 request invoker provider 元数据发射，而不是输出半套 descriptor 成员。
    /// </summary>
    [Test]
    public void Does_Not_Emit_Request_Invoker_Provider_Metadata_When_Runtime_Lacks_Request_Provider_Interface()
    {
        var generatedSource = RunGenerator(RemoveBlock(
            RequestInvokerProviderSource,
            "public interface ICqrsRequestInvokerProvider",
            "public interface IEnumeratesCqrsRequestInvokerDescriptors"));

        Assert.Multiple(() =>
        {
            Assert.That(
                generatedSource,
                Does.Contain(
                    "internal sealed class __GFrameworkGeneratedCqrsHandlerRegistry : global::GFramework.Cqrs.ICqrsHandlerRegistry"));
            Assert.That(generatedSource, Does.Not.Contain("ICqrsRequestInvokerProvider"));
            Assert.That(generatedSource, Does.Not.Contain("IEnumeratesCqrsRequestInvokerDescriptors"));
            Assert.That(generatedSource, Does.Not.Contain("CqrsRequestInvokerDescriptorEntry("));
            Assert.That(generatedSource, Does.Not.Contain("InvokeRequestHandler0"));
        });
    }

    /// <summary>
    ///     验证当 runtime 缺少 <c>IEnumeratesCqrsRequestInvokerDescriptors</c> 时，
    ///     生成器不会只发射 request provider 的部分成员，而是整体保持不生成 provider 元数据。
    /// </summary>
    [Test]
    public void Does_Not_Emit_Request_Invoker_Provider_Metadata_When_Runtime_Lacks_Request_Descriptor_Enumerator()
    {
        var generatedSource = RunGenerator(RemoveBlock(
            RequestInvokerProviderSource,
            "public interface IEnumeratesCqrsRequestInvokerDescriptors",
            "public sealed class CqrsRequestInvokerDescriptor"));

        Assert.Multiple(() =>
        {
            Assert.That(
                generatedSource,
                Does.Contain(
                    "internal sealed class __GFrameworkGeneratedCqrsHandlerRegistry : global::GFramework.Cqrs.ICqrsHandlerRegistry"));
            Assert.That(generatedSource, Does.Not.Contain("ICqrsRequestInvokerProvider"));
            Assert.That(generatedSource, Does.Not.Contain("IEnumeratesCqrsRequestInvokerDescriptors"));
            Assert.That(generatedSource, Does.Not.Contain("CqrsRequestInvokerDescriptorEntry("));
            Assert.That(generatedSource, Does.Not.Contain("InvokeRequestHandler0"));
        });
    }

    /// <summary>
    ///     验证当 runtime 缺少 <c>CqrsRequestInvokerDescriptor</c> 时，
    ///     生成器不会继续发射依赖描述符类型的 request provider 元数据。
    /// </summary>
    [Test]
    public void Does_Not_Emit_Request_Invoker_Provider_Metadata_When_Runtime_Lacks_Request_Descriptor_Type()
    {
        var source = RenameTypeIdentifier(
            RequestInvokerProviderSource,
            "CqrsRequestInvokerDescriptor",
            "MissingCqrsRequestInvokerDescriptor");
        var generatedSource = RunGenerator(source);

        Assert.Multiple(() =>
        {
            Assert.That(
                generatedSource,
                Does.Contain(
                    "internal sealed class __GFrameworkGeneratedCqrsHandlerRegistry : global::GFramework.Cqrs.ICqrsHandlerRegistry"));
            Assert.That(generatedSource, Does.Not.Contain("ICqrsRequestInvokerProvider"));
            Assert.That(generatedSource, Does.Not.Contain("IEnumeratesCqrsRequestInvokerDescriptors"));
            Assert.That(generatedSource, Does.Not.Contain("CqrsRequestInvokerDescriptorEntry("));
            Assert.That(generatedSource, Does.Not.Contain("InvokeRequestHandler0"));
        });
    }

    /// <summary>
    ///     验证当 runtime 缺少 <c>CqrsRequestInvokerDescriptorEntry</c> 时，
    ///     生成器不会继续保留 request provider 的枚举接口或静态 invoker 元数据。
    /// </summary>
    [Test]
    public void Does_Not_Emit_Request_Invoker_Provider_Metadata_When_Runtime_Lacks_Request_Descriptor_Entry_Type()
    {
        var source = RenameTypeIdentifier(
            RequestInvokerProviderSource,
            "CqrsRequestInvokerDescriptorEntry",
            "MissingCqrsRequestInvokerDescriptorEntry");
        var generatedSource = RunGenerator(source);

        Assert.Multiple(() =>
        {
            Assert.That(
                generatedSource,
                Does.Contain(
                    "internal sealed class __GFrameworkGeneratedCqrsHandlerRegistry : global::GFramework.Cqrs.ICqrsHandlerRegistry"));
            Assert.That(generatedSource, Does.Not.Contain("ICqrsRequestInvokerProvider"));
            Assert.That(generatedSource, Does.Not.Contain("IEnumeratesCqrsRequestInvokerDescriptors"));
            Assert.That(generatedSource, Does.Not.Contain("CqrsRequestInvokerDescriptorEntry("));
            Assert.That(generatedSource, Does.Not.Contain("InvokeRequestHandler0"));
        });
    }

    /// <summary>
    ///     验证当 request handler 引用不可访问的请求/响应类型时，
    ///     生成器会报告 <c>GF_Cqrs_001</c> 并跳过发射，避免注册缺少调用描述符的处理器。
    /// </summary>
    [Test]
    public void Reports_GF_Cqrs_001_For_Inaccessible_Request_Message_Types()
    {
        AssertReportsUnsupportedStaticHandler(
            PreciseReflectedRequestInvokerProviderBoundarySource,
            "TestApp.Container+HiddenHandler");
    }

    /// <summary>
    ///     验证当 runtime 暴露 stream invoker provider 契约时，生成器会让 generated registry 同时发射
    ///     stream invoker 描述符与对应的开放静态 invoker 方法。
    /// </summary>
    [Test]
    public void Emits_Stream_Invoker_Provider_Metadata_When_Runtime_Contract_Is_Available()
    {
        var execution = ExecuteGenerator(StreamInvokerProviderSource);
        var inputCompilationErrors = execution.InputCompilationDiagnostics
            .Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ToArray();
        var generatedCompilationErrors = execution.GeneratedCompilationDiagnostics
            .Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ToArray();
        var generatorErrors = execution.GeneratorDiagnostics
            .Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(inputCompilationErrors, Is.Empty);
            Assert.That(generatedCompilationErrors, Is.Empty);
            Assert.That(generatorErrors, Is.Empty);
            Assert.That(execution.GeneratedSources, Has.Length.EqualTo(1));
            Assert.That(execution.GeneratedSources[0].filename, Is.EqualTo("CqrsHandlerRegistry.g.cs"));
            var generatedSource = execution.GeneratedSources[0].content;
            Assert.That(
                generatedSource,
                Does.Contain(
                    "internal sealed class __GFrameworkGeneratedCqrsHandlerRegistry : global::GFramework.Cqrs.ICqrsHandlerRegistry, global::GFramework.Cqrs.ICqrsStreamInvokerProvider, global::GFramework.Cqrs.IEnumeratesCqrsStreamInvokerDescriptors"));
            Assert.That(
                generatedSource,
                Does.Contain(
                    "new global::GFramework.Cqrs.CqrsStreamInvokerDescriptorEntry(typeof(global::TestApp.VisibleStream), typeof(int),"));
            Assert.That(
                generatedSource,
                Does.Contain(
                    "global::GFramework.Cqrs.CqrsStreamInvokerDescriptor.Create<global::TestApp.VisibleStream, int>(typeof(global::GFramework.Cqrs.Abstractions.Cqrs.IStreamRequestHandler<global::TestApp.VisibleStream, int>), InvokeStreamHandler0)"));
            Assert.That(
                generatedSource,
                Does.Contain(
                    "public bool TryGetDescriptor(global::System.Type requestType, global::System.Type responseType, out global::GFramework.Cqrs.CqrsStreamInvokerDescriptor? descriptor)"));
            Assert.That(
                generatedSource,
                Does.Contain(
                    "private static global::System.Collections.Generic.IAsyncEnumerable<int> InvokeStreamHandler0(object handler, object request, global::System.Threading.CancellationToken cancellationToken)"));
            Assert.That(
                generatedSource,
                Does.Contain(
                    "var typedHandler = (global::GFramework.Cqrs.Abstractions.Cqrs.IStreamRequestHandler<global::TestApp.VisibleStream, int>)handler;"));
            Assert.That(
                generatedSource,
                Does.Contain("return typedHandler.Handle(typedRequest, cancellationToken);"));
            Assert.That(
                generatedSource,
                Does.Contain(
                    "global::System.Collections.Generic.IReadOnlyList<global::GFramework.Cqrs.CqrsStreamInvokerDescriptorEntry> global::GFramework.Cqrs.IEnumeratesCqrsStreamInvokerDescriptors.GetDescriptors()"));
        });
    }

    /// <summary>
    ///     验证当 stream handler 实现类型不可静态访问时，生成器报告 <c>GF_Cqrs_001</c> 并拒绝生成反射注册代码。
    /// </summary>
    [Test]
    public void Reports_GF_Cqrs_001_For_Hidden_Stream_Handler_Implementation()
    {
        AssertReportsUnsupportedStaticHandler(
            HiddenImplementationStreamInvokerProviderSource,
            "TestApp.Container+HiddenHandler");
    }

    /// <summary>
    ///     验证当同一轮生成包含顶层与嵌套可访问 stream handler 时，
    ///     stream invoker provider 会按稳定实现排序生成连续描述符和方法编号。
    /// </summary>
    [Test]
    public void Emits_Stream_Invoker_Provider_Metadata_In_Stable_Order_For_TopLevel_And_Nested_Accessible_Handlers()
    {
        var generatedSource = RunGenerator(MixedStreamInvokerProviderSource);

        Assert.Multiple(() =>
        {
            Assert.That(
                generatedSource,
                Does.Contain(
                    "new global::GFramework.Cqrs.CqrsStreamInvokerDescriptorEntry(typeof(global::TestApp.AlphaStream), typeof(int), global::GFramework.Cqrs.CqrsStreamInvokerDescriptor.Create<global::TestApp.AlphaStream, int>(typeof(global::GFramework.Cqrs.Abstractions.Cqrs.IStreamRequestHandler<global::TestApp.AlphaStream, int>), InvokeStreamHandler0))"));
            Assert.That(
                generatedSource,
                Does.Contain(
                    "new global::GFramework.Cqrs.CqrsStreamInvokerDescriptorEntry(typeof(global::TestApp.BetaStream), typeof(string), global::GFramework.Cqrs.CqrsStreamInvokerDescriptor.Create<global::TestApp.BetaStream, string>(typeof(global::GFramework.Cqrs.Abstractions.Cqrs.IStreamRequestHandler<global::TestApp.BetaStream, string>), InvokeStreamHandler1))"));
            Assert.That(
                generatedSource,
                Does.Contain(
                    "private static global::System.Collections.Generic.IAsyncEnumerable<int> InvokeStreamHandler0(object handler, object request, global::System.Threading.CancellationToken cancellationToken)"));
            Assert.That(
                generatedSource,
                Does.Contain(
                    "private static global::System.Collections.Generic.IAsyncEnumerable<string> InvokeStreamHandler1(object handler, object request, global::System.Threading.CancellationToken cancellationToken)"));
            Assert.That(
                generatedSource,
                Does.Contain(
                    "var typedHandler = (global::GFramework.Cqrs.Abstractions.Cqrs.IStreamRequestHandler<global::TestApp.BetaStream, string>)handler;"));
        });
    }

    /// <summary>
    ///     验证当 runtime 缺少 <c>ICqrsStreamInvokerProvider</c> 时，
    ///     生成器会整体跳过 stream invoker provider 元数据发射，而不是保留孤立的 descriptor 成员。
    /// </summary>
    [Test]
    public void Does_Not_Emit_Stream_Invoker_Provider_Metadata_When_Runtime_Lacks_Stream_Provider_Interface()
    {
        var generatedSource = RunGenerator(RemoveBlock(
            StreamInvokerProviderSource,
            "public interface ICqrsStreamInvokerProvider",
            "public interface IEnumeratesCqrsStreamInvokerDescriptors"));

        Assert.Multiple(() =>
        {
            Assert.That(
                generatedSource,
                Does.Contain(
                    "internal sealed class __GFrameworkGeneratedCqrsHandlerRegistry : global::GFramework.Cqrs.ICqrsHandlerRegistry"));
            Assert.That(generatedSource, Does.Not.Contain("ICqrsStreamInvokerProvider"));
            Assert.That(generatedSource, Does.Not.Contain("IEnumeratesCqrsStreamInvokerDescriptors"));
            Assert.That(generatedSource, Does.Not.Contain("CqrsStreamInvokerDescriptorEntry("));
            Assert.That(generatedSource, Does.Not.Contain("InvokeStreamHandler0"));
        });
    }

    /// <summary>
    ///     验证当 runtime 缺少 <c>IEnumeratesCqrsStreamInvokerDescriptors</c> 时，
    ///     生成器不会只发射 stream provider 的局部成员，而是整体保持不生成 provider 元数据。
    /// </summary>
    [Test]
    public void Does_Not_Emit_Stream_Invoker_Provider_Metadata_When_Runtime_Lacks_Stream_Descriptor_Enumerator()
    {
        var generatedSource = RunGenerator(RemoveBlock(
            StreamInvokerProviderSource,
            "public interface IEnumeratesCqrsStreamInvokerDescriptors",
            "public sealed class CqrsStreamInvokerDescriptor"));

        Assert.Multiple(() =>
        {
            Assert.That(
                generatedSource,
                Does.Contain(
                    "internal sealed class __GFrameworkGeneratedCqrsHandlerRegistry : global::GFramework.Cqrs.ICqrsHandlerRegistry"));
            Assert.That(generatedSource, Does.Not.Contain("ICqrsStreamInvokerProvider"));
            Assert.That(generatedSource, Does.Not.Contain("IEnumeratesCqrsStreamInvokerDescriptors"));
            Assert.That(generatedSource, Does.Not.Contain("CqrsStreamInvokerDescriptorEntry("));
            Assert.That(generatedSource, Does.Not.Contain("InvokeStreamHandler0"));
        });
    }

    /// <summary>
    ///     验证当 runtime 缺少 <c>CqrsStreamInvokerDescriptor</c> 时，
    ///     生成器不会继续发射依赖描述符类型的 stream provider 元数据。
    /// </summary>
    [Test]
    public void Does_Not_Emit_Stream_Invoker_Provider_Metadata_When_Runtime_Lacks_Stream_Descriptor_Type()
    {
        var source = RenameTypeIdentifier(
            StreamInvokerProviderSource,
            "CqrsStreamInvokerDescriptor",
            "MissingCqrsStreamInvokerDescriptor");
        var generatedSource = RunGenerator(source);

        Assert.Multiple(() =>
        {
            Assert.That(
                generatedSource,
                Does.Contain(
                    "internal sealed class __GFrameworkGeneratedCqrsHandlerRegistry : global::GFramework.Cqrs.ICqrsHandlerRegistry"));
            Assert.That(generatedSource, Does.Not.Contain("ICqrsStreamInvokerProvider"));
            Assert.That(generatedSource, Does.Not.Contain("IEnumeratesCqrsStreamInvokerDescriptors"));
            Assert.That(generatedSource, Does.Not.Contain("CqrsStreamInvokerDescriptorEntry("));
            Assert.That(generatedSource, Does.Not.Contain("InvokeStreamHandler0"));
        });
    }

    /// <summary>
    ///     验证当 runtime 缺少 <c>CqrsStreamInvokerDescriptorEntry</c> 时，
    ///     生成器不会继续保留 stream provider 的枚举接口或静态 invoker 元数据。
    /// </summary>
    [Test]
    public void Does_Not_Emit_Stream_Invoker_Provider_Metadata_When_Runtime_Lacks_Stream_Descriptor_Entry_Type()
    {
        var source = RenameTypeIdentifier(
            StreamInvokerProviderSource,
            "CqrsStreamInvokerDescriptorEntry",
            "MissingCqrsStreamInvokerDescriptorEntry");
        var generatedSource = RunGenerator(source);

        Assert.Multiple(() =>
        {
            Assert.That(
                generatedSource,
                Does.Contain(
                    "internal sealed class __GFrameworkGeneratedCqrsHandlerRegistry : global::GFramework.Cqrs.ICqrsHandlerRegistry"));
            Assert.That(generatedSource, Does.Not.Contain("ICqrsStreamInvokerProvider"));
            Assert.That(generatedSource, Does.Not.Contain("IEnumeratesCqrsStreamInvokerDescriptors"));
            Assert.That(generatedSource, Does.Not.Contain("CqrsStreamInvokerDescriptorEntry("));
            Assert.That(generatedSource, Does.Not.Contain("InvokeStreamHandler0"));
        });
    }

    /// <summary>
    ///     验证当 stream handler 引用不可访问的请求/响应类型时，
    ///     生成器会报告 <c>GF_Cqrs_001</c> 并跳过发射，避免注册缺少调用描述符的处理器。
    /// </summary>
    [Test]
    public void Reports_GF_Cqrs_001_For_Inaccessible_Stream_Message_Types()
    {
        AssertReportsUnsupportedStaticHandler(
            PreciseReflectedStreamInvokerProviderBoundarySource,
            "TestApp.Container+HiddenHandler");
    }

    /// <summary>
    ///     断言生成器对无法静态表示的 handler 报告 <c>GF_Cqrs_001</c> 错误且不发射任何源码。
    /// </summary>
    private static void AssertReportsUnsupportedStaticHandler(
        string source,
        string expectedHandlerMetadataName,
        bool allowUnsafe = false,
        string? expectedInputErrorId = null,
        params MetadataReference[] additionalReferences)
    {
        var execution = ExecuteGenerator(
            source,
            allowUnsafe: allowUnsafe,
            additionalReferences: additionalReferences);
        var inputCompilationErrors = execution.InputCompilationDiagnostics
            .Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ToArray();
        var generatedCompilationErrors = execution.GeneratedCompilationDiagnostics
            .Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ToArray();
        var generatorErrors = execution.GeneratorDiagnostics
            .Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ToArray();
        var diagnostic = generatorErrors.SingleOrDefault(static item =>
            string.Equals(item.Id, "GF_Cqrs_001", StringComparison.Ordinal));

        Assert.Multiple(() =>
        {
            if (expectedInputErrorId is null)
            {
                Assert.That(inputCompilationErrors, Is.Empty);
            }
            else
            {
                Assert.That(
                    inputCompilationErrors.Select(static item => item.Id),
                    Does.Contain(expectedInputErrorId));
            }

            Assert.That(generatedCompilationErrors, Is.Empty);
            Assert.That(execution.GeneratedSources, Is.Empty);
            Assert.That(diagnostic, Is.Not.Null);
            Assert.That(diagnostic!.GetMessage(), Does.Contain(expectedHandlerMetadataName));
            Assert.That(diagnostic.GetMessage(), Does.Contain("without reflection fallback"));
        });
    }

    /// <summary>
    ///     验证日志字符串转义会覆盖换行、反斜杠和双引号，避免生成代码中的字符串字面量被意外截断。
    /// </summary>
    [Test]
    public void Escape_String_Literal_Handles_Control_Characters()
    {
        var method = typeof(CqrsHandlerRegistryGenerator).GetMethod(
            "EscapeStringLiteral",
            BindingFlags.NonPublic | BindingFlags.Static);

        Assert.That(method, Is.Not.Null);

        const string input = "line1\r\nline2\\\"";
        const string expected = "line1\\r\\nline2\\\\\\\"";
        var escaped = method!.Invoke(null, [input]) as string;

        Assert.That(escaped, Is.EqualTo(expected));
    }

    /// <summary>
    ///     运行 CQRS handler registry generator，并返回单个生成文件的源码文本。
    /// </summary>
    private static string RunGenerator(
        string source,
        params MetadataReference[] additionalReferences)
    {
        var execution = ExecuteGenerator(
            source,
            allowUnsafe: false,
            additionalReferences: additionalReferences);
        var generatorErrors = execution.GeneratorDiagnostics
            .Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ToArray();
        Assert.That(
            generatorErrors,
            Is.Empty,
            () =>
                $"执行生成器时出现错误:{Environment.NewLine}{string.Join(Environment.NewLine, generatorErrors.Select(static diagnostic => diagnostic.ToString()))}");
        var compilationErrors = execution.CompilationDiagnostics
            .Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ToArray();
        Assert.That(
            compilationErrors,
            Is.Empty,
            () =>
                $"编译生成的代码时出现错误:{Environment.NewLine}{string.Join(Environment.NewLine, compilationErrors.Select(static diagnostic => diagnostic.ToString()))}");
        Assert.That(execution.GeneratedSources, Has.Length.EqualTo(1));

        return execution.GeneratedSources[0].content;
    }

    /// <summary>
    ///     从测试输入源码中移除两个稳定标记之间的整段合同定义，
    ///     避免回归用例依赖三引号字符串中的精确缩进。
    /// </summary>
    /// <param name="source">原始测试源码。</param>
    /// <param name="startMarker">待移除代码块的起始标记。</param>
    /// <param name="endMarker">待移除代码块之后紧邻的下一个稳定标记。</param>
    /// <returns>移除指定代码块后的新源码。</returns>
    private static string RemoveBlock(string source, string startMarker, string endMarker)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(startMarker);
        ArgumentNullException.ThrowIfNull(endMarker);

        var startIndex = source.IndexOf(startMarker, StringComparison.Ordinal);
        if (startIndex < 0)
        {
            throw new InvalidOperationException("The requested start marker was not found in the generator test input.");
        }

        var endIndex = source.IndexOf(endMarker, startIndex, StringComparison.Ordinal);
        if (endIndex < 0)
        {
            throw new InvalidOperationException("The requested end marker was not found in the generator test input.");
        }

        return source.Remove(startIndex, endIndex - startIndex);
    }

    /// <summary>
    ///     仅按完整类型标识符重命名测试输入中的合同类型，避免误伤共享前缀的其他类型名。
    /// </summary>
    /// <param name="source">原始测试源码。</param>
    /// <param name="originalTypeName">原始合同类型名。</param>
    /// <param name="replacementTypeName">替换后的占位类型名。</param>
    /// <returns>完成精确类型重命名后的源码。</returns>
    private static string RenameTypeIdentifier(string source, string originalTypeName, string replacementTypeName)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(originalTypeName);
        ArgumentNullException.ThrowIfNull(replacementTypeName);

        var result = new System.Text.StringBuilder(source.Length);
        var currentIndex = 0;

        while (currentIndex < source.Length)
        {
            var matchIndex = source.IndexOf(originalTypeName, currentIndex, StringComparison.Ordinal);
            if (matchIndex < 0)
            {
                result.Append(source, currentIndex, source.Length - currentIndex);
                break;
            }

            result.Append(source, currentIndex, matchIndex - currentIndex);

            if (IsIdentifierBoundary(source, matchIndex - 1) &&
                IsIdentifierBoundary(source, matchIndex + originalTypeName.Length))
            {
                result.Append(replacementTypeName);
            }
            else
            {
                result.Append(originalTypeName);
            }

            currentIndex = matchIndex + originalTypeName.Length;
        }

        return result.ToString();
    }

    /// <summary>
    ///     判断给定位置是否位于 C# 标识符边界，用于避免把共享前缀的其他类型名一并改写。
    /// </summary>
    /// <param name="source">待检查的完整源码。</param>
    /// <param name="index">边界位置；允许落在字符串两端之外。</param>
    /// <returns>若当前位置不在标识符内部，则返回 <see langword="true" />。</returns>
    private static bool IsIdentifierBoundary(string source, int index)
    {
        if (index < 0 || index >= source.Length)
        {
            return true;
        }

        var character = source[index];
        return !char.IsLetterOrDigit(character) && character != '_';
    }

    /// <summary>
    ///     替换指定测试类型紧邻的 <c>AttributeUsage</c> 声明，用于构造 runtime contract 的 attribute usage 变体。
    /// </summary>
    /// <param name="source">原始测试源码。</param>
    /// <param name="typeName">需要定位的类型名。</param>
    /// <param name="replacementAttributeUsage">替换后的完整 <c>AttributeUsage</c> 声明。</param>
    /// <returns>完成 attribute usage 替换后的源码。</returns>
    private static string ReplaceAttributeUsageForType(
        string source,
        string typeName,
        string replacementAttributeUsage)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(typeName);
        ArgumentNullException.ThrowIfNull(replacementAttributeUsage);

        var typeIndex = source.IndexOf($"public sealed class {typeName}", StringComparison.Ordinal);
        if (typeIndex < 0)
        {
            throw new InvalidOperationException("The requested type declaration was not found in the generator test input.");
        }

        const string attributeUsagePrefix = "[AttributeUsage(";
        var attributeUsageStartIndex = source.LastIndexOf(attributeUsagePrefix, typeIndex, StringComparison.Ordinal);
        if (attributeUsageStartIndex < 0)
        {
            throw new InvalidOperationException("The requested AttributeUsage declaration was not found in the generator test input.");
        }

        var attributeUsageEndIndex = source.IndexOf(']', attributeUsageStartIndex);
        if (attributeUsageEndIndex < 0 || attributeUsageEndIndex > typeIndex)
        {
            throw new InvalidOperationException("The requested AttributeUsage declaration is malformed.");
        }

        return source.Remove(
                attributeUsageStartIndex,
                attributeUsageEndIndex - attributeUsageStartIndex + 1)
            .Insert(attributeUsageStartIndex, replacementAttributeUsage);
    }

    /// <summary>
    ///     统计生成源码中某个固定片段的出现次数，用于锁定程序集级 fallback 特性的发射个数。
    /// </summary>
    /// <param name="text">待统计的完整生成源码。</param>
    /// <param name="value">需要计数的固定片段。</param>
    /// <returns><paramref name="value" /> 在 <paramref name="text" /> 中出现的次数。</returns>
    private static int CountOccurrences(string text, string value)
    {
        if (string.IsNullOrEmpty(value))
            throw new ArgumentException("The search value must not be null or empty.", nameof(value));

        var count = 0;
        var startIndex = 0;

        while (true)
        {
            var nextIndex = text.IndexOf(value, startIndex, global::System.StringComparison.Ordinal);
            if (nextIndex < 0)
                return count;

            count++;
            startIndex = nextIndex + value.Length;
        }
    }

    /// <summary>
    ///     运行 CQRS handler registry generator，并返回生成输出及相关诊断。
    /// </summary>
    /// <param name="source">输入源码。</param>
    /// <param name="allowUnsafe">
    ///     是否允许测试编译包含 <see langword="unsafe" /> 代码。
    ///     某些回归用例会故意构造带指针类型的非法 handler 合同，以覆盖 fallback 防御分支，此时需要启用该选项避免把缺少
    ///     <see langword="unsafe" /> 编译上下文的错误与目标生成器行为混淆。
    /// </param>
    /// <param name="additionalReferences">附加元数据引用，用于构造跨程序集场景。</param>
    /// <returns>包含生成源、生成器诊断和更新后编译诊断的执行结果。</returns>
    private static GeneratorExecutionResult ExecuteGenerator(
        string source,
        bool allowUnsafe = false,
        params MetadataReference[] additionalReferences)
    {
        var syntaxTree = CSharpSyntaxTree.ParseText(source);
        var compilation = CSharpCompilation.Create(
            "TestProject",
            [syntaxTree],
            MetadataReferenceTestBuilder.GetRuntimeMetadataReferences().AddRange(additionalReferences),
            new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                allowUnsafe: allowUnsafe));

        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: [new CqrsHandlerRegistryGenerator().AsSourceGenerator()],
            parseOptions: (CSharpParseOptions)syntaxTree.Options);
        driver = driver.RunGeneratorsAndUpdateCompilation(
            compilation,
            out var updatedCompilation,
            out var generatorDiagnostics);

        var runResult = driver.GetRunResult();
        Assert.That(runResult.Results, Has.Length.EqualTo(1));
        var generatedSyntaxTrees = runResult.Results[0].GeneratedSources
            .Select(static sourceResult => sourceResult.SyntaxTree)
            .ToHashSet();
        var generatedSources = runResult.Results[0].GeneratedSources
            .Select(static sourceResult =>
                (filename: sourceResult.HintName, content: sourceResult.SourceText.ToString()))
            .ToArray();
        var compilationDiagnostics = updatedCompilation.GetDiagnostics().ToArray();
        var inputCompilationDiagnostics = compilationDiagnostics
            .Where(diagnostic =>
                diagnostic.Location.SourceTree is null ||
                !generatedSyntaxTrees.Contains(diagnostic.Location.SourceTree))
            .ToArray();
        var generatedCompilationDiagnostics = compilationDiagnostics
            .Where(diagnostic =>
                diagnostic.Location.SourceTree is not null &&
                generatedSyntaxTrees.Contains(diagnostic.Location.SourceTree))
            .ToArray();
        return new GeneratorExecutionResult(
            generatedSources,
            [.. generatorDiagnostics],
            compilationDiagnostics,
            inputCompilationDiagnostics,
            generatedCompilationDiagnostics);
    }

    /// <summary>
    ///     封装 CQRS handler registry generator 的单次执行结果。
    /// </summary>
    /// <param name="GeneratedSources">本轮生成产生的源文件集合。</param>
    /// <param name="GeneratorDiagnostics">生成器自身报告的诊断集合。</param>
    /// <param name="CompilationDiagnostics">将生成结果并回编译后的完整编译诊断集合。</param>
    /// <param name="InputCompilationDiagnostics">仅来自输入源文件的编译诊断集合。</param>
    /// <param name="GeneratedCompilationDiagnostics">仅来自生成源文件的编译诊断集合。</param>
    private sealed record GeneratorExecutionResult(
        (string filename, string content)[] GeneratedSources,
        Diagnostic[] GeneratorDiagnostics,
        Diagnostic[] CompilationDiagnostics,
        Diagnostic[] InputCompilationDiagnostics,
        Diagnostic[] GeneratedCompilationDiagnostics);
}
