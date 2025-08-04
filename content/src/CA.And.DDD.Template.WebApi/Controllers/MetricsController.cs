using CA.And.DDD.Template.Infrastructure.Metrics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using System.Diagnostics;
using System.Runtime;

namespace CA.And.DDD.Template.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MetricsController : ControllerBase
{
    private readonly ApplicationMetrics _metrics;
    private readonly HealthCheckService _healthCheckService;
    private readonly ILogger<MetricsController> _logger;

    public MetricsController(
        ApplicationMetrics metrics, 
        HealthCheckService healthCheckService,
        ILogger<MetricsController> logger)
    {
        _metrics = metrics;
        _healthCheckService = healthCheckService;
        _logger = logger;
    }

    /// <summary>
    /// Get real-time system metrics including performance, security, and health data
    /// </summary>
    [HttpGet("system")]
    public async Task<IActionResult> GetSystemMetrics()
    {
        try
        {
            var process = Process.GetCurrentProcess();
            var gcInfo = GC.GetGCMemoryInfo();
            
            var systemMetrics = new
            {
                Timestamp = DateTime.UtcNow,
                System = new
                {
                    MachineName = Environment.MachineName,
                    ProcessorCount = Environment.ProcessorCount,
                    OSVersion = Environment.OSVersion.ToString(),
                    RuntimeVersion = Environment.Version.ToString(),
                    WorkingDirectory = Environment.CurrentDirectory
                },
                Memory = new
                {
                    TotalMemory = GC.GetTotalMemory(false),
                    TotalMemoryMB = GC.GetTotalMemory(false) / (1024.0 * 1024.0),
                    Gen0Collections = GC.CollectionCount(0),
                    Gen1Collections = GC.CollectionCount(1),
                    Gen2Collections = GC.CollectionCount(2),
                    TotalAvailableMemoryBytes = gcInfo.TotalAvailableMemoryBytes,
                    HeapSizeBytes = gcInfo.HeapSizeBytes,
                    MemoryLoadBytes = gcInfo.MemoryLoadBytes
                },
                Process = new
                {
                    Id = process.Id,
                    ProcessName = process.ProcessName,
                    StartTime = process.StartTime,
                    TotalProcessorTime = process.TotalProcessorTime.TotalMilliseconds,
                    UserProcessorTime = process.UserProcessorTime.TotalMilliseconds,
                    PrivilegedProcessorTime = process.PrivilegedProcessorTime.TotalMilliseconds,
                    WorkingSet64 = process.WorkingSet64,
                    PrivateMemorySize64 = process.PrivateMemorySize64,
                    ThreadCount = process.Threads.Count
                },
                Runtime = new
                {
                    GCMode = GCSettings.IsServerGC ? "Server" : "Workstation",
                    GCLatencyMode = GCSettings.LatencyMode.ToString(),
                    IsFullyTrusted = AppDomain.CurrentDomain.IsFullyTrusted,
                    ThreadPoolWorkerThreads = ThreadPool.ThreadCount,
                    ThreadPoolCompletionPortThreads = ThreadPool.CompletedWorkItemCount
                }
            };

            // Record system metrics
            _metrics.MemoryUsage.Record(GC.GetTotalMemory(false));
            _metrics.CpuUsage.Record(process.TotalProcessorTime.TotalMilliseconds);

            return Ok(systemMetrics);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve system metrics");
            return StatusCode(500, new { error = "Failed to retrieve system metrics", message = ex.Message });
        }
    }

