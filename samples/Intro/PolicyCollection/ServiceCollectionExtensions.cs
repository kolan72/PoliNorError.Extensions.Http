using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PoliNorError;
using PoliNorError.Extensions.Http;

using Shared;

namespace PolicyCollection
{
	internal static class ServiceCollectionExtensions
	{
		/// <summary>
		/// Extension method demonstrating PolicyCollection usage with context
		/// </summary>
		/// <param name="services"><see cref="IServiceCollection"/></param>
		/// <param name="pipelineContext">Overall context of the pipeline (used for custom fallback message).</param>
		/// <returns></returns>
		public static IHttpClientBuilder AddCatClientWithPolicyCollection(this IServiceCollection services, string pipelineContext)
		{
			return services
				.AddConfig()
				.AddCatHttpClient()
				.WithResiliencePipeline((emptyBuilder) => {
					return emptyBuilder
							// PolicyCollection combines retry and fallback in a single handler
							.AddPolicyCollectionHandler((string context, IServiceProvider sp) => 
							{
								var innerLogger = sp.GetRequiredService<ILogger>();
								
								// Create individual policies first
								var retryPolicy = new RetryPolicy(3)
									.WithErrorProcessorOf((Exception ex) => innerLogger.LogError(ex, "PolicyCollection: Retry attempt failed"))
									.WithWait(TimeSpan.FromMilliseconds(1000));

								var fallbackPolicy = new FallbackPolicy()
									.WithFallbackFunc((_) => CatPolicies.GetCustomFallbackCatAnswer(context));

								// Combine them in PolicyCollection
								return PoliNorError.PolicyCollection.Create()
									.WithPolicy(retryPolicy)
									.WithPolicy(fallbackPolicy)
									.WithPolicyName("RetryFallbackCollection");
							})
							.AsFinalHandler(HttpErrorFilter.HandleTransientHttpErrors());
				}
				, pipelineContext);
		}

		/// <summary>
		/// Extension method demonstrating PolicyCollection usage without context
		/// </summary>
		public static IHttpClientBuilder AddCatClientWithPolicyCollection(this IServiceCollection services, ILogger logger)
		{
			return services
				.AddConfig()
				.AddCatHttpClient()
				.WithResiliencePipeline((emptyBuilder) => {
					return emptyBuilder
							.AddPolicyCollectionHandler((IServiceProvider sp) => 
							{
								var innerLogger = sp.GetRequiredService<ILogger>();
								
								var retryPolicy = new RetryPolicy(3)
									.WithErrorProcessorOf((Exception ex) =>
									{
										innerLogger.LogError(ex, "PolicyCollection: Retry attempt failed");
									})
									.WithWait(TimeSpan.FromMilliseconds(1000));

								var fallbackPolicy = new FallbackPolicy()
									.WithAsyncFallbackFunc(async (_) => 
									{
										await Task.Delay(100);
										return CatPolicies.GetDefaultFallbackCatAnswer();
									});

								return PoliNorError.PolicyCollection.Create()
									.WithPolicy(retryPolicy)
									.WithPolicy(fallbackPolicy)
									.WithPolicyName("RetryFallbackCollection");
							})
							.AsFinalHandler(HttpErrorFilter.HandleTransientHttpErrors());
				});
		}

		/// <summary>
		/// Extension method demonstrating PolicyCollection with a direct instance
		/// </summary>
		public static IHttpClientBuilder AddCatClientWithPolicyCollectionInstance(this IServiceCollection services, ILogger logger)
		{
			var retryPolicy = new RetryPolicy(3)
				.WithErrorProcessorOf((Exception ex) => logger.LogError(ex, "PolicyCollection: Retry attempt failed"))
				.WithWait(TimeSpan.FromMilliseconds(1000));

			var fallbackPolicy = new FallbackPolicy()
				.WithFallbackFunc((_) => CatPolicies.GetDefaultFallbackCatAnswer());

			var policyCollection = PoliNorError.PolicyCollection.Create()
				.WithPolicy(retryPolicy)
				.WithPolicy(fallbackPolicy)
				.WithPolicyName("RetryFallbackCollection");

			return services
				.AddConfig()
				.AddCatHttpClient()
				.WithResiliencePipeline((emptyBuilder) => 
					emptyBuilder
						.AddPolicyCollectionHandler(policyCollection)
						.AsFinalHandler(HttpErrorFilter.HandleTransientHttpErrors()));
		}
	}
}
