using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.ApplicationInsights;
using Azure.AI.OpenAI;

namespace EvalSphere.WebApi.Controllers;

/// <summary>
/// Controller for comparing Azure OpenAI model versions on identical prompts and reference answers.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class CompareController : ControllerBase
{
    private readonly AzureOpenAIClient _openAIClient;
    private readonly TelemetryClient _telemetry;

    public CompareController(AzureOpenAIClient openAIClient, TelemetryClient telemetry)
    {
        _openAIClient = openAIClient;
        _telemetry = telemetry;
    }

    /// <summary>
    /// Compares two Azure OpenAI model deployments on identical prompts with reference answers.
    /// </summary>
    /// <param name="request">The comparison request containing prompts, reference answers, and model deployments.</param>
    /// <returns>Comparison results including accuracy, latency, and token usage.</returns>
    [HttpPost("models")]
    public async Task<ActionResult<ComparisonResult>> CompareModels([FromBody] ModelComparisonRequest request)
    {
        if (request == null || string.IsNullOrEmpty(request.Prompt))
        {
            return BadRequest("Prompt is required");
        }

        var results = new List<ModelResult>();

        foreach (var deployment in request.Deployments)
        {
            try
            {
                var modelResult = await CompareSingleModelAsync(deployment, request.Prompt, request.ReferenceAnswer);
                results.Add(modelResult);
            }
            catch (Exception ex)
            {
                // Trace failed request in Application Insights
                _telemetry.TrackException(ex, new Dictionary<string, string>
                {
                    ["Model"] = deployment,
                    ["PromptLength"] = request.Prompt.Length.ToString()
                });
                
                results.Add(new ModelResult
                {
                    Deployment = deployment,
                    Success = false,
                    ErrorMessage = ex.Message,
                    Latency = 0,
                    TokensUsed = 0,
                    Accuracy = 0
                });
            }
        }

        // Calculate summary statistics
        var successfulResults = results.Where(r => r.Success).ToList();
        var avgLatency = successfulResults.Count > 0
            ? successfulResults.Average(r => r.Latency)
            : 0;
        var avgTokens = successfulResults.Count > 0
            ? successfulResults.Average(r => r.TokensUsed)
            : 0;
        var overallAccuracy = successfulResults.Count > 0
            ? successfulResults.Average(r => r.Accuracy)
            : 0;

        var comparisonResult = new ComparisonResult
        {
            Prompt = request.Prompt,
            ReferenceAnswer = request.ReferenceAnswer,
            ModelComparisons = results,
            AverageLatency = avgLatency,
            AverageTokensUsed = avgTokens,
            OverallAccuracy = overallAccuracy,
            ComparisonTimestamp = DateTime.UtcNow
        };

        return Ok(comparisonResult);
    }

    private async Task<ModelResult> CompareSingleModelAsync(string deploymentName, string prompt, string referenceAnswer)
    {
        var stopwatch = Stopwatch.StartNew();
        
        var options = new ChatCompletionOptions
        {
            MaxTokens = 500,
            Temperature = 0.7f,
            DeploymentName = deploymentName
        };

        var systemMessage = new ChatMessageSystemMessage("You are a helpful assistant. Provide accurate and concise answers.");
        var userMessage = new ChatUserMessage(prompt);
        
        var response = await _openAIClient.GetChatCompletionsAsync(
            deployment: deploymentName,
            messages: new[] { systemMessage, userMessage },
            options: options
        );

        stopwatch.Stop();

        if (response.Value == null || response.Value.Choices == null || response.Value.Choices.Count == 0)
        {
            throw new Exception("No response from model");
        }

        var generatedAnswer = response.Value.Choices[0].Message.Content;
        
        // Calculate accuracy based on similarity to reference answer
        var accuracy = CalculateAccuracy(generatedAnswer, referenceAnswer);

        return new ModelResult
        {
            Deployment = deploymentName,
            Success = true,
            GeneratedAnswer = generatedAnswer,
            ReferenceAnswer = referenceAnswer,
            Accuracy = accuracy,
            Latency = stopwatch.ElapsedMilliseconds,
            TokensUsed = response.Value.Usage?.TotalTokenCount ?? 0,
            ResponseId = response.Value.Id
        };
    }

    private static double CalculateAccuracy(string generated, string reference)
    {
        if (string.IsNullOrEmpty(generated) || string.IsNullOrEmpty(reference))
            return 0;

        // Simple accuracy calculation based on word overlap
        var genWords = generated.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var refWords = reference.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        
        if (refWords.Length == 0) return 0;

        var matchingWords = 0;
        foreach (var word in genWords)
        {
            if (refWords.Contains(word, StringComparer.OrdinalIgnoreCase))
            {
                matchingWords++;
            }
        }

        return (double)matchingWords / refWords.Length;
    }
}

