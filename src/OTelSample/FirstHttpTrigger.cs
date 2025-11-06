using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using System.Net.Http;

namespace OTelSample;

public class FirstHttpTrigger
{
    private readonly ILogger<FirstHttpTrigger> _logger;
    private readonly IHttpClientFactory _httpClientFactory;

    public FirstHttpTrigger(ILogger<FirstHttpTrigger> logger, IHttpClientFactory httpClientFactory)
    {
        _logger = logger;
        _httpClientFactory = httpClientFactory;
    }

    [Function("FirstHttpTrigger")]
    public async Task<IActionResult> Run(
         [HttpTrigger(AuthorizationLevel.Anonymous, "get", "post")] HttpRequestData req)
    {
        _logger.LogInformation("FirstHttpTrigger function processed a request.");

        // Build base URI from the incoming request
        // Take the full incoming URL as string
        var incomingUrl = req.Url.AbsoluteUri;
        // Split at "/api/" and rebuild the base
        var baseUrl = $"{incomingUrl.Split("/api/")[0]}/api";

        // Append the known route of the second function
        var targetUri = $"{baseUrl}/SecondHttpTrigger";


        // Create HttpClient from factory
        var client = _httpClientFactory.CreateClient();

        // Example call to FunctionB
        var response = await client.GetAsync(targetUri);
        var content = await response.Content.ReadAsStringAsync();

        return new OkObjectResult($"Called SecondHttpTrigger, status: {response.StatusCode}, content: {content}");
    }
}