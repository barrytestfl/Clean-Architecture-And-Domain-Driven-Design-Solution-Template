# OpenTelemetry Metrics Implementation

This document describes the comprehensive OpenTelemetry metrics implementation for monitoring security, performance, health, and business metrics in the .NET Core Clean Architecture and DDD template.

## Overview

The implementation provides:
- **Security Metrics**: SQL injection detection, XSS attempts, brute force monitoring, authentication failures
- **Performance Metrics**: Request duration, database query times, cache hit rates, memory and CPU usage
- **Health Metrics**: Service health monitoring, infrastructure health checks
- **Business Metrics**: User activity, API usage, custom business KPIs
- **Real-time Monitoring**: Live metrics endpoints and health check UI

## Architecture

### Core Components

1. **ApplicationMetrics** (`Infrastructure/Metrics/ApplicationMetrics.cs`)
   - Central metrics service with counters, histograms, and gauges
   - Categorized metrics for different domains (security, performance, health, business)

2. **MetricsMiddleware** (`Infrastructure/Middleware/MetricsMiddleware.cs`)
   - Automatic request tracking and security threat detection
   - Real-time analysis of incoming requests for malicious patterns

3. **Health Checks** (`Infrastructure/HealthChecks/ApplicationHealthChecks.cs`)
   - Database, Redis, memory, and application health monitoring
   - Integrated with metrics collection

4. **MetricsController** (`WebApi/Controllers/MetricsController.cs`)
   - REST API endpoints for accessing metrics data
   - Dashboard-ready JSON responses

## Metrics Categories

### Security Metrics

| Metric Name | Type | Description |
|-------------|------|-------------|
| `app_auth_attempts_total` | Counter | Total authentication attempts |
| `app_auth_failures_total` | Counter | Failed authentication attempts |
| `app_authz_failures_total` | Counter | Authorization failures (403 errors) |
| `app_sql_injection_attempts_total` | Counter | SQL injection attempts detected |
| `app_xss_attempts_total` | Counter | XSS (Cross-Site Scripting) attempts |
| `app_brute_force_attempts_total` | Counter | Brute force attack attempts |
| `app_suspicious_activity_total` | Counter | General suspicious activity events |
| `app_csrf_attempts_total` | Counter | CSRF attack attempts |

### Performance Metrics

| Metric Name | Type | Description |
|-------------|------|-------------|
| `app_requests_total` | Counter | Total HTTP requests processed |
| `app_request_duration` | Histogram | Request processing duration |
| `app_database_query_duration` | Histogram | Database query execution time |
| `app_cache_hits_total` | Counter | Cache hit count |
| `app_cache_misses_total` | Counter | Cache miss count |
| `app_memory_usage` | Histogram | Application memory usage |
| `app_cpu_usage` | Histogram | CPU usage percentage |
| `app_network_latency` | Histogram | Network latency measurements |

### Health Metrics

| Metric Name | Type | Description |
|-------------|------|-------------|
| `app_healthy_services` | UpDownCounter | Number of healthy services |
| `app_unhealthy_services` | UpDownCounter | Number of unhealthy services |
| `app_health_check_duration` | Histogram | Health check execution time |

### Business Metrics

| Metric Name | Type | Description |
|-------------|------|-------------|
| `app_user_registrations_total` | Counter | User registration count |
| `app_user_logins_total` | Counter | User login count |
| `app_active_users` | UpDownCounter | Currently active users |
| `app_active_sessions` | UpDownCounter | Active user sessions |
| `app_api_calls_total` | Counter | Total API calls made |

### Infrastructure Metrics

| Metric Name | Type | Description |
|-------------|------|-------------|
| `app_database_connections_total` | Counter | Database connection count |
| `app_redis_connections_total` | Counter | Redis connection count |
| `app_message_queue_events_total` | Counter | Message queue events |

## API Endpoints

### Metrics Endpoints

| Endpoint | Method | Description |
|----------|--------|-------------|
| `/api/metrics/system` | GET | System performance and resource metrics |
| `/api/metrics/health` | GET | Health status of all services |
| `/api/metrics/security` | GET | Security metrics and threat detection data |
| `/api/metrics/performance` | GET | Performance metrics and response times |
| `/api/metrics/business` | GET | Business metrics and user activity |
| `/api/metrics/dashboard` | GET | Comprehensive dashboard metrics |
| `/api/metrics/health/check` | POST | Trigger manual health check |

### Health Check Endpoints

| Endpoint | Description |
|----------|-------------|
| `/health` | Comprehensive health check with detailed JSON response |
| `/health/ready` | Readiness probe for Kubernetes deployments |
| `/health/live` | Liveness probe for Kubernetes deployments |
| `/healthchecks-ui` | Interactive health checks dashboard |

## Configuration

### appsettings.json

