using OpenAI.Chat;
using AndroMind.Models;

namespace AndroMind.Services;

/// <summary>
/// Interface for Language Model services.
/// </summary>
public interface ILLMService
{
    Task<string> ProcessCommandAsync(string userInput, DeviceState? currentState = null);
    Task<ActionPlan> GenerateActionPlanAsync(string goal, DeviceState currentState);
    Task<bool> AnalyzeScreenshotAsync(byte[] screenshot, string instruction);
    bool IsConfigured { get; }
    string CurrentProvider { get; }
}

/// <summary>
/// Service for integrating with various LLM providers.
/// </summary>
public class LLMService : ILLMService
{
    private readonly string? _openAiApiKey;
    private readonly string? _geminiApiKey;
    private ChatClient? _chatClient;

    public bool IsConfigured => !string.IsNullOrEmpty(_openAiApiKey) || !string.IsNullOrEmpty(_geminiApiKey);
    public string CurrentProvider { get; private set; } = "None";

    public LLMService()
    {
        // In a real app, these would come from secure configuration
        _openAiApiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY");
        _geminiApiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");

        InitializeClient();
    }

    private void InitializeClient()
    {
        if (!string.IsNullOrEmpty(_openAiApiKey))
        {
            _chatClient = new ChatClient("gpt-4", _openAiApiKey);
            CurrentProvider = "OpenAI GPT-4";
        }
        // Add Gemini support later
        // else if (!string.IsNullOrEmpty(_geminiApiKey))
        // {
        //     // Initialize Gemini client
        //     CurrentProvider = "Google Gemini";
        // }
    }

    /// <summary>
    /// Processes a natural language command and returns instructions for the device.
    /// </summary>
    public async Task<string> ProcessCommandAsync(string userInput, DeviceState? currentState = null)
    {
        if (_chatClient == null)
            throw new InvalidOperationException("LLM service is not configured. Please set API keys.");

        var systemPrompt = BuildSystemPrompt(currentState);
        var userPrompt = $"User command: {userInput}";

        try
        {
            var messages = new List<OpenAI.Chat.ChatMessage>
            {
                new SystemChatMessage(systemPrompt),
                new UserChatMessage(userPrompt)
            };

            var response = await _chatClient.CompleteChatAsync(messages);
            return response.Value.Content[0].Text;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to process command: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Generates a detailed action plan for achieving a goal.
    /// </summary>
    public async Task<ActionPlan> GenerateActionPlanAsync(string goal, DeviceState currentState)
    {
        if (_chatClient == null)
            throw new InvalidOperationException("LLM service is not configured.");

        var systemPrompt = @"
You are an Android automation expert. Given a goal and current device state, create a detailed action plan.
Return your response as JSON in this format:
{
  ""steps"": [
    {
      ""id"": 1,
      ""action"": ""tap"",
      ""description"": ""Tap on Settings icon"",
      ""parameters"": {
        ""x"": 100,
        ""y"": 200
      }
    }
  ],
  ""estimatedDuration"": ""30 seconds"",
  ""confidence"": 0.9
}

Available actions: tap, swipe, type, wait, screenshot, back, home";

        var userPrompt = $@"
Goal: {goal}
Current device state: {currentState?.RawState}

Create a step-by-step action plan to achieve this goal.";

        try
        {
            var messages = new List<OpenAI.Chat.ChatMessage>
            {
                new SystemChatMessage(systemPrompt),
                new UserChatMessage(userPrompt)
            };

            var response = await _chatClient.CompleteChatAsync(messages);
            var jsonResponse = response.Value.Content[0].Text;

            // Parse the JSON response into ActionPlan
            // For now, return a simple plan
            return new ActionPlan
            {
                Goal = goal,
                Steps = new List<ActionStep>
                {
                    new ActionStep
                    {
                        Id = 1,
                        Action = "tap",
                        Description = "Processing command...",
                        Parameters = new Dictionary<string, object>()
                    }
                },
                EstimatedDuration = TimeSpan.FromSeconds(30),
                Confidence = 0.8
            };
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to generate action plan: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Analyzes a screenshot to understand the current screen state.
    /// </summary>
    public async Task<bool> AnalyzeScreenshotAsync(byte[] screenshot, string instruction)
    {
        if (_chatClient == null)
            return false;

        // This would require vision-capable model like GPT-4V
        // For now, return a placeholder
        await Task.Delay(100);
        return true;
    }

    private string BuildSystemPrompt(DeviceState? currentState)
    {
        return @"
You are AndroMind, an expert Android automation assistant. Your role is to help users control their Android devices through natural language commands.

Key capabilities:
- Control any Android app through touch, swipe, and text input
- Navigate the Android interface intelligently
- Understand context and user intent
- Provide clear, actionable instructions

Guidelines:
1. Always be helpful and precise
2. Break down complex tasks into simple steps
3. Prioritize user safety and privacy
4. Ask for clarification if the command is ambiguous
5. Explain what you're going to do before taking action

Current device state: " + (currentState?.IsConnected == true ? "Connected and ready" : "Not connected") + @"

Respond with clear instructions for what actions to take on the device.";
    }
}