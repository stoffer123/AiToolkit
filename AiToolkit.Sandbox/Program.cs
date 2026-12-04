using AiToolkit.Builders;
using AiToolkit.Contracts;
using AiToolkit.Providers.OpenAI;
using Microsoft.Extensions.Configuration;
using AiToolkit.Embeddings;
using OpenAI.Embeddings;
using OpenAI.Responses;

var config = new ConfigurationBuilder()
    .AddUserSecrets<Program>()
    .AddEnvironmentVariables()
    .Build();

string openAiApiKey = config["OpenAI:ApiKey"]
    ?? throw new InvalidOperationException("OpenAI API key is missing. Set 'OpenAI:ApiKey' in user secrets.");

IAiService ai = new OpenAiService(new ResponsesClient(openAiApiKey));

// Run with "dotnet run -- embeddings" to try embeddings instead of the meal planner
if (args.Contains("embeddings"))
{
    IEmbeddingService embeddings = new OpenAiEmbeddingService(
        new EmbeddingClient(OpenAiModels.TextEmbedding3Small, openAiApiKey));

    string question = "Får jeg noget ekstra, når vi ligger i felten en uge?";
    string[] texts =
    [
        "Ved tjeneste uden for garnisonen ydes et tillæg pr. påbegyndt døgn.",
        "Kantinen har åbent fra kl. 7 til kl. 15 på hverdage.",
        "§ 12. Konstabler i udsendelse har ret til frihed efter hjemkomst.",
    ];

    float[] questionVector = await embeddings.EmbedAsync(question);
    IReadOnlyList<float[]> textVectors = await embeddings.EmbedManyAsync(texts);

    Console.WriteLine($"Model: {embeddings.Model}, dimensions: {embeddings.Dimensions}");
    Console.WriteLine($"Question: {question}");
    Console.WriteLine();
    for (int i = 0; i < texts.Length; i++)
        Console.WriteLine($"  {VectorMath.CosineSimilarity(questionVector, textVectors[i]):F3}  {texts[i]}");

    return;
}

// List the models the toolkit supports
Console.WriteLine("Supported models:");
foreach (var m in ai.SupportedModels)
{
    Console.WriteLine($"  {m.Id,-14} sampling: {m.SupportsSampling,-5} reasoning: {m.SupportsReasoning,-5}"
        + (m.IsDeprecated ? $"  shuts down {m.ShutdownDate}" : ""));
}
Console.WriteLine();

AiRequest request = new PromptBuilder(OpenAiModels.Gpt6Luna)
    .WithInstructions("""
        You are a meal planner for a family of 2 adults and 2 children (aged 4 and 2).
        The family is allergic to lactose and gluten.
        Hard cheeses are tolerated.
        Respond in Danish.
        """)
    .WithReasoningEffort(ReasoningEffort.Low)
    .WithMaxOutputTokens(4000)
    .AddUserMessage("""
        Create a 4-day meal plan.
        Make it child-friendly, and include pasta where possible.
        Add a lunch suggestion for each day.
        Finish with a combined shopping list.
        """)
    .Build();

AiResult result = await ai.GetResultAsync(request);
Console.WriteLine(result.Text);
Console.WriteLine();
Console.WriteLine($"Model: {result.Model}, time: {result.Duration.TotalSeconds:F1} s");
Console.WriteLine($"Tokens: {result.Usage.InputTokens} in, {result.Usage.OutputTokens} out " +
    $"(of which {result.Usage.ReasoningTokens} reasoning), {result.Usage.TotalTokens} total");