```json
{
  "AppSettings": {
    "Telemetry": {
      "Host": "http://localhost",
      "Port": "4317",
      "Name": "CleanArchitectureAndDDD",
      "ServiceNamespace": "CA.And.DDD.Template",
      "ServiceVersion": "1.0.0",
      "ExportIntervalMs": 5000,
      "ExportTimeoutMs": 30000,
      "MaxExportBatchSize": 512,
      "EnableConsoleExporter": false,
      "EnableOtlpExporter": true,
      "SamplingRatio": 1.0,
      "MetricsInterval": 10
    }
  }
}
```

### Environment Variables

- `OTEL_EXPORTER_OTLP_ENDPOINT`: OpenTelemetry collector endpoint
- `OTEL_SERVICE_NAME`: Service name for telemetry
- `OTEL_RESOURCE_ATTRIBUTES`: Additional resource attributes

## Security Features

### Threat Detection

The middleware automatically detects and logs:

1. **SQL Injection Attempts**
   - Pattern matching in query strings and request bodies
   - Detects common SQL injection patterns and keywords

2. **XSS (Cross-Site Scripting) Attempts**
   - Monitors for script tags and JavaScript event handlers
   - Checks form data and JSON payloads

3. **Path Traversal Attempts**
   - Detects directory traversal patterns
   - Monitors for `../` and encoded variations

4. **Suspicious User Agents**
   - Identifies known scanning tools and bots
   - Flags unusual or missing user agent strings

5. **Brute Force Detection**
   - Tracks authentication attempt patterns
   - Can be extended with rate limiting

### Security Metrics Usage

```csharp
// In your authentication service
public async Task<bool> AuthenticateAsync(string username, string password)
{
    _applicationMetrics.AuthenticationAttempts.Add(1, 
        new KeyValuePair<string, object?>("username", username));

    var result = await ValidateCredentials(username, password);
    
    if (!result)
    {
        _applicationMetrics.AuthenticationFailures.Add(1,
            new KeyValuePair<string, object?>("username", username));
    }
    
    return result;
}
```

## Performance Monitoring

### Custom Performance Metrics

```csharp
// Track custom business operations
public async Task<Order> ProcessOrderAsync(CreateOrderRequest request)
{
    using var activity = Activity.StartActivity("ProcessOrder");
    var stopwatch = Stopwatch.StartNew();
    
    try
    {
        var order = await _orderService.CreateOrderAsync(request);
        
        // Record business metrics
        _applicationMetrics.UserLogins.Add(1, 
            new KeyValuePair<string, object?>("user_id", request.UserId));
            
        return order;
    }
    finally
    {
        stopwatch.Stop();
        _applicationMetrics.RequestDurationHistogram.Record(
            stopwatch.ElapsedMilliseconds,
            new KeyValuePair<string, object?>("operation", "process_order"));
    }
}
```

### Database Query Monitoring

All Entity Framework queries are automatically instrumented with:
- Query execution time
- Connection details
- Query text (configurable)
- Exception tracking

## Health Monitoring

### Custom Health Checks

```csharp
public class CustomServiceHealthCheck : IHealthCheck
{
    private readonly ICustomService _service;
    private readonly ApplicationMetrics _metrics;

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, 
        CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        
        try
        {
            await _service.PingAsync();
            
            _metrics.HealthyServices.Add(1);
            _metrics.HealthCheckDuration.Record(stopwatch.ElapsedMilliseconds);
            
            return HealthCheckResult.Healthy("Custom service is responding");
        }
        catch (Exception ex)
        {
            _metrics.UnhealthyServices.Add(1);
            return HealthCheckResult.Unhealthy("Custom service failed", ex);
        }
    }
}
```

## Monitoring Dashboards

### Grafana Dashboard Queries

Example Prometheus queries for Grafana dashboards:

```promql
# Request rate
rate(app_requests_total[5m])

# Error rate
rate(app_errors_total[5m]) / rate(app_requests_total[5m])

# Response time percentiles
histogram_quantile(0.95, rate(app_request_duration_bucket[5m]))

# Authentication failure rate
rate(app_auth_failures_total[5m])

# SQL injection attempts
increase(app_sql_injection_attempts_total[1h])

# Memory usage trend
app_memory_usage

# Database query performance
histogram_quantile(0.95, rate(app_database_query_duration_bucket[5m]))
```

### Key Performance Indicators (KPIs)

1. **Availability**: `(healthy_services / total_services) * 100`
2. **Error Rate**: `(errors / total_requests) * 100`
3. **Response Time**: P95 of request duration
4. **Security Score**: Based on threat detection metrics
5. **Cache Efficiency**: `(cache_hits / (cache_hits + cache_misses)) * 100`

## Alerting Rules

### Prometheus Alerting Rules

