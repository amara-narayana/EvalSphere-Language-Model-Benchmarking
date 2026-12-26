# EvalSphere – Language Model Benchmarking

**EvalSphere** is an ASP.NET Core Web API for benchmarking and comparing Azure OpenAI language model deployments. It enables teams to evaluate model quality, latency, and token usage across different deployments on identical prompts, with full Application Insights integration for tracing and analytics.

## Core Features

- **Model Comparison**: Compare multiple Azure OpenAI deployment versions on identical prompts
- **Accuracy Metrics**: Word-overlap similarity scoring against reference answers (0-1 scale)
- **Latency Tracking**: Millisecond-level response time measurement
- **Token Usage**: Input/output token consumption per request
- **Application Insights Integration**: Full telemetry for failed requests, error tracing, and performance metrics
- **CORS-enabled**: Ready for frontend integration

## Architecture

```mermaid
graph TD
    subgraph "Azure OpenAI Layer"
        OA1[Deployment: gpt-4o] -->|API Calls| OAClient[AzureOpenAIClient]
        OA2[Deployment: gpt-4] -->|API Calls| OAClient
        OA3[Deployment: gpt-35-turbo] -->|API Calls| OAClient
    end

    subgraph "EvalSphere API Layer"
        direction TB
        Comparator[CompareController] -->|Prompts| OAClient
        Summary[SummaryController] -->|Queries| AppInsights[Application Insights]
        ErrorHandler[ErrorController] -->|Traces| AppInsights
    end

    subgraph "Monitoring Layer"
        AppInsights -->|Metrics| Dashboard[PowerBI / Grafana]
        AppInsights -->|Traces| Debug[Kusto Query]
    end

    style OAClient fill:#e1f5fe,stroke:#01579b
    style Comparator fill:#fff3e0,stroke:#ef6c00
    style Summary fill:#e8f5e9,stroke:#2e7d32
    style ErrorHandler fill:#ffebee,stroke:#c62828
```

## Quick Start

### Prerequisites

- .NET 9.0 SDK
- Azure OpenAI resource with deployments (gpt-4o, gpt-4, gpt-35-turbo)
- Application Insights resource enabled in Azure

### Installation

```bash
# 1. Clone the repository
git clone https://github.com/amara-narayana/EvalSphere-Language-Model-Benchmarking.git

# 2. Navigate to the API project
cd EvalSphere-Language-Model-Benchmarking/EvalSphere.WebApi

# 3. Restore dependencies
dotnet restore

# 4. Build the project
dotnet build

# 5. Run the application
dotnet run
```

The API will be available at `https://localhost:5001` (or http://localhost:5000).

### Configuration

Add your Azure settings to `appsettings.json`:

```json
{
  "AzureOpenAI": {
    "Endpoint": "https://your-resource.openai.azure.com/",
    "Key": "your-api-key-or-use-managed-identity",
    "DeploymentName": "gpt-4o"
  },
  "ApplicationInsights": {
    "InstrumentationKey": "your-ikey"
  }
}
```

### API Usage Examples

#### Compare Model Deployments

```bash
curl -X POST "https://localhost:5001/api/compare/models" \
  -H "Content-Type: application/json" \
  -d '{
    "prompt": "What is the capital of France?",
    "referenceAnswer": "Paris",
    "deployments": ["gpt-4o", "gpt-4", "gpt-35-turbo"]
  }'
```

**Response:**

```json
{
  "prompt": "What is the capital of France?",
  "referenceAnswer": "Paris",
  "modelComparisons": [
    {
      "deployment": "gpt-4o",
      "success": true,
      "generatedAnswer": "Paris is the capital of France.",
      "accuracy": 1.0,
      "latency": 1250,
      "tokensUsed": 24,
      "responseId": "12345678-1234-1234-1234-123456789012"
    },
    {
      "deployment": "gpt-4",
      "success": true,
      "generatedAnswer": "Paris",
      "accuracy": 1.0,
      "latency": 980,
      "tokensUsed": 12,
      "responseId": "87654321-4321-4321-4321-210987654321"
    },
    {
      "deployment": "gpt-35-turbo",
      "success": true,
      "generatedAnswer": "The capital is Paris.",
      "accuracy": 1.0,
      "latency": 650,
      "tokensUsed": 15,
      "responseId": "11111111-1111-1111-1111-111111111111"
    }
  ],
  "averageLatency": 960,
  "averageTokensUsed": 17,
  "overallAccuracy": 1.0,
  "comparisonTimestamp": "2024-01-15T10:30:00Z"
}
```

#### Get Performance Summary

```bash
curl -X GET "https://localhost:5001/api/summary/performance?days=7"
```

#### Get Failed Requests

```bash
curl -X GET "https://localhost:5001/api/summary/failures?days=7"
```

#### Health Check

```bash
curl -X GET "https://localhost:5001/api/health"
```

## Project Structure

```
EvalSphere.WebApi/
├── Controllers/          # API endpoints
│   ├── CompareController.cs    # Model comparison logic
│   ├── SummaryController.cs    # Metrics and failure queries
│   └── ErrorController.cs      # Error tracing and handling
├── Program.cs              # Application bootstrap with DI
├── EvalSphere.WebApi.csproj  # Project file with NuGet packages
├── Models/                 # Data model classes
├── .gitignore              # Git ignore rules
└── README.md               # This document
```

## NuGet Packages

- `Microsoft.ApplicationInsights.AspNetCore` (v2.22.0) - Application Insights telemetry
- `Azure.Identity` (v1.12.0) - Azure authentication
- `Azure.AI.OpenAI` (v3.0.0) - Azure OpenAI client
- `Azure.Storage.Blobs` (v12.22.0) - Blob storage support

## Development

### Adding New Model Deployments

Add deployment names to the comparison request body or configure the default deployment in `appsettings.json`:

```json
"AzureOpenAI": {
  "Endpoint": "...",
  "Key": "...",
  "DeploymentName": "gpt-4o"
}
```

### Extending Accuracy Calculation

The default `CalculateAccuracy` method in `CompareController.cs` uses word overlap. To implement more sophisticated metrics (semantic similarity, BLEU, ROUGE, etc.), modify the `CalculateAccuracy` method in `Controllers/CompareController.cs`.

### Adding Database Integration

This project currently uses in-memory model comparison. To add persistent storage:

1. Add Entity Framework Core NuGet packages
2. Create model configuration classes
3. Add a `DbContext` derived class
4. Add migration commands:
   ```bash
   dotnet ef migrations add InitialCreate
   dotnet ef database update
   ```

## CI/CD Pipeline

The project includes GitHub Actions workflow for CI:

```yaml
name: CI

on:
  push:
    branches: [main]
  pull_request:
    branches: [main]

jobs:
  build:
    runs-on: windows-latest
    steps:
      - uses: actions/checkout@v4
      - name: Set up .NET
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '9.0.x'
      - name: Restore dependencies
        run: dotnet restore
      - name: Build
        run: dotnet build --configuration Release
      - name: Test
        run: dotnet test --configuration Release --no-build
```

## Measurable Resume Evidence (Template)

After benchmarking actual models:

> **EvalSphere**
> - Benchmarked **N language models** across **M test prompts**, measuring response accuracy, latency and token consumption
> - Implemented Azure OpenAI API integration processing **X requests/day** with **Y ms average latency**
> - Built Application Insights tracing capturing **Z failed requests** and distinguishing API errors from incorrect model answers
> - Developed comparison engine evaluating accuracy via word-overlap metrics with **A% average accuracy** across deployments

## License

This project is licensed under the MIT License - see the LICENSE file for details.