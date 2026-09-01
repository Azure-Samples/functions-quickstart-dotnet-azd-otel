---
description: This end-to-end .NET sample demonstrates distributed tracing with OpenTelemetry across multiple Azure Functions in a Flex Consumption plan app with Service Bus integration and virtual network security.
page_type: sample
products:
- azure-functions
- azure
urlFragment: functions-quickstart-dotnet-azd-otel
languages:
- csharp
- bicep
- azdeveloper
---

# Azure Functions .NET Service Bus Trigger with OpenTelemetry Distributed Tracing using Azure Developer CLI

This template repository contains a Service Bus trigger reference sample for functions written in .NET (C#) and deployed to Azure using the Azure Developer CLI (`azd`). The sample demonstrates distributed tracing using OpenTelemetry across multiple Azure Functions and includes managed identity and virtual network integration for secure deployment by default. This sample demonstrates these key features:

* **Distributed tracing with OpenTelemetry**. The sample shows how to trace requests across multiple Azure Functions using OpenTelemetry integration, providing end-to-end visibility into function execution flows.
* **Virtual network integration**. The Service Bus that this Flex Consumption app reads events from is secured behind a private endpoint. The function app can read events from it because it is configured with VNet integration. All connections to Service Bus and to the storage account associated with the Flex Consumption app also use managed identity connections instead of connection strings.

This project is designed to run on your local computer. You can also use GitHub Codespaces if available.

This sample demonstrates distributed tracing across multiple Azure Functions with OpenTelemetry integration. The app includes three functions that work together: an HTTP-triggered function that calls a second HTTP function, which then sends a message to Service Bus that triggers a third function. This creates a complete end-to-end tracing scenario that you can observe in Application Insights.

> [!IMPORTANT]
> This sample creates several resources. Make sure to delete the resource group after testing to minimize charges!

## Prerequisites

+ [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
+ [Azure Functions Core Tools](https://learn.microsoft.com/azure/azure-functions/functions-run-local?tabs=v4%2Clinux%2Ccsharp%2Cportal%2Cbash#install-the-azure-functions-core-tools)
+ To use Visual Studio Code to run and debug locally:
  + [Visual Studio Code](https://code.visualstudio.com/)
  + [Azure Functions extension](https://marketplace.visualstudio.com/items?itemName=ms-azuretools.vscode-azurefunctions)
  + [C# Dev Kit extension](https://marketplace.visualstudio.com/items?itemName=ms-dotnettools.csdevkit)
+ [Azure CLI](https://learn.microsoft.com/cli/azure/install-azure-cli) (for deployment)
+ [Azure Developer CLI](https://learn.microsoft.com/azure/developer/azure-developer-cli/install-azd?tabs=winget-windows%2Cbrew-mac%2Cscript-linux&pivots=os-windows)
+ An Azure subscription with Microsoft.Web and Microsoft.App [registered resource providers](https://learn.microsoft.com/azure/azure-resource-manager/management/resource-providers-and-types#register-resource-provider)

## Initialize the local project

You can initialize a project from this `azd` template in one of these ways:

+ Use this `azd init` command from an empty local (root) folder:

    ```shell
    azd init --template functions-quickstart-dotnet-azd-otel
    ```

    Supply an environment name, such as `flexquickstart` when prompted. In `azd`, the environment is used to maintain a unique deployment context for your app.

+ Clone the GitHub template repository locally using the `git clone` command:

    ```shell
    git clone https://github.com/Azure-Samples/functions-quickstart-dotnet-azd-otel.git
    cd functions-quickstart-dotnet-azd-otel
    ```

    You can also clone the repository from your own fork in GitHub.

## Prepare your local environment

1. Navigate to the `src/OTelSample` app folder and create a file in that folder named `local.settings.json` that contains this JSON data:

    ```json
    {
        "IsEncrypted": false,
        "Values": {
            "AzureWebJobsStorage": "UseDevelopmentStorage=true",
            "FUNCTIONS_WORKER_RUNTIME": "dotnet-isolated",
            "ServiceBusConnection__fullyQualifiedNamespace": "",
            "ServiceBusQueueName": "testqueue"
        }
    }
    ```

    > [!NOTE]
    > The `ServiceBusConnection__fullyQualifiedNamespace` will be empty for local development. You'll need an actual Service Bus connection for full testing, which will be provided after deployment to Azure.

## Run your app from the terminal

1. From the `src/OTelSample` folder, run this command to start the Functions host locally:

    ```shell
    func start
    ```

    > [!NOTE]
    > The Service Bus trigger function will start but won't process messages until connected to an actual Service Bus queue. However, you can test the HTTP functions locally.

2. The function will start and display the available functions. You should see output similar to:

    ```
    Functions:
        first_http_function: [GET,POST] http://localhost:7071/api/first_http_function
        second_http_function: [GET,POST] http://localhost:7071/api/second_http_function
        servicebus_queue_trigger: serviceBusTrigger
    ```

3. You can test the HTTP functions locally by calling the endpoint, though the Service Bus functionality requires deployment to Azure for full testing.

4. When you're done, press Ctrl+C in the terminal window to stop the `func` host process.

## Run your app using Visual Studio Code

1. Open the project root folder in Visual Studio Code.
2. Open the `src/OTelSample` folder in the terminal within VS Code.
3. Press **Run/Debug (F5)** to run in the debugger. 
4. The Azure Functions extension will automatically detect your function and start the local runtime.
5. The function will start and be ready to receive Service Bus messages (though local testing requires an actual Service Bus connection).

## Source Code

The function app is defined in the `src/OTelSample` folder and contains three functions that demonstrate distributed tracing across a complete request flow:

### 1. First HTTP Function
```csharp
[Function("first_http_function")]
public async Task<IActionResult> Run(
     [HttpTrigger(AuthorizationLevel.Anonymous, "get", "post")] HttpRequestData req)
{
    _logger.LogInformation("first_http_function function processed a request.");

    // Build base URI from the incoming request
    var incomingUrl = req.Url.AbsoluteUri;
    var baseUrl = $"{incomingUrl.Split("/api/")[0]}/api";
    var targetUri = $"{baseUrl}/second_http_function";

    // Create HttpClient from factory
    var client = _httpClientFactory.CreateClient();

    // Call the second function
    var response = await client.GetAsync(targetUri);
    var content = await response.Content.ReadAsStringAsync();

    return new OkObjectResult($"Called second_http_function, status: {response.StatusCode}, content: {content}");
}
```

### 2. Second HTTP Function
```csharp
[Function("second_http_function")]
public MultiResponse Run([HttpTrigger(AuthorizationLevel.Anonymous, "get", "post")] HttpRequestData req)
{
    _logger.LogInformation("second_http_function function processed a request.");

    return new MultiResponse
    {
        Messages = new string[] { "Hello" },
        HttpResponse = req.CreateResponse(System.Net.HttpStatusCode.OK)
    };
}

public class MultiResponse
{
    [ServiceBusOutput("%ServiceBusQueueName%", Connection = "ServiceBusConnection")]
    public string[]? Messages { get; set; }

    [HttpResult]
    public HttpResponseData? HttpResponse { get; set; }
}
```

### 3. Service Bus Queue Trigger
```csharp
[Function("servicebus_queue_trigger")]
public async Task Run(
    [ServiceBusTrigger("%ServiceBusQueueName%", Connection = "ServiceBusConnection")]
    ServiceBusReceivedMessage message,
    ServiceBusMessageActions messageActions)
{
    _logger.LogInformation("Message ID: {id}", message.MessageId);
    _logger.LogInformation("Message Body: {body}", message.Body);
    _logger.LogInformation("Message Content-Type: {contentType}", message.ContentType);

    // Complete the message
    await messageActions.CompleteMessageAsync(message);
}
```

### Distributed Tracing Flow
This architecture creates a complete distributed tracing scenario:
1. **First HTTP function** receives an HTTP request and calls the second HTTP function
2. **Second HTTP function** responds and sends a message to Service Bus
3. **Service Bus trigger** processes the message

Key aspects of the implementation:

+ **OpenTelemetry integration**: The `Program.cs` file configures OpenTelemetry with Azure Monitor exporter
+ **Function chaining**: The first function calls the second using HttpClient with OpenTelemetry instrumentation
+ **Service Bus integration**: The second function outputs to Service Bus using output bindings, which triggers the third function
+ **Managed identity**: All Service Bus connections use managed identity instead of connection strings
+ **.NET 10 isolated worker**: Uses the latest Azure Functions .NET isolated worker model for better performance and flexibility

The function configuration in [`src/OTelSample/host.json`](./src/OTelSample/host.json) enables OpenTelemetry:

```json
{
  "version": "2.0",
  "telemetryMode": "OpenTelemetry",
  "logging": {
    "OpenTelemetry": {
      "logLevel": {
        "Host.General": "Warning"
      }
    }
  }
}
```

The OpenTelemetry configuration in [`src/OTelSample/Program.cs`](./src/OTelSample/Program.cs) sets up tracing with Azure Monitor:

```csharp
builder.Services.AddOpenTelemetry()    
    .WithTracing(tracing =>
    {
        tracing.AddHttpClientInstrumentation();
    });

builder.Services.AddOpenTelemetry().UseAzureMonitorExporter();
builder.Services.AddOpenTelemetry().UseFunctionsWorkerDefaults();
```

Key configuration aspects:
+ **OpenTelemetry**: `"telemetryMode": "OpenTelemetry"` enables distributed tracing across function calls
+ **Azure Monitor Integration**: Azure Monitor exporter sends telemetry to Application Insights
+ **HTTP Instrumentation**: Automatically traces HTTP calls between functions
+ **Dependencies**: The `.csproj` file includes OpenTelemetry packages for tracing, HTTP instrumentation, and Azure Monitor integration

## Deploy to Azure

Run this command to provision the function app, with any required Azure resources, and deploy your code:

```shell
azd up
```

You're prompted to supply these required deployment parameters:

| Parameter | Description |
| ---- | ---- |
| _Environment name_ | An environment that's used to maintain a unique deployment context for your app. You won't be prompted if you created the local project using `azd init`. |
| _Azure subscription_ | Subscription in which your resources are created. |
| _Azure location_ | Azure region in which to create the resource group that contains the new Azure resources. Only regions that currently support the Flex Consumption plan are shown. |

After deployment completes successfully, `azd` provides you with the URL endpoints and resource information for your new function app.

## Test the solution

1. Once deployment is complete, you can test the distributed tracing functionality by calling the `first_http_function`:

2. **Call the first HTTP function**: Use the function URL provided after deployment to trigger the complete distributed tracing flow:
   ```
   https://your-function-app.azurewebsites.net/api/first_http_function
   ```

3. **View distributed tracing in Application Insights**: 
   - Navigate to your Application Insights resource in the Azure Portal
   - Open the "Application map" to see the distributed trace across all three functions
   - Check the "Transaction search" to find your request and see the complete trace timeline
   - The trace will show: HTTP request → first_http_function → second_http_function → Service Bus message → servicebus_queue_trigger

The Application Insights telemetry will show the complete distributed trace:
- The HTTP request to `first_http_function`
- The internal HTTP call to `second_http_function` 
- The Service Bus message being sent
- The `servicebus_queue_trigger` processing the message through the VNet-secured Service Bus

This demonstrates end-to-end distributed tracing across multiple Azure Functions with OpenTelemetry integration.

## Redeploy your code

You can run the `azd up` command as many times as you need to both provision your Azure resources and deploy code updates to your function app.

> [!NOTE]
> Deployed code files are always overwritten by the latest deployment package.

## Clean up resources

When you're done working with your function app and related resources, you can use this command to delete the function app and its related resources from Azure and avoid incurring any further costs:

```shell
azd down
```

## Resources

For more information on Azure Functions, Service Bus, OpenTelemetry, and VNet integration, see the following resources:

* [Azure Functions documentation](https://docs.microsoft.com/azure/azure-functions/)
* [Azure Service Bus documentation](https://docs.microsoft.com/azure/service-bus/)
* [Azure Virtual Network documentation](https://docs.microsoft.com/azure/virtual-network/)
* [OpenTelemetry in Azure Functions](https://learn.microsoft.com/azure/azure-functions/opentelemetry)
* [Application Insights and distributed tracing](https://learn.microsoft.com/azure/azure-monitor/app/distributed-tracing)