/// <summary>
/// Request model for model comparison.
/// </summary>
public class ModelComparisonRequest
{
    /// <summary>
    /// The prompt to send to the models.
    /// </summary>
    [JsonProperty("prompt")]
    public string Prompt { get; set; } = string.Empty;

    /// <summary>
    /// The reference answer for accuracy comparison.
    /// </summary>
    [JsonProperty("referenceAnswer")]
    public string ReferenceAnswer { get; set; } = string.Empty;

    /// <summary>
    /// List of Azure OpenAI deployment names to compare.
    /// </summary>
    [JsonProperty("deployments")]
    public List<string> Deployments { get; set; } = new();
}

/// <summary>
/// Result for a single model deployment comparison.
/// </summary>
public class ModelResult
{
    /// <summary>
    /// The deployment name.
    /// </summary>
    [JsonProperty("deployment")]
    public string Deployment { get; set; } = string.Empty;

    /// <summary>
    /// Whether the request was successful.
    /// </summary>
    [JsonProperty("success")]
    public bool Success { get; set; }

    /// <summary>
    /// The generated answer from the model.
    /// </summary>
    [JsonProperty("generatedAnswer")]
    public string? GeneratedAnswer { get; set; }

    /// <summary>
    /// The reference answer for comparison.
    /// </summary>
    [JsonProperty("referenceAnswer")]
    public string ReferenceAnswer { get; set; } = string.Empty;

    /// <summary>
    /// Accuracy score (0-1) based on comparison with reference answer.
    /// </summary>
    [JsonProperty("accuracy")]
    public double Accuracy { get; set; }

    /// <summary>
    /// Latency in milliseconds.
    /// </summary>
    [JsonProperty("latency")]
    public long Latency { get; set; }

    /// <summary>
    /// Token usage count.
    /// </summary>
    [JsonProperty("tokensUsed")]
    public int TokensUsed { get; set; }

    /// <summary>
    /// Response ID from the model.
    /// </summary>
    [JsonProperty("responseId")]
    public string? ResponseId { get; set; }

    /// <summary>
    /// Error message if the request failed.
    /// </summary>
    [JsonProperty("errorMessage")]
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// Overall comparison result.
/// </summary>
public class ComparisonResult
{
    /// <summary>
    /// The original prompt.
    /// </summary>
    [JsonProperty("prompt")]
    public string Prompt { get; set; } = string.Empty;

    /// <summary>
    /// The reference answer.
    /// </summary>
    [JsonProperty("referenceAnswer")]
    public string ReferenceAnswer { get; set; } = string.Empty;

    /// <summary>
    /// Individual model comparison results.
    /// </summary>
    [JsonProperty("modelComparisons")]
    public List<ModelResult> ModelComparisons { get; set; } = new();

    /// <summary>
    /// Average latency across all successful models in milliseconds.
    /// </summary>
    [JsonProperty("averageLatency")]
    public double AverageLatency { get; set; }

    /// <summary>
    /// Average token usage across all successful models.
    /// </summary>
    [JsonProperty("averageTokensUsed")]
    public double AverageTokensUsed { get; set; }

    /// <summary>
    /// Overall accuracy across all successful models (0-1).
    /// </summary>
    [JsonProperty("overallAccuracy")]
    public double OverallAccuracy { get; set; }

    /// <summary>
    /// Timestamp of the comparison.
    /// </summary>
    [JsonProperty("comparisonTimestamp")]
    public DateTime ComparisonTimestamp { get; set; }
}