    /// <summary>
    /// Get current health status of all services
    /// </summary>
    [HttpGet("health")]
    public async Task<IActionResult> GetHealthMetrics()
    {
        try
        {
            var healthReport = await _healthCheckService.CheckHealthAsync();
            
            var healthMetrics = new
            {
                Timestamp = DateTime.UtcNow,
                OverallStatus = healthReport.Status.ToString(),
                TotalDuration = healthReport.TotalDuration.TotalMilliseconds,
                Services = healthReport.Entries.Select(entry => new
                {
                    Name = entry.Key,
                    Status = entry.Value.Status.ToString(),
                    Duration = entry.Value.Duration.TotalMilliseconds,
                    Description = entry.Value.Description,
                    Exception = entry.Value.Exception?.Message,
                    Data = entry.Value.Data
                }).ToList(),
                Summary = new
                {
                    Healthy = healthReport.Entries.Count(e => e.Value.Status == HealthStatus.Healthy),
                    Degraded = healthReport.Entries.Count(e => e.Value.Status == HealthStatus.Degraded),
                    Unhealthy = healthReport.Entries.Count(e => e.Value.Status == HealthStatus.Unhealthy),
                    Total = healthReport.Entries.Count
                }
            };

            return Ok(healthMetrics);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve health metrics");
            return StatusCode(500, new { error = "Failed to retrieve health metrics", message = ex.Message });
        }
    }

    /// <summary>
    /// Get security-related metrics and threat detection data
    /// </summary>
    [HttpGet("security")]
    public IActionResult GetSecurityMetrics()
    {
        try
        {
            // Note: In a real implementation, you would track these metrics over time
            // This is a simplified example showing the structure
            var securityMetrics = new
            {
                Timestamp = DateTime.UtcNow,
                ThreatDetection = new
                {
                    SqlInjectionAttempts = "Tracked via metrics middleware",
                    XssAttempts = "Tracked via metrics middleware", 
                    BruteForceAttempts = "Tracked via metrics middleware",
                    SuspiciousActivity = "Tracked via metrics middleware"
                },
                Authentication = new
                {
                    TotalAttempts = "Tracked via metrics middleware",
                    FailedAttempts = "Tracked via metrics middleware",
                    SuccessRate = "Calculated from metrics"
                },
                Authorization = new
                {
                    AccessDenied = "Tracked via metrics middleware",
                    UnauthorizedRequests = "Tracked via metrics middleware"
                },
                RequestAnalysis = new
                {
                    TotalRequests = "Tracked via metrics middleware",
                    ErrorRate = "Calculated from error metrics",
                    AverageResponseTime = "Tracked via request duration metrics"
                },
                SecurityHeaders = new
                {
                    CSPViolations = "Can be tracked via custom metrics",
                    MixedContentWarnings = "Can be tracked via custom metrics"
                }
            };

            return Ok(securityMetrics);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve security metrics");
            return StatusCode(500, new { error = "Failed to retrieve security metrics", message = ex.Message });
        }
    }

    /// <summary>
    /// Get performance metrics including response times and throughput
    /// </summary>
    [HttpGet("performance")]
    public IActionResult GetPerformanceMetrics()
    {
        try
        {
            var performanceMetrics = new
            {
                Timestamp = DateTime.UtcNow,
                Requests = new
                {
                    TotalCount = "Tracked via request count metrics",
                    AverageResponseTime = "Tracked via response time histogram",
                    RequestsPerSecond = "Calculated from request metrics",
                    ErrorRate = "Calculated from error count vs total requests"
                },
                Database = new
                {
                    AverageQueryTime = "Tracked via database query duration metrics",
                    ConnectionCount = "Tracked via database connection metrics",
                    SlowQueries = "Queries > threshold tracked in metrics"
                },
                Cache = new
                {
                    HitRate = "Calculated from cache hits vs total cache requests",
                    Hits = "Tracked via cache hit metrics",
                    Misses = "Tracked via cache miss metrics"
                },
                Infrastructure = new
                {
                    NetworkLatency = "Tracked via network latency metrics",
                    DiskUsage = "Can be added to system metrics",
                    CpuUsage = "Tracked via CPU usage metrics"
                }
            };

            return Ok(performanceMetrics);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve performance metrics");
            return StatusCode(500, new { error = "Failed to retrieve performance metrics", message = ex.Message });
        }
    }

