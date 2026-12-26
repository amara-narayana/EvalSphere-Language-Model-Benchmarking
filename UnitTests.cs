using Xunit;
using EvalSphere.WebApi.Controllers;
using EvalSphere.WebApi.Models;
using System.Text.Json;

namespace EvalSphere.Tests;

/// <summary>
/// Unit tests for the CompareController model comparison logic.
/// </summary>
public class CompareControllerTests
{
    /// <summary>
    /// Calculates accuracy with exact word match.
    /// </summary>
    [Fact]
    public void CalculateAccuracy_ExactMatch_ReturnsOne()
    {
        // Arrange
        var controller = new CompareController(null!, null!);
        var generated = "The capital of France is Paris";
        var reference = "The capital of France is Paris";

        // Act
        var accuracy = CompareController.CalculateAccuracy(generated, reference);

        // Assert
        Assert.Equal(1.0, accuracy);
    }

    /// <summary>
    /// Calculates accuracy with partial word overlap.
    /// </summary>
    [Fact]
    public void CalculateAccuracy_PartialOverlap_ReturnsProportion()
    {
        // Arrange
        var controller = new CompareController(null!, null!);
        var generated = "The capital is Paris";
        var reference = "The capital of France is Paris";

        // Act
        var accuracy = CompareController.CalculateAccuracy(generated, reference);

        // Assert - 4 matching words out of 7 reference words = 4/7 ≈ 0.571
        Assert.InRange(accuracy, 0.5, 0.6);
    }

    /// <summary>
    /// Calculates accuracy with no overlap.
    /// </summary>
    [Fact]
    public void CalculateAccuracy_NoOverlap_ReturnsZero()
    {
        // Arrange
        var controller = new CompareController(null!, null!);
        var generated = "The quick brown fox";
        var reference = "The capital of France is Paris";

        // Act
        var accuracy = CompareController.CalculateAccuracy(generated, reference);

        // Assert
        Assert.Equal(0.0, accuracy);
    }

    /// <summary>
    /// Calculates accuracy with empty generated string.
    /// </summary>
    [Fact]
    public void CalculateAccuracy_EmptyGenerated_ReturnsZero()
    {
        // Arrange
        var controller = new CompareController(null!, null!);
        var generated = "";
        var reference = "The capital of France is Paris";

        // Act
        var accuracy = CompareController.CalculateAccuracy(generated, reference);

        // Assert
        Assert.Equal(0.0, accuracy);
    }

    /// <summary>
    /// Calculates accuracy with empty reference string.
    /// </summary>
    [Fact]
    public void CalculateAccuracy_EmptyReference_ReturnsZero()
    {
        // Arrange
        var controller = new CompareController(null!, null!);
        var generated = "The capital is Paris";
        var reference = "";

        // Act
        var accuracy = CompareController.CalculateAccuracy(generated, reference);

        // Assert
        Assert.Equal(0.0, accuracy);
    }

    /// <summary>
    /// ModelResult can be serialized to JSON.
    /// </summary>
    [Fact]
    public void ModelResult_Serialization_RoundTrips()
    {
        // Arrange
        var result = new ModelResult
        {
            Deployment = "gpt-4o",
            Success = true,
            Accuracy = 0.95,
            Latency = 1250,
            TokensUsed = 50,
            GeneratedAnswer = "Paris is the capital.",
            ReferenceAnswer = "Paris",
            ResponseId = "test-123"
        };

        // Act
        var json = JsonSerializer.Serialize(result);
        var deserialized = JsonSerializer.Deserialize<ModelResult>(json);

        // Assert
        Assert.NotNull(deserialized);
        Assert.Equal(result.Deployment, deserialized!.Deployment);
        Assert.Equal(result.Success, deserialized.Success);
        Assert.Equal(result.Accuracy, deserialized.Accuracy);
        Assert.Equal(result.Latency, deserialized.Latency);
        Assert.Equal(result.TokensUsed, deserialized.TokensUsed);
        Assert.Equal(result.GeneratedAnswer, deserialized.GeneratedAnswer);
        Assert.Equal(result.ReferenceAnswer, deserialized.ReferenceAnswer);
        Assert.Equal(result.ResponseId, deserialized.ResponseId);
    }

    /// <summary>
    /// ComparisonResult can be serialized to JSON.
    /// </summary>
    [Fact]
    public void ComparisonResult_Serialization_RoundTrips()
    {
        // Arrange
        var result = new ComparisonResult
        {
            Prompt = "What is the capital?",
            ReferenceAnswer = "Paris",
            AverageLatency = 1000.0,
            AverageTokensUsed = 25.0,
            OverallAccuracy = 0.9,
            ComparisonTimestamp = DateTime.UtcNow
        };
        result.ModelComparisons.Add(new ModelResult
        {
            Deployment = "gpt-4o",
            Success = true,
            Accuracy = 0.95,
            Latency = 1200,
            TokensUsed = 50
        });

        // Act
        var json = JsonSerializer.Serialize(result);
        var deserialized = JsonSerializer.Deserialize<ComparisonResult>(json);

        // Assert
        Assert.NotNull(deserialized);
        Assert.Equal(result.Prompt, deserialized!.Prompt);
        Assert.Equal(result.ReferenceAnswer, deserialized.ReferenceAnswer);
        Assert.Equal(result.AverageLatency, deserialized.AverageLatency);
        Assert.Equal(result.AverageTokensUsed, deserialized.AverageTokensUsed);
        Assert.Equal(result.OverallAccuracy, deserialized.OverallAccuracy);
        Assert.Single(deserialized.ModelComparisons);
    }
}