using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PoliNorError;
using Shared;
using PoliNorError.Extensions.Http;

namespace PolicyCollection
{
	internal static class Program
	{
		static async Task Main(string[] _)
		{
			var services = new ServiceCollection();

			var loggerTest = LogFactory.CreateLogger();
			services.AddSingleton(loggerTest);

			services.AddTransient<HandlerThatMakesTransientErrorFrom404>();

			const string fallbackAnswer = "Meow from PolicyCollection!!!";
			services
				.AddConfig()
				.AddCatHttpClient()
				.WithResiliencePipeline((emptyBuilder) =>
				{
					return emptyBuilder
							// Use PolicyCollection to combine Retry and Fallback as a single handler
							.AddPolicyCollectionHandler((string context, IServiceProvider sp) =>
							{
								var logger = sp.GetRequiredService<ILogger>();
								
								// Create a PolicyCollection that retries first, then falls back if all retries fail
								var retryPolicy = new RetryPolicy(3)
									.WithErrorProcessorOf((Exception ex) =>
									{
										logger.LogError(ex, "PolicyCollection: Retry attempt failed");
										if (ex is FailedHttpResponseException failedException)
										{
											logger.LogWarning("The cat's answer is error. StatusCode {StatusCode}", 
															failedException.FailedResponseData.StatusCode);
										}
									})
									.WithWait(TimeSpan.FromMilliseconds(1000));

								var fallbackPolicy = new FallbackPolicy()
									.WithFallbackFunc((_) => CatPolicies.GetCustomFallbackCatAnswer(context))
									.WithErrorProcessorOf((Exception ex) => logger.LogWarning(ex, "PolicyCollection: All retries exhausted, using fallback"));

								return PoliNorError.PolicyCollection.Create()
									.WithPolicy(retryPolicy)
									.WithPolicy(fallbackPolicy)
									.WithPolicyName("RetryFallbackCollection");
							})
							.AddPolicyHandler((IServiceProvider sp) =>
							{
								var innerLogger = sp.GetRequiredService<ILogger>();
								return CatPolicies.GetFinalHandlerRetryPolicy(innerLogger);
							})
							.AsFinalHandler(HttpErrorFilter.HandleTransientHttpErrors());
				}
				, fallbackAnswer)
				//This handler is used here to mimic service resiliency problems.
				.AddHttpMessageHandler<HandlerThatMakesTransientErrorFrom404>();

			UtilsConsole.PrintHello();

			Thread.Sleep(1000);

			await using (var provider = services.BuildServiceProvider())
			{
				var service = provider.GetRequiredService<IAskCatService>();
				await CatFactManager.GetCatFactOnFallback(service, loggerTest);
			}

			UtilsConsole.PrintBye();
		}
	}
}