    /// <summary>
    /// Get business metrics including user activity and application usage
    /// </summary>
    [HttpGet("business")]
    public IActionResult GetBusinessMetrics()
    {
        try
        {
            var businessMetrics = new
            {
                Timestamp = DateTime.UtcNow,
                Users = new
                {
                    ActiveUsers = "Tracked via active user metrics",
                    NewRegistrations = "Tracked via user registration metrics",
                    LoginCount = "Tracked via user login metrics",
                    SessionCount = "Tracked via active session metrics"
                },
                Api = new
                {
                    TotalApiCalls = "Tracked via API call count metrics",
                    UniqueEndpoints = "Calculated from request path metrics",
                    MostUsedEndpoints = "Analyzed from request metrics data"
                },
                Features = new
                {
                    FeatureUsage = "Can be tracked with custom business metrics",
                    UserJourney = "Can be tracked with custom event metrics"
                },
                Revenue = new
                {
                    Note = "Add custom metrics for business-specific KPIs"
                }
            };

            return Ok(businessMetrics);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve business metrics");
            return StatusCode(500, new { error = "Failed to retrieve business metrics", message = ex.Message });
        }
    }

    /// <summary>
    /// Get a comprehensive dashboard view of all metrics
    /// </summary>
    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboardMetrics()
    {
        try
        {
            var process = Process.GetCurrentProcess();
            var healthReport = await _healthCheckService.CheckHealthAsync();
            
            var dashboardMetrics = new
            {
                Timestamp = DateTime.UtcNow,
                System = new
                {
                    Status = healthReport.Status.ToString(),
                    Uptime = DateTime.Now - process.StartTime,
                    MemoryUsageMB = GC.GetTotalMemory(false) / (1024.0 * 1024.0),
                    CpuUsage = process.TotalProcessorTime.TotalMilliseconds,
                    ThreadCount = process.Threads.Count
                },
                Health = new
                {
                    HealthyServices = healthReport.Entries.Count(e => e.Value.Status == HealthStatus.Healthy),
                    TotalServices = healthReport.Entries.Count,
                    HealthScore = (double)healthReport.Entries.Count(e => e.Value.Status == HealthStatus.Healthy) / healthReport.Entries.Count * 100
                },
                Security = new
                {
                    Status = "Monitoring Active",
                    ThreatLevel = "Low", // This would be calculated from actual threat metrics
                    LastThreatDetected = "N/A" // This would come from actual security metrics
                },
                Performance = new
                {
                    Status = "Good", // This would be calculated from actual performance metrics
                    AverageResponseTime = "< 100ms", // This would come from actual metrics
                    ErrorRate = "< 1%" // This would be calculated from error metrics
                },
                Alerts = new List<object>
                {
                    // This would be populated with actual alerts based on metric thresholds
                }
            };

            return Ok(dashboardMetrics);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve dashboard metrics");
            return StatusCode(500, new { error = "Failed to retrieve dashboard metrics", message = ex.Message });
        }
    }

    /// <summary>
    /// Trigger manual health check and record metrics
    /// </summary>
    [HttpPost("health/check")]
    public async Task<IActionResult> TriggerHealthCheck()
    {
        try
        {
            var stopwatch = Stopwatch.StartNew();
            var healthReport = await _healthCheckService.CheckHealthAsync();
            stopwatch.Stop();

            _metrics.HealthCheckDuration.Record(stopwatch.ElapsedMilliseconds);

            foreach (var entry in healthReport.Entries)
            {
                if (entry.Value.Status == HealthStatus.Healthy)
                {
                    _metrics.HealthyServices.Add(1);
                }
                else
                {
                    _metrics.UnhealthyServices.Add(1);
                }
            }

            return Ok(new 
            { 
                message = "Health check completed", 
                status = healthReport.Status.ToString(),
                duration = stopwatch.ElapsedMilliseconds,
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to trigger health check");
            return StatusCode(500, new { error = "Failed to trigger health check", message = ex.Message });
        }
    }
}