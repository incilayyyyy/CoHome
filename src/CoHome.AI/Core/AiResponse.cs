namespace CoHome.AI.Core;

/// <summary>Modelin yanıtı.</summary>
public record AiResponse(string Text, string Provider, string Model, long DurationMs);
