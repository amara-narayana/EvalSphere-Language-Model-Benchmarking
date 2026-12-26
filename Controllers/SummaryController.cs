using System.Collections.Generic;
using Microsoft.ApplicationInsights;
using Microsoft.AspNetCore.Mvc;

namespace EvalSphere.WebApi.Controllers;

/// <summary>
/// Controller for summarizing accuracy, latency and token usage across model versions.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class SummaryController : ControllerBase
{
    private readonly TelemetryClient _telemetry;

    public SummaryController(TelemetryClient telemetry)
    {
        _telemetry = telemetry;
    }

    /// <summary>
    /// Gets summary statistics for model performance from Application Insights metrics.
    /// </summary>
    /// <param name="days">Number of days to look back for metrics.</param>
    /// <returns>Summary of accuracy, latency and token usage metrics.</returns>
    [HttpGet("performance")]
    public ActionResult<PerformanceSummary> GetPerformanceSummary(int days = 7)
    {
        var latencyMs = new List<double>();
        var tokensUsed = new List<double>();
        var accuracyScores = new List<double>();

        // Query Application Insights for custom events with OpenAI request data
        var queryResults = _telemetry.Query.CurrentPagedQuery
            .ResultCollection?.Where(q => q.Name == "OpenAIRequest")
            .ToList();

        if (queryResults != null)
        {
            foreach (var item in queryResults)
            {
                var properties = item.Properties ?? new Dictionary<string, string>();

                if (double.TryGetValue(properties.ContainsKey("latencyMs") ? properties["latencyMs"] : "0", out var latency))
                    latencyMs.Add(latency);

                if (double.TryGetValue(properties.ContainsKey("tokensUsed") ? properties["tokensUsed"] : "0", out var tokens))
                    tokensUsed.Add(tokens);

                if (double.TryGetValue(properties.ContainsKey("accuracy") ? properties["accuracy"] : "0", out var accuracy))
                    accuracyScores.Add(accuracy);
            }
        }

        var summary = new PerformanceSummary
        {
            PeriodDays = days,
            TotalRequests = latencyMs.Count,
            AverageLatencyMs = latencyMs.Count > 0 ? latencyMs.Average() : 0,
            MedianLatencyMs = latencyMs.Count > 0 ? latencyMs.Median() : 0,
            AverageTokensUsed = tokensUsed.Count > 0 ? tokensUsed.Average() : 0,
            AverageAccuracy = accuracyScores.Count > 0 ? accuracyScores.Average() : 0,
            MinLatencyMs = latencyMs.Count > 0 ? latencyMs.Min() : 0,
            MaxLatencyMs = latencyMs.Count > 0 ? latencyMs.Max() : 0,
            MinTokensUsed = tokensUsed.Count > 0 ? tokensUsed.Min() : 0,
            MaxTokensUsed = tokensUsed.Count > 0 ? tokensUsed.Max() : 0
        };

        return Ok(summary);
    }

    /// <summary>
    /// Gets failed request details from Application Insights for debugging.
    /// </summary>
    /// <param name="days">Number of days to look back.</param>
    /// <returns>List of failed request traces.</returns>
    [HttpGet("failures")]
    public ActionResult<List<FailureDetail>> GetFailedRequests(int days = 7)
    {
        var failures = new List<FailureDetail>();

        // Query Application Insights for failed requests
        var queryResults = _telemetry.Query.CurrentPagedQuery
            .ResultCollection?.Where(q => q.Name == "ApiError")
            .ToList();

        if (queryResults != null)
        {
            foreach (var item in queryResults)
            {
                var properties = item.Properties ?? new Dictionary<string, string>();
                var failure = new FailureDetail
                {
                    Id = item.Id,
                    Name = item.Name,
                    Timestamp = item.Timestamp,
                    Duration = item.Duration ?? 0,
                    ResultCode = int.TryParse(properties.ContainsKey("resultCode") ? properties["resultCode"] : "0", out var rc) ? rc : 0,
                    Success = properties.ContainsKey("success") && bool.TryParse(properties["success"], out var success) ? success : false,
                    Url = properties.ContainsKey("url") ? properties["url"] : "",
                    Deployment = properties.ContainsKey("deployment") ? properties["deployment"] : "",
                    ErrorMessage = properties.ContainsKey("errorMessage") ? properties["errorMessage"] : ""
                };
                failures.Add(failure);
            }
        }

        return Ok(failures);
    }
}

/// <summary>
/// Performance summary metrics.
/// </summary>
public class PerformanceSummary
{
    /// <summary>
    /// Period in days.
    /// </summary>
    public int PeriodDays { get; set; }

    /// <summary>
    /// Total number of requests in the period.
    /// </summary>
    public int TotalRequests { get; set; }

    /// <summary>
    /// Average latency in milliseconds.
    /// </summary>
    public double AverageLatencyMs { get; set; }

    /// <summary>
    /// Median latency in milliseconds.
    /// </summary>
    public double MedianLatencyMs { get; set; }

    /// <summary>
    /// Average token usage.
    /// </summary>
    public double AverageTokensUsed { get; set; }

    /// <summary>
    /// Average accuracy score (0-1).
    /// </summary>
    public double AverageAccuracy { get; set; }

    /// <summary>
    /// Minimum latency in milliseconds.
    /// </summary>
    public double MinLatencyMs { get; set; }

    /// <summary>
    /// Maximum latency in milliseconds.
    /// </summary>
    public double MaxLatencyMs { get; set; }

    /// <summary>
    /// Minimum token usage.
    /// </summary>
    public double MinTokensUsed { get; set; }

    /// <summary>
    /// Maximum token usage.
    /// </summary>
    public double MaxTokensUsed { get; set; }
}

/// <summary>
/// Failed request detail.
/// </summary>
public class FailureDetail
{
    /// <summary>
    /// Application Insights item ID.
    /// </summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// Request name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Timestamp of the request.
    /// </summary>
    public DateTime Timestamp { get; set; }

    /// <summary>
    /// Duration of the request.
    /// </summary>
    public double Duration { get; set; }

    /// <summary>
    /// Result code.
    /// </summary>
    public int ResultCode { get; set; }

    /// <summary>
    /// Whether the request was successful.
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Request URL.
    /// </summary>
    public string Url { get; set; } = string.Empty;

    /// <summary>
    /// Azure OpenAI deployment name.
    /// </summary>
    public string Deployment { get; set; } = string.Empty;

    /// <summary>
    /// Error message if the request failed.
    /// </summary>
    public string ErrorMessage { get; set; } = string.Empty;
}