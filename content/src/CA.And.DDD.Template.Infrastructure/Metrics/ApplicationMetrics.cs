using System.Diagnostics.Metrics;

namespace CA.And.DDD.Template.Infrastructure.Metrics;

public class ApplicationMetrics
{
    private readonly Meter _meter;

    // Request Metrics
    public readonly Counter<long> RequestCount;
    public readonly Counter<long> RequestDuration;
    public readonly Histogram<double> RequestDurationHistogram;

    // Error Metrics
    public readonly Counter<long> ErrorCount;
    public readonly Counter<long> ExceptionCount;
    public readonly Counter<long> ValidationErrorCount;

    // Security Metrics
    public readonly Counter<long> AuthenticationAttempts;
    public readonly Counter<long> AuthenticationFailures;
    public readonly Counter<long> AuthorizationFailures;
    public readonly Counter<long> SuspiciousActivityCount;
    public readonly Counter<long> BruteForceAttempts;
    public readonly Counter<long> SqlInjectionAttempts;
    public readonly Counter<long> XssAttempts;
    public readonly Counter<long> CsrfAttempts;

    // Business Metrics
    public readonly Counter<long> UserRegistrations;
    public readonly Counter<long> UserLogins;
    public readonly Counter<long> ApiCallsCount;
    public readonly UpDownCounter<long> ActiveUsers;
    public readonly UpDownCounter<long> ActiveSessions;

    // Performance Metrics
    public readonly Histogram<double> DatabaseQueryDuration;
    public readonly Histogram<double> CacheHitRate;
    public readonly Counter<long> CacheHits;
    public readonly Counter<long> CacheMisses;
    public readonly Histogram<double> MemoryUsage;
    public readonly Histogram<double> CpuUsage;

    // Health Metrics
    public readonly UpDownCounter<long> HealthyServices;
    public readonly UpDownCounter<long> UnhealthyServices;
    public readonly Histogram<double> HealthCheckDuration;

    // Infrastructure Metrics
    public readonly Counter<long> DatabaseConnections;
    public readonly Counter<long> RedisConnections;
    public readonly Counter<long> MessageQueueEvents;
    public readonly Histogram<double> NetworkLatency;

    public ApplicationMetrics()
    {
        _meter = new Meter("CA.And.DDD.Template.Application", "1.0.0");

        // Request Metrics
        RequestCount = _meter.CreateCounter<long>(
            "app_requests_total",
            "requests",
            "Total number of HTTP requests");

        RequestDuration = _meter.CreateCounter<long>(
            "app_request_duration_total",
            "milliseconds",
            "Total duration of HTTP requests");

        RequestDurationHistogram = _meter.CreateHistogram<double>(
            "app_request_duration",
            "milliseconds",
            "Duration of HTTP requests");

        // Error Metrics
        ErrorCount = _meter.CreateCounter<long>(
            "app_errors_total",
            "errors",
            "Total number of errors");

        ExceptionCount = _meter.CreateCounter<long>(
            "app_exceptions_total",
            "exceptions",
            "Total number of unhandled exceptions");

        ValidationErrorCount = _meter.CreateCounter<long>(
            "app_validation_errors_total",
            "errors",
            "Total number of validation errors");

        // Security Metrics
        AuthenticationAttempts = _meter.CreateCounter<long>(
            "app_auth_attempts_total",
            "attempts",
            "Total number of authentication attempts");

        AuthenticationFailures = _meter.CreateCounter<long>(
            "app_auth_failures_total",
            "failures",
            "Total number of authentication failures");

        AuthorizationFailures = _meter.CreateCounter<long>(
            "app_authz_failures_total",
            "failures",
            "Total number of authorization failures");

        SuspiciousActivityCount = _meter.CreateCounter<long>(
            "app_suspicious_activity_total",
            "events",
            "Total number of suspicious activities detected");

        BruteForceAttempts = _meter.CreateCounter<long>(
            "app_brute_force_attempts_total",
            "attempts",
            "Total number of brute force attempts detected");

        SqlInjectionAttempts = _meter.CreateCounter<long>(
            "app_sql_injection_attempts_total",
            "attempts",
            "Total number of SQL injection attempts detected");

        XssAttempts = _meter.CreateCounter<long>(
            "app_xss_attempts_total",
            "attempts",
            "Total number of XSS attempts detected");

        CsrfAttempts = _meter.CreateCounter<long>(
            "app_csrf_attempts_total",
            "attempts",
            "Total number of CSRF attempts detected");

        // Business Metrics
        UserRegistrations = _meter.CreateCounter<long>(
            "app_user_registrations_total",
            "registrations",
            "Total number of user registrations");

        UserLogins = _meter.CreateCounter<long>(
            "app_user_logins_total",
            "logins",
            "Total number of user logins");

        ApiCallsCount = _meter.CreateCounter<long>(
            "app_api_calls_total",
            "calls",
            "Total number of API calls");

        ActiveUsers = _meter.CreateUpDownCounter<long>(
            "app_active_users",
            "users",
            "Current number of active users");

        ActiveSessions = _meter.CreateUpDownCounter<long>(
            "app_active_sessions",
            "sessions",
            "Current number of active sessions");

        // Performance Metrics
        DatabaseQueryDuration = _meter.CreateHistogram<double>(
            "app_database_query_duration",
            "milliseconds",
            "Duration of database queries");

        CacheHitRate = _meter.CreateHistogram<double>(
            "app_cache_hit_rate",
            "percentage",
            "Cache hit rate percentage");

        CacheHits = _meter.CreateCounter<long>(
            "app_cache_hits_total",
            "hits",
            "Total number of cache hits");

        CacheMisses = _meter.CreateCounter<long>(
            "app_cache_misses_total",
            "misses",
            "Total number of cache misses");

        MemoryUsage = _meter.CreateHistogram<double>(
            "app_memory_usage",
            "bytes",
            "Current memory usage");

        CpuUsage = _meter.CreateHistogram<double>(
            "app_cpu_usage",
            "percentage",
            "Current CPU usage percentage");

        // Health Metrics
        HealthyServices = _meter.CreateUpDownCounter<long>(
            "app_healthy_services",
            "services",
            "Number of healthy services");

        UnhealthyServices = _meter.CreateUpDownCounter<long>(
            "app_unhealthy_services",
            "services",
            "Number of unhealthy services");

        HealthCheckDuration = _meter.CreateHistogram<double>(
            "app_health_check_duration",
            "milliseconds",
            "Duration of health checks");

        // Infrastructure Metrics
        DatabaseConnections = _meter.CreateCounter<long>(
            "app_database_connections_total",
            "connections",
            "Total number of database connections");

        RedisConnections = _meter.CreateCounter<long>(
            "app_redis_connections_total",
            "connections",
            "Total number of Redis connections");

        MessageQueueEvents = _meter.CreateCounter<long>(
            "app_message_queue_events_total",
            "events",
            "Total number of message queue events");

        NetworkLatency = _meter.CreateHistogram<double>(
            "app_network_latency",
            "milliseconds",
            "Network latency measurements");
    }

    public void Dispose()
    {
        _meter?.Dispose();
    }
}