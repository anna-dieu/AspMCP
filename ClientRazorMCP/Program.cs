using Azure;
using Azure.AI.OpenAI;
using Azure.Identity;
using Microsoft.Extensions.AI;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();

// Add HttpClient for MCP communication
builder.Services.AddHttpClient();

var endpoint = builder.Configuration["AI:Endpoint"];
var apiKey = builder.Configuration["AI:ApiKey"];
var model = builder.Configuration["AI:ModelName"];

// Configure the chat client for Azure OpenAI
builder.Services.AddChatClient(services =>
  new ChatClientBuilder(
    !string.IsNullOrEmpty(apiKey)
      ? new AzureOpenAIClient(new Uri(endpoint!), new AzureKeyCredential(apiKey))
        .GetChatClient(model).AsIChatClient()
      : new AzureOpenAIClient(new Uri(endpoint!), new DefaultAzureCredential())
        .GetChatClient(model).AsIChatClient()
  )
  .UseFunctionInvocation()
  .Build());

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();
