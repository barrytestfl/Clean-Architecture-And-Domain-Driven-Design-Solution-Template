using CA.And.DDD.Template.Infrastructure.Metrics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace CA.And.DDD.Template.Infrastructure.Middleware;

public class MetricsMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ApplicationMetrics _metrics;
    private readonly ILogger<MetricsMiddleware> _logger;

    // Security patterns for threat detection
    private static readonly Regex SqlInjectionPattern = new(@"(\b(SELECT|INSERT|UPDATE|DELETE|DROP|CREATE|ALTER|EXEC|UNION|SCRIPT)\b)|(')|(--)|(;)|(\/\*)|(\*\/)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex XssPattern = new(@"(<script|javascript:|onload=|onerror=|onclick=|onmouseover=)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex PathTraversalPattern = new(@"(\.\./|\.\.\\|%2e%2e%2f|%2e%2e%5c)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public MetricsMiddleware(RequestDelegate next, ApplicationMetrics metrics, ILogger<MetricsMiddleware> logger)
    {
        _next = next;
        _metrics = metrics;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        var tags = new Dictionary<string, object?>
        {
            ["method"] = context.Request.Method,
            ["path"] = GetNormalizedPath(context.Request.Path),
            ["user_agent"] = context.Request.Headers.UserAgent.ToString(),
            ["remote_ip"] = GetClientIpAddress(context)
        };

        try
        {
            // Security analysis before processing
            await AnalyzeSecurityThreats(context);

            // Increment request count
            _metrics.RequestCount.Add(1, tags.ToArray());
            _metrics.ApiCallsCount.Add(1, tags.ToArray());

            // Process the request
            await _next(context);

            // Record success metrics
            stopwatch.Stop();
            var duration = stopwatch.ElapsedMilliseconds;

            tags["status_code"] = context.Response.StatusCode.ToString();
            tags["success"] = context.Response.StatusCode < 400;

            _metrics.RequestDuration.Add(duration, tags.ToArray());
            _metrics.RequestDurationHistogram.Record(duration, tags.ToArray());

            // Track errors
            if (context.Response.StatusCode >= 400)
            {
                var errorTags = tags.ToArray();
                _metrics.ErrorCount.Add(1, errorTags);

                // Track specific error types
                switch (context.Response.StatusCode)
                {
                    case 401:
                        _metrics.AuthenticationFailures.Add(1, errorTags);
                        break;
                    case 403:
                        _metrics.AuthorizationFailures.Add(1, errorTags);
                        break;
                    case >= 500:
                        _metrics.ExceptionCount.Add(1, errorTags);
                        break;
                }
            }
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            
            // Record exception metrics
            var exceptionTags = tags.Concat(new[]
            {
                new KeyValuePair<string, object?>("exception_type", ex.GetType().Name),
                new KeyValuePair<string, object?>("status_code", "500")
            }).ToArray();

            _metrics.ExceptionCount.Add(1, exceptionTags);
            _metrics.ErrorCount.Add(1, exceptionTags);

            _logger.LogError(ex, "Unhandled exception in request processing");
            throw;
        }
    }

    private async Task AnalyzeSecurityThreats(HttpContext context)
    {
        var request = context.Request;
        var clientIp = GetClientIpAddress(context);
        var userAgent = request.Headers.UserAgent.ToString();
        
        var securityTags = new[]
        {
            new KeyValuePair<string, object?>("client_ip", clientIp),
            new KeyValuePair<string, object?>("user_agent", userAgent),
            new KeyValuePair<string, object?>("path", request.Path.Value)
        };

        // Check for SQL injection attempts
        var queryString = request.QueryString.Value ?? string.Empty;
        if (SqlInjectionPattern.IsMatch(queryString) || await ContainsSqlInjection(request))
        {
            _metrics.SqlInjectionAttempts.Add(1, securityTags);
            _metrics.SuspiciousActivityCount.Add(1, securityTags);
            _logger.LogWarning("SQL injection attempt detected from {ClientIp} on path {Path}", clientIp, request.Path);
        }

        // Check for XSS attempts
        if (XssPattern.IsMatch(queryString) || await ContainsXss(request))
        {
            _metrics.XssAttempts.Add(1, securityTags);
            _metrics.SuspiciousActivityCount.Add(1, securityTags);
            _logger.LogWarning("XSS attempt detected from {ClientIp} on path {Path}", clientIp, request.Path);
        }

        // Check for path traversal attempts
        if (PathTraversalPattern.IsMatch(request.Path.Value ?? string.Empty))
        {
            _metrics.SuspiciousActivityCount.Add(1, securityTags);
            _logger.LogWarning("Path traversal attempt detected from {ClientIp} on path {Path}", clientIp, request.Path);
        }

        // Check for brute force attempts (multiple failed requests from same IP)
        await DetectBruteForceAttempts(context, securityTags);

        // Check for suspicious user agents
        if (IsSuspiciousUserAgent(userAgent))
        {
            _metrics.SuspiciousActivityCount.Add(1, securityTags);
            _logger.LogWarning("Suspicious user agent detected: {UserAgent} from {ClientIp}", userAgent, clientIp);
        }
    }

    private async Task<bool> ContainsSqlInjection(HttpRequest request)
    {
        if (request.HasFormContentType && request.Form != null)
        {
            foreach (var formValue in request.Form.Values)
            {
                if (SqlInjectionPattern.IsMatch(formValue))
                    return true;
            }
        }

        if (request.ContentType?.Contains("application/json") == true)
        {
            request.EnableBuffering();
            var body = await new StreamReader(request.Body).ReadToEndAsync();
            request.Body.Position = 0;
            
            if (SqlInjectionPattern.IsMatch(body))
                return true;
        }

        return false;
    }

    private async Task<bool> ContainsXss(HttpRequest request)
    {
        if (request.HasFormContentType && request.Form != null)
        {
            foreach (var formValue in request.Form.Values)
            {
                if (XssPattern.IsMatch(formValue))
                    return true;
            }
        }

        if (request.ContentType?.Contains("application/json") == true)
        {
            request.EnableBuffering();
            var body = await new StreamReader(request.Body).ReadToEndAsync();
            request.Body.Position = 0;
            
            if (XssPattern.IsMatch(body))
                return true;
        }

        return false;
    }

    private async Task DetectBruteForceAttempts(HttpContext context, KeyValuePair<string, object?>[] securityTags)
    {
        // This is a simplified implementation. In production, you'd want to use a more sophisticated
        // approach with rate limiting and IP tracking
        var authHeader = context.Request.Headers.Authorization.ToString();
        if (!string.IsNullOrEmpty(authHeader))
        {
            _metrics.AuthenticationAttempts.Add(1, securityTags);
        }
    }

    private static bool IsSuspiciousUserAgent(string userAgent)
    {
        if (string.IsNullOrWhiteSpace(userAgent))
            return true;

        var suspiciousPatterns = new[]
        {
            "sqlmap", "nikto", "nmap", "masscan", "nessus", "burp", "zap",
            "python-requests", "curl", "wget", "httpclient", "bot", "crawler",
            "scanner", "exploit", "payload", "injection"
        };

        return suspiciousPatterns.Any(pattern => 
            userAgent.Contains(pattern, StringComparison.OrdinalIgnoreCase));
    }

    private static string GetClientIpAddress(HttpContext context)
    {
        var ipAddress = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrEmpty(ipAddress))
        {
            return ipAddress.Split(',')[0].Trim();
        }

        ipAddress = context.Request.Headers["X-Real-IP"].FirstOrDefault();
        if (!string.IsNullOrEmpty(ipAddress))
        {
            return ipAddress;
        }

        return context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }

    private static string GetNormalizedPath(PathString path)
    {
        var pathValue = path.Value ?? "/";
        
        // Replace IDs and GUIDs with placeholders for better grouping
        pathValue = Regex.Replace(pathValue, @"/\d+", "/{id}");
        pathValue = Regex.Replace(pathValue, @"/[a-fA-F0-9]{8}-[a-fA-F0-9]{4}-[a-fA-F0-9]{4}-[a-fA-F0-9]{4}-[a-fA-F0-9]{12}", "/{guid}");
        
        return pathValue;
    }
}