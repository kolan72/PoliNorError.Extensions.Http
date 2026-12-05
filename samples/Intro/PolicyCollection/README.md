# PolicyCollection Sample

This sample demonstrates using `AddPolicyCollectionHandler` to combine multiple policies (Retry and Fallback) into a single handler in the HTTP client resilience pipeline.

## Key Concepts

- **PolicyCollection**: A composition pattern from PoliNorError that allows combining multiple policies to handle a single delegate
- **AddPolicyCollectionHandler**: Extension method that adds a `DelegatingHandler` based on a `PolicyCollection`
- **Retry-then-Fallback Pattern**: A common resilience strategy where retries are attempted first, and if all retries fail, a fallback response is provided

## How It Works

Instead of adding separate handlers like this:
```csharp
.AddRetryHandler(retryPolicy)
.AddFallbackHandler(fallbackPolicy)
```

You can combine them into a single PolicyCollection:
```csharp
.AddPolicyCollectionHandler((context, sp) => 
{
    var retryPolicy = new RetryPolicy(3)
        .WithWait(TimeSpan.FromMilliseconds(1000));
    
    var fallbackPolicy = new FallbackPolicy()
        .WithFallbackFunc((_) => GetFallbackResponse(context));
    
    return PoliNorError.PolicyCollection.Create()
        .WithPolicy(retryPolicy)
        .WithPolicy(fallbackPolicy)
        .WithPolicyName("RetryFallbackCollection");
})
```

## Benefits

1. **Single Handler**: Instead of two separate handlers in the pipeline, you have one PolicyCollection handler
2. **Sequential Processing**: Policies in the collection are executed in order - retry first, then fallback
3. **Cohesive Logic**: Related resilience strategies are grouped together
4. **Context Support**: The example shows how to pass context (custom fallback message) to the collection

## Running the Sample

```bash
dotnet run --project samples/Intro/PolicyCollection/PolicyCollection.csproj
```

The sample will:
1. Attempt to call the Cat Facts API
2. Simulate transient errors using a fake handler
3. Retry up to 3 times with 1-second delays
4. If all retries fail, use the custom fallback message: "Meow from PolicyCollection!!!"

## See Also

- `Fallback` sample - Shows using separate retry and fallback handlers
- `Retries` sample - Shows retry-only scenarios
