using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.AI;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ClientRazorMCP.Pages
{
    public class ChatModel : PageModel
    {
        private readonly IChatClient _chatClient;
        private readonly IConfiguration _configuration;
        private readonly ILogger<ChatModel> _logger;
        private readonly IHttpClientFactory _httpClientFactory;
        private string _mcpSessionId;

        [BindProperty]
        public string Message { get; set; } = string.Empty;

        [BindProperty]
        public new string Response { get; set; } = string.Empty;

        [TempData]
        public string? ChatHistory { get; set; }

        public List<string> ChatMessages => string.IsNullOrEmpty(ChatHistory)
            ? new List<string>()
            : JsonSerializer.Deserialize<List<string>>(ChatHistory) ?? new List<string>();

        public ChatModel(IChatClient chatClient, IConfiguration configuration, ILogger<ChatModel> logger, IHttpClientFactory httpClientFactory)
        {
            _chatClient = chatClient;
            _configuration = configuration;
            _logger = logger;
            _httpClientFactory = httpClientFactory;
            _mcpSessionId = Guid.NewGuid().ToString();
        }

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (string.IsNullOrEmpty(Message))
            {
                return Page();
            }

            try
            {
                // Get the MCP service URI
                var mcpServiceUri = _configuration["AI:MCPServiceUri"];
                
                // Create an HTTP client to communicate with the MCP server
                var httpClient = _httpClientFactory.CreateClient();
                
                // First, create an MCP session if we don't have one
                if (string.IsNullOrEmpty(TempData["McpSessionId"] as string))
                {
                    // Create a new session by sending a POST request to the SSE endpoint
                    using var sessionRequest = new HttpRequestMessage(HttpMethod.Post, mcpServiceUri);
                    sessionRequest.Headers.Add("Accept", "text/event-stream");
                    
                    using var sessionResponse = await httpClient.SendAsync(
                        sessionRequest, HttpCompletionOption.ResponseHeadersRead);
                    
                    if (sessionResponse.IsSuccessStatusCode)
                    {
                        // Extract session ID from response headers
                        if (sessionResponse.Headers.TryGetValues("Mcp-Session-Id", out var sessionIds))
                        {
                            _mcpSessionId = sessionIds.FirstOrDefault() ?? Guid.NewGuid().ToString();
                            TempData["McpSessionId"] = _mcpSessionId;
                            _logger.LogInformation("Created MCP session: {SessionId}", _mcpSessionId);
                        }
                    }
                    else
                    {
                        var error = await sessionResponse.Content.ReadAsStringAsync();
                        throw new Exception($"Failed to create MCP session: {error}");
                    }
                }
                else
                {
                    _mcpSessionId = TempData["McpSessionId"] as string ?? Guid.NewGuid().ToString();
                    TempData["McpSessionId"] = _mcpSessionId;
                    TempData.Keep("McpSessionId");
                }
                
                // Now use the MCP session for chat
                using var chatRequest = new HttpRequestMessage(HttpMethod.Post, mcpServiceUri);
                chatRequest.Headers.Add("Mcp-Session-Id", _mcpSessionId);
                chatRequest.Headers.Add("Content-Type", "application/json");
                
                // Create the JSON-RPC request to send to the MCP server
                var jsonRpcRequest = new
                {
                    jsonrpc = "2.0",
                    id = Guid.NewGuid().ToString(),
                    method = "mcp.chat.completions",
                    @params = new
                    {
                        messages = new[]
                        {
                            new 
                            { 
                                role = "system", 
                                content = "You are a helpful assistant that can help with beverage information. " +
                                "You have access to a beverage database with information about different drinks, " +
                                "their calories, and caffeine content. You can search beverages, filter by calories, " +
                                "find drinks with specific caffeine content, and provide nutritional information."
                            },
                            new { role = "user", content = Message }
                        }
                    }
                };
                
                chatRequest.Content = new StringContent(
                    JsonSerializer.Serialize(jsonRpcRequest), 
                    Encoding.UTF8, 
                    "application/json");
                
                // Send the request to the MCP server and read the response
                var result = new StringBuilder();
                
                // For simplicity, we'll fall back to using the AI client directly if the MCP request fails
                try
                {
                    using var chatResponse = await httpClient.SendAsync(chatRequest);
                    if (chatResponse.IsSuccessStatusCode)
                    {
                        var jsonResponse = await chatResponse.Content.ReadAsStringAsync();
                        // Parse the response and extract the content
                        var responseJson = JsonNode.Parse(jsonResponse);
                        Response = responseJson?["result"]?["message"]?["content"]?.GetValue<string>() ?? 
                                  "No response content received from the MCP server.";
                    }
                    else
                    {
                        // If there's an error with the MCP server, fall back to direct AI client
                        throw new Exception($"MCP server error: {await chatResponse.Content.ReadAsStringAsync()}");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to use MCP server, falling back to direct AI client");
                    
                    // Fall back to direct AI client
                    var messages = new List<ChatMessage>
                    {
                        new ChatMessage(ChatRole.System, 
                            "You are a helpful assistant that can help with beverage information. " +
                            "You have access to a beverage database with information about different drinks, " +
                            "their calories, and caffeine content. You can search beverages, filter by calories, " +
                            "find drinks with specific caffeine content, and provide nutritional information."),
                        new ChatMessage(ChatRole.User, Message)
                    };
                    
                    // Get response from the AI client
                    await foreach (var update in _chatClient.GetStreamingResponseAsync(
                        messages,
                        new() { }))
                    {
                        result.Append(update);
                    }
                    
                    Response = result.ToString();
                }
                
                // Update chat history
                var history = ChatMessages;
                history.Add($"User: {Message}");
                history.Add($"Assistant: {Response}");
                
                // Keep only the last 10 messages to avoid session size issues
                if (history.Count > 10)
                {
                    history = history.Skip(history.Count - 10).ToList();
                }
                
                ChatHistory = JsonSerializer.Serialize(history);
                
                Message = string.Empty; // Clear the input
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing chat message");
                Response = $"Error: {ex.Message}";
            }

            return Page();
        }

        public IActionResult OnPostClear()
        {
            ChatHistory = string.Empty;
            Response = string.Empty;
            Message = string.Empty;
            return Page();
        }
    }
}