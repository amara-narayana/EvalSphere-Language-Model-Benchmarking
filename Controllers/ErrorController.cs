using Microsoft.ApplicationInsights;
using Microsoft.AspNetCore.Mvc;

namespace EvalSphere.WebApi.Controllers;

/// <summary>
/// Controller for tracing failed requests in Application Insights.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class ErrorController : ControllerBase
{
    private readonly TelemetryClient _telemetry;

    public ErrorController(TelemetryClient telemetry)
    {
        _telemetry = telemetry;
    }

    /// <summary>
    /// Handles general API errors and traces them to Application Insights.
    /// </summary>
    /// <returns>Error response.</returns>
    [HttpGet]
    public IActionResult Get()
    {
        var exceptionPath = HttpContext.TraceIdentifier;
        var timestamp = DateTime.UtcNow;

        // Trace the error to Application Insights
        _telemetry.TrackException(new Exception($"Unhandled error: {exceptionPath}"));
        _telemetry.TrackTrace($"Error occurred at {timestamp}: {exceptionPath}", SeverityLevel.Error);

        // Add custom dimensions
        var properties = new Dictionary<string, string>
        {
            ["ErrorPath"] = exceptionPath,
            ["Timestamp"] = timestamp.ToString("o")
        };
        _telemetry.TrackEvent("ApiError", properties);

        return Problem(
            title: "An error occurred while processing your request",
            statusCode: 500
        );
    }

    /// <summary>
    /// Gets Application Insights error metrics for a specified time range.
    /// </summary>
    /// <param name="days">Number of days to look back.</param>
    /// <returns>Error metrics and details.</returns>
    [HttpGet("metrics")]
    public ActionResult<ErrorMetrics> GetErrorMetrics(int days = 7)
    {
        var errorCount = 0;
        var errorTypes = new List<string>();

        // Query Application Insights for error events
        var query = $"events | where name = 'ApiError' and timestamp > ago({days}d)";

        foreach (var item in _telemetry.Query.CurrentPagedQuery.ResultCollection ?? new List<DiagnosticQueryResult>())
        {
            errorCount++;
            if (item.Properties?.ContainsKey("ErrorPath") == true)
            {
                errorTypes.Add(item.Properties["ErrorPath"]);
            }
        }

        var metrics = new ErrorMetrics
        {
            PeriodDays = days,
            TotalErrors = errorCount,
            UniqueErrorTypes = errorTypes.Count,
            ErrorTypes = errorTypes.Distinct().ToList()
        };

        return Ok(metrics);
    }
}

/// <summary>
/// Error metrics summary.
/// </summary>
public class ErrorMetrics
{
    /// <summary>
    /// Period in days.
    /// </summary>
    public int PeriodDays { get; set; }

    /// <summary>
    /// Total number of errors.
    /// </summary>
    public int TotalErrors { get; set; }

    /// <summary>
    /// Number of unique error types.
    /// </summary>
    public int UniqueErrorTypes { get; set; }

    /// <summary>
    /// List of distinct error types/path.
    /// </summary>
    public List<string> ErrorTypes { get; set; } = new();
}