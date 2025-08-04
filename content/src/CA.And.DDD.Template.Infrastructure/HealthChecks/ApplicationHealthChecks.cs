using CA.And.DDD.Template.Infrastructure.Metrics;
using CA.And.DDD.Template.Infrastructure.Persistance.MsSql;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using System.Diagnostics;

namespace CA.And.DDD.Template.Infrastructure.HealthChecks;

public class ApplicationHealthCheck : IHealthCheck
{
    private readonly ApplicationMetrics _metrics;
    private readonly ILogger<ApplicationHealthCheck> _logger;

    public ApplicationHealthCheck(ApplicationMetrics metrics, ILogger<ApplicationHealthCheck> logger)
    {
        _metrics = metrics;
        _logger = logger;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        
        try
        {
            // Perform basic application health checks
            var healthData = new Dictionary<string, object>
            {
                ["timestamp"] = DateTime.UtcNow,
                ["machineName"] = Environment.MachineName,
                ["workingSet"] = GC.GetTotalMemory(false),
                ["managedThreads"] = ThreadPool.ThreadCount
            };

            // Check memory usage
            var memoryUsage = GC.GetTotalMemory(false);
            _metrics.MemoryUsage.Record(memoryUsage);

            // Check if memory usage is too high (example threshold: 500MB)
            if (memoryUsage > 500_000_000)
            {
                _logger.LogWarning("High memory usage detected: {MemoryUsage} bytes", memoryUsage);
                healthData["warning"] = "High memory usage";
            }

            stopwatch.Stop();
            _metrics.HealthCheckDuration.Record(stopwatch.ElapsedMilliseconds);
            _metrics.HealthyServices.Add(1);

            return HealthCheckResult.Healthy("Application is healthy", healthData);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _metrics.HealthCheckDuration.Record(stopwatch.ElapsedMilliseconds);
            _metrics.UnhealthyServices.Add(1);
            
            _logger.LogError(ex, "Application health check failed");
            return HealthCheckResult.Unhealthy("Application health check failed", ex);
        }
    }
}

public class DatabaseHealthCheck : IHealthCheck
{
    private readonly AppDbContext _dbContext;
    private readonly ApplicationMetrics _metrics;
    private readonly ILogger<DatabaseHealthCheck> _logger;

    public DatabaseHealthCheck(AppDbContext dbContext, ApplicationMetrics metrics, ILogger<DatabaseHealthCheck> logger)
    {
        _dbContext = dbContext;
        _metrics = metrics;
        _logger = logger;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        
        try
        {
            // Test database connectivity
            var canConnect = await _dbContext.Database.CanConnectAsync(cancellationToken);
            
            stopwatch.Stop();
            var duration = stopwatch.ElapsedMilliseconds;
            
            _metrics.DatabaseQueryDuration.Record(duration);
            _metrics.DatabaseConnections.Add(1);

            if (canConnect)
            {
                _metrics.HealthyServices.Add(1);
                
                var healthData = new Dictionary<string, object>
                {
                    ["connectionTime"] = duration,
                    ["database"] = _dbContext.Database.GetDbConnection().Database
                };

                // Warn if connection is slow
                if (duration > 5000) // 5 seconds
                {
                    _logger.LogWarning("Database connection is slow: {Duration}ms", duration);
                    healthData["warning"] = "Slow database connection";
                }

                return HealthCheckResult.Healthy("Database is accessible", healthData);
            }
            else
            {
                _metrics.UnhealthyServices.Add(1);
                _logger.LogError("Database connection failed");
                return HealthCheckResult.Unhealthy("Cannot connect to database");
            }
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _metrics.UnhealthyServices.Add(1);
            _metrics.DatabaseQueryDuration.Record(stopwatch.ElapsedMilliseconds);
            
            _logger.LogError(ex, "Database health check failed");
            return HealthCheckResult.Unhealthy("Database health check failed", ex);
        }
    }
}

public class RedisHealthCheck : IHealthCheck
{
    private readonly IConnectionMultiplexer _connectionMultiplexer;
    private readonly ApplicationMetrics _metrics;
    private readonly ILogger<RedisHealthCheck> _logger;

    public RedisHealthCheck(IConnectionMultiplexer connectionMultiplexer, ApplicationMetrics metrics, ILogger<RedisHealthCheck> logger)
    {
        _connectionMultiplexer = connectionMultiplexer;
        _metrics = metrics;
        _logger = logger;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        
        try
        {
            var database = _connectionMultiplexer.GetDatabase();
            
            // Test Redis connectivity with a simple ping
            var pingTime = await database.PingAsync();
            
            stopwatch.Stop();
            var totalDuration = stopwatch.ElapsedMilliseconds;
            
            _metrics.RedisConnections.Add(1);
            _metrics.NetworkLatency.Record(pingTime.TotalMilliseconds);

            if (pingTime.TotalMilliseconds < 1000) // Less than 1 second
            {
                _metrics.HealthyServices.Add(1);
                
                var healthData = new Dictionary<string, object>
                {
                    ["pingTime"] = pingTime.TotalMilliseconds,
                    ["totalCheckTime"] = totalDuration,
                    ["isConnected"] = _connectionMultiplexer.IsConnected
                };

                // Test cache operations
                try
                {
                    var testKey = $"health_check_{Guid.NewGuid()}";
                    await database.StringSetAsync(testKey, "test", TimeSpan.FromSeconds(10));
                    var testValue = await database.StringGetAsync(testKey);
                    await database.KeyDeleteAsync(testKey);

                    if (testValue == "test")
                    {
                        _metrics.CacheHits.Add(1);
                        healthData["cacheOperationsWorking"] = true;
                    }
                    else
                    {
                        _metrics.CacheMisses.Add(1);
                        healthData["cacheOperationsWorking"] = false;
                        healthData["warning"] = "Cache operations not working properly";
                    }
                }
                catch (Exception cacheEx)
                {
                    _logger.LogWarning(cacheEx, "Cache operations test failed during health check");
                    healthData["cacheOperationsWorking"] = false;
                    healthData["cacheError"] = cacheEx.Message;
                }

                return HealthCheckResult.Healthy("Redis is accessible", healthData);
            }
            else
            {
                _metrics.UnhealthyServices.Add(1);
                _logger.LogWarning("Redis connection is slow: {PingTime}ms", pingTime.TotalMilliseconds);
                
                return HealthCheckResult.Degraded("Redis connection is slow", new Dictionary<string, object>
                {
                    ["pingTime"] = pingTime.TotalMilliseconds,
                    ["threshold"] = 1000
                });
            }
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _metrics.UnhealthyServices.Add(1);
            
            _logger.LogError(ex, "Redis health check failed");
            return HealthCheckResult.Unhealthy("Redis health check failed", ex);
        }
    }
}

public class MemoryHealthCheck : IHealthCheck
{
    private readonly ApplicationMetrics _metrics;
    private readonly ILogger<MemoryHealthCheck> _logger;
    private const long CriticalMemoryThreshold = 1_000_000_000; // 1GB
    private const long WarningMemoryThreshold = 500_000_000;   // 500MB

    public MemoryHealthCheck(ApplicationMetrics metrics, ILogger<MemoryHealthCheck> logger)
    {
        _metrics = metrics;
        _logger = logger;
    }

    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            var memoryUsage = GC.GetTotalMemory(false);
            var gen0Collections = GC.CollectionCount(0);
            var gen1Collections = GC.CollectionCount(1);
            var gen2Collections = GC.CollectionCount(2);

            _metrics.MemoryUsage.Record(memoryUsage);

            var healthData = new Dictionary<string, object>
            {
                ["memoryUsage"] = memoryUsage,
                ["gen0Collections"] = gen0Collections,
                ["gen1Collections"] = gen1Collections,
                ["gen2Collections"] = gen2Collections,
                ["memoryUsageMB"] = memoryUsage / (1024.0 * 1024.0)
            };

            if (memoryUsage > CriticalMemoryThreshold)
            {
                _metrics.UnhealthyServices.Add(1);
                _logger.LogError("Critical memory usage: {MemoryUsage} bytes", memoryUsage);
                return Task.FromResult(HealthCheckResult.Unhealthy("Memory usage is critical", healthData));
            }
            
            if (memoryUsage > WarningMemoryThreshold)
            {
                _logger.LogWarning("High memory usage: {MemoryUsage} bytes", memoryUsage);
                healthData["warning"] = "High memory usage";
                return Task.FromResult(HealthCheckResult.Degraded("Memory usage is high", healthData));
            }

            _metrics.HealthyServices.Add(1);
            return Task.FromResult(HealthCheckResult.Healthy("Memory usage is normal", healthData));
        }
        catch (Exception ex)
        {
            _metrics.UnhealthyServices.Add(1);
            _logger.LogError(ex, "Memory health check failed");
            return Task.FromResult(HealthCheckResult.Unhealthy("Memory health check failed", ex));
        }
    }
}