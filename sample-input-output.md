# EvalSphere – Sample Input/Output

## Sample Comparison Request

```json
POST /api/compare/models
Content-Type: application/json

{
  "prompt": "Explain the concept of machine learning in simple terms.",
  "referenceAnswer": "Machine learning is a type of artificial intelligence that allows computers to learn from data without being explicitly programmed.",
  "deployments": ["gpt-4o", "gpt-4", "gpt-35-turbo"]
}
```

## Sample Successful Response

```json
{
  "prompt": "Explain the concept of machine learning in simple terms.",
  "referenceAnswer": "Machine learning is a type of artificial intelligence that allows computers to learn from data without being explicitly programmed.",
  "modelComparisons": [
    {
      "deployment": "gpt-4o",
      "success": true,
      "generatedAnswer": "Machine learning is a branch of artificial intelligence that enables systems to learn and improve from experience without being explicitly programmed. Instead of following rigid instructions, machine learning algorithms build a mathematical model based on sample data, known as \"training data,\" to make predictions or decisions.",
      "accuracy": 0.86,
      "latency": 1450,
      "tokensUsed": 89,
      "responseId": "req-001"
    },
    {
      "deployment": "gpt-4",
      "success": true,
      "generatedAnswer": "Machine learning is a type of artificial intelligence that provides computers with the ability to learn from data. A computer program is said to learn from experience E with respect to some class of tasks T and performance measure P, if its performance at tasks in T, as measured by P, improves with experience E.",
      "accuracy": 0.91,
      "latency": 1120,
      "tokensUsed": 76,
      "responseId": "req-002"
    },
    {
      "deployment": "gpt-35-turbo",
      "success": true,
      "generatedAnswer": "Machine learning is a way to teach computers to learn from data. Instead of programming them with specific rules, we feed them data and let them find patterns. It's like showing a child many pictures of cats until they can recognize a cat on their own.",
      "accuracy": 0.78,
      "latency": 680,
      "tokensUsed": 55,
      "responseId": "req-003"
    }
  ],
  "averageLatency": 1083.33,
  "averageTokensUsed": 73.33,
  "overallAccuracy": 0.85,
  "comparisonTimestamp": "2024-01-15T10:30:00Z"
}
```

## Sample Error Response (Model Failure)

```json
{
  "error": "Model deployment not found or API error",
  "details": "The requested deployment 'invalid-deployment' could not be found. Please verify the deployment name in your Azure OpenAI resource.",
  "timestamp": "2024-01-15T10:30:05Z"
}
```

## Performance Summary Sample

```json
GET /api/summary/performance?days=7
```

```json
{
  "periodDays": 7,
  "totalRequests": 156,
  "averageLatencyMs": 985.5,
  "medianLatencyMs": 890,
  "averageTokensUsed": 45.2,
  "minTokensUsed": 12,
  "maxTokensUsed": 150,
  "averageAccuracy": 0.82,
  "minLatencyMs": 450,
  "maxLatencyMs": 2850
}
```

## Failed Requests Sample

```json
GET /api/summary/failures?days=7
```

```json
[
  {
    "id": "00000000-0000-0000-0000-000000000001",
    "name": "OpenAIRequest",
    "timestamp": "2024-01-15T08:15:30Z",
    "duration": 5000,
    "resultCode": 404,
    "success": false,
    "url": "https://api.openai.com/v1/chat/completions",
    "deployment": "gpt-4o",
    "errorMessage": "Deployment not found"
  },
  {
    "id": "00000000-0000-0000-0000-000000000002",
    "name": "OpenAIRequest",
    "timestamp": "2024-01-15T09:22:15Z",
    "duration": 3000,
    "resultCode": 429,
    "success": false,
    "url": "https://api.openai.com/v1/chat/completions",
    "deployment": "gpt-35-turbo",
    "errorMessage": "Rate limit exceeded"
  }
]
```