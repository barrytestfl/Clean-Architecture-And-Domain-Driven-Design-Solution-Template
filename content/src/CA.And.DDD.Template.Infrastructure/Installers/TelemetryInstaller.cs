using CA.And.DDD.Template.Infrastructure.Settings;
using CA.And.DDD.Template.Infrastructure.Metrics;
using CA.And.DDD.Template.Infrastructure.HealthChecks;
using CA.And.DDD.Template.Infrastructure.Middleware;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using StackExchange.Redis;


namespace CA.And.DDD.Template.Infrastructure.Installers
{
    public static class TelemetryInstaller
    {
        public static void InstallTelemetry(this WebApplicationBuilder builder, IConfiguration configuration, ConnectionMultiplexer redisConnection)
        {
            var telemetrySettings = builder.Configuration.GetSection(nameof(AppSettings)).Get<AppSettings>().Telemetry;
            var url = $"{telemetrySettings.Host}:{telemetrySettings.Port}";

            // Register custom metrics service
            builder.Services.AddSingleton<ApplicationMetrics>();

            // Register health checks with metrics integration
            builder.Services.AddHealthChecks()
                .AddCheck<ApplicationHealthCheck>("application")
                .AddCheck<DatabaseHealthCheck>("database")
                .AddCheck<RedisHealthCheck>("redis")
                .AddCheck<MemoryHealthCheck>("memory")
                .AddSqlServer(builder.Configuration.GetConnectionString("DefaultConnection") ?? string.Empty, name: "sql-server")
                .AddRedis(redisConnection, name: "redis-connection");

            // Add health checks UI for monitoring dashboard
            builder.Services.AddHealthChecksUI(opt =>
            {
                opt.SetEvaluationTimeInSeconds(30); // Check every 30 seconds
                opt.MaximumHistoryEntriesPerEndpoint(50);
                opt.SetApiMaxActiveRequests(2);
                opt.AddHealthCheckEndpoint("Application Health", "/health");
            }).AddInMemoryStorage();

            builder.Services.AddOpenTelemetry()
                .ConfigureResource(resource => resource
                    .AddService(telemetrySettings.Name, serviceInstanceId: Environment.MachineName)
                    .AddAttributes(new Dictionary<string, object>
                    {
                        ["service.namespace"] = "CA.And.DDD.Template",
                        ["service.instance.id"] = Environment.MachineName,
                        ["deployment.environment"] = builder.Environment.EnvironmentName
                    }))
                .WithMetrics(metrics =>
                {
                    metrics
                        // Built-in instrumentations
                        .AddAspNetCoreInstrumentation()
                        .AddHttpClientInstrumentation()
                        .AddRuntimeInstrumentation()
                        .AddProcessInstrumentation()
                        
                        // Custom application metrics
                        .AddMeter("CA.And.DDD.Template.Application")
                        
                        // System metrics
                        .AddMeter("System.Runtime")
                        .AddMeter("Microsoft.AspNetCore.Hosting")
                        .AddMeter("Microsoft.AspNetCore.Server.Kestrel");

                    // Configure metric readers
                    if (builder.Environment.IsDevelopment())
                    {
                        metrics.AddConsoleExporter();
                    }

                    metrics.AddOtlpExporter(options =>
                    {
                        if (!string.IsNullOrEmpty(url))
                        {
                            options.Endpoint = new Uri(url);
                        }
                    });
                })
                .WithTracing(tracing =>
                {
                    tracing
                        .AddAspNetCoreInstrumentation(options =>
                        {
                            options.RecordException = true;
                            options.EnrichWithHttpRequest = (activity, request) =>
                            {
                                activity.SetTag("http.user_agent", request.Headers.UserAgent.ToString());
                                activity.SetTag("http.client_ip", GetClientIpAddress(request));
                            };
                            options.EnrichWithHttpResponse = (activity, response) =>
                            {
                                activity.SetTag("http.response.status_code", response.StatusCode);
                            };
                        })
                        .AddHttpClientInstrumentation(options =>
                        {
                            options.RecordException = true;
                            options.EnrichWithHttpRequestMessage = (activity, request) =>
                            {
                                activity.SetTag("http.request.method", request.Method.Method);
                            };
                        })
                        .AddRedisInstrumentation(redisConnection, opt => 
                        {
                            opt.FlushInterval = TimeSpan.FromSeconds(1);
                            opt.SetVerboseDatabaseStatements = true;
                        })
                        .AddEntityFrameworkCoreInstrumentation(options =>
                        {
                            options.SetDbStatementForText = true;
                            options.SetDbStatementForStoredProcedure = true;
                            options.RecordException = true;
                            options.EnrichWithIDbCommand = (activity, command) =>
                            {
                                var stateDisplayName = $"{command.CommandType} {command.CommandText} Database: {command.Connection?.Database}";
                                activity.DisplayName = stateDisplayName;
                                activity.SetTag("db.name", stateDisplayName);
                                activity.SetTag("db.connection_string", command.Connection?.ConnectionString);
                            };
                        });

                    tracing.AddOtlpExporter(options =>
                    {
                        if (!string.IsNullOrWhiteSpace(url))
                        {
                            options.Endpoint = new Uri(url);
                        }
                    });
                });

            builder.Logging.AddOpenTelemetry(logging =>
            {
                logging.IncludeFormattedMessage = true;
                logging.IncludeScopes = true;
                logging.ParseStateValues = true;
                
                if (!string.IsNullOrEmpty(url))
                {
                    logging.AddOtlpExporter(options => 
                    {
                        options.Endpoint = new Uri(url);
                    });
                }
            });
        }

        public static void UseMetricsMiddleware(this WebApplication app)
        {
            app.UseMiddleware<MetricsMiddleware>();
        }

        public static void UseHealthCheckEndpoints(this WebApplication app)
        {
            app.MapHealthChecks("/health", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
            {
                ResponseWriter = async (context, report) =>
                {
                    context.Response.ContentType = "application/json";
                    var response = new
                    {
                        status = report.Status.ToString(),
                        checks = report.Entries.Select(x => new
                        {
                            name = x.Key,
                            status = x.Value.Status.ToString(),
                            exception = x.Value.Exception?.Message,
                            duration = x.Value.Duration.TotalMilliseconds,
                            data = x.Value.Data
                        }),
                        duration = report.TotalDuration.TotalMilliseconds
                    };
                    await context.Response.WriteAsync(System.Text.Json.JsonSerializer.Serialize(response));
                }
            });

            app.MapHealthChecks("/health/ready", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
            {
                Predicate = check => check.Tags.Contains("ready")
            });

            app.MapHealthChecks("/health/live", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
            {
                Predicate = _ => false
            });

            // Health checks UI
            app.MapHealthChecksUI();
        }

        private static string GetClientIpAddress(HttpRequest request)
        {
            var ipAddress = request.Headers["X-Forwarded-For"].FirstOrDefault();
            if (!string.IsNullOrEmpty(ipAddress))
            {
                return ipAddress.Split(',')[0].Trim();
            }

            ipAddress = request.Headers["X-Real-IP"].FirstOrDefault();
            if (!string.IsNullOrEmpty(ipAddress))
            {
                return ipAddress;
            }

            return request.HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        }
    }
}