```yaml
groups:
  - name: application.rules
    rules:
      - alert: HighErrorRate
        expr: rate(app_errors_total[5m]) / rate(app_requests_total[5m]) > 0.1
        labels:
          severity: warning
        annotations:
          summary: "High error rate detected"

      - alert: SqlInjectionDetected
        expr: increase(app_sql_injection_attempts_total[5m]) > 0
        labels:
          severity: critical
        annotations:
          summary: "SQL injection attempt detected"

      - alert: HighMemoryUsage
        expr: app_memory_usage > 1000000000  # 1GB
        labels:
          severity: warning
        annotations:
          summary: "High memory usage detected"

      - alert: ServiceUnhealthy
        expr: app_unhealthy_services > 0
        labels:
          severity: critical
        annotations:
          summary: "One or more services are unhealthy"
```

## Deployment Considerations

### Docker Compose with OpenTelemetry Collector

```yaml
version: '3.8'
services:
  otel-collector:
    image: otel/opentelemetry-collector-contrib:latest
    command: ["--config=/etc/otel-collector-config.yml"]
    volumes:
      - ./otel-config.yml:/etc/otel-collector-config.yml
    ports:
      - "4317:4317"   # OTLP gRPC receiver
      - "4318:4318"   # OTLP HTTP receiver
      - "8889:8889"   # Prometheus metrics

  prometheus:
    image: prom/prometheus:latest
    ports:
      - "9090:9090"
    volumes:
      - ./prometheus.yml:/etc/prometheus/prometheus.yml

  grafana:
    image: grafana/grafana:latest
    ports:
      - "3000:3000"
    environment:
      - GF_SECURITY_ADMIN_PASSWORD=admin
```

### Kubernetes Deployment

```yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: cleanarchitecture-api
spec:
  template:
    spec:
      containers:
      - name: api
        image: cleanarchitecture-api:latest
        env:
        - name: OTEL_EXPORTER_OTLP_ENDPOINT
          value: "http://otel-collector:4317"
        - name: OTEL_SERVICE_NAME
          value: "cleanarchitecture-api"
        livenessProbe:
          httpGet:
            path: /health/live
            port: 80
        readinessProbe:
          httpGet:
            path: /health/ready
            port: 80
```

## Best Practices

### Metric Naming

- Use consistent naming conventions (snake_case)
- Include appropriate suffixes (`_total`, `_duration`, `_rate`)
- Use meaningful labels for grouping and filtering

### Performance Considerations

1. **Sampling**: Use appropriate sampling rates for high-volume metrics
2. **Cardinality**: Limit high-cardinality labels to prevent metric explosion
3. **Batching**: Configure appropriate export intervals and batch sizes
4. **Resource Limits**: Set memory and CPU limits for metric collection

### Security Considerations

1. **Sensitive Data**: Never include passwords or tokens in metric labels
2. **PII**: Avoid personally identifiable information in metrics
3. **Access Control**: Secure metrics endpoints appropriately
4. **Rate Limiting**: Implement rate limiting on metrics endpoints

## Troubleshooting

### Common Issues

1. **High Memory Usage**: Reduce metric cardinality or increase export frequency
2. **Missing Metrics**: Check service registration and middleware configuration
3. **Performance Impact**: Adjust sampling rates and export intervals
4. **Network Issues**: Verify OpenTelemetry collector connectivity

### Debug Logging

Enable debug logging for OpenTelemetry:

```json
{
  "Logging": {
    "LogLevel": {
      "OpenTelemetry": "Debug",
      "CA.And.DDD.Template.Infrastructure.Metrics": "Debug"
    }
  }
}
```

## Examples

### Complete Usage Example

```csharp
public class OrderService
{
    private readonly ApplicationMetrics _metrics;
    private readonly ILogger<OrderService> _logger;

    public async Task<Order> CreateOrderAsync(CreateOrderRequest request)
    {
        // Track business metric
        _metrics.ApiCallsCount.Add(1, new[]
        {
            new KeyValuePair<string, object?>("operation", "create_order"),
            new KeyValuePair<string, object?>("user_id", request.UserId)
        });

        using var activity = Activity.StartActivity("CreateOrder");
        var stopwatch = Stopwatch.StartNew();

        try
        {
            var order = new Order { /* ... */ };
            await _repository.SaveAsync(order);

            // Track successful operation
            _metrics.RequestDurationHistogram.Record(
                stopwatch.ElapsedMilliseconds,
                new KeyValuePair<string, object?>("operation", "create_order"),
                new KeyValuePair<string, object?>("status", "success"));

            return order;
        }
        catch (ValidationException ex)
        {
            _metrics.ValidationErrorCount.Add(1, new[]
            {
                new KeyValuePair<string, object?>("operation", "create_order"),
                new KeyValuePair<string, object?>("error_type", "validation")
            });
            throw;
        }
        catch (Exception ex)
        {
            _metrics.ExceptionCount.Add(1, new[]
            {
                new KeyValuePair<string, object?>("operation", "create_order"),
                new KeyValuePair<string, object?>("exception_type", ex.GetType().Name)
            });
            throw;
        }
        finally
        {
            stopwatch.Stop();
        }
    }
}
```

This comprehensive OpenTelemetry metrics implementation provides full observability into your .NET Core application, covering security, performance, health, and business metrics with real-time monitoring capabilities.