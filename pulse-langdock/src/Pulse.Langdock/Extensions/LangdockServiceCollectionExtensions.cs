using System.Net.Http.Headers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Pulse.Contracts.Contracts;

namespace Pulse.Langdock.Extensions;

public static class LangdockServiceCollectionExtensions
{
    public static IServiceCollection AddPulseLangdock(this IServiceCollection services, IConfiguration configuration)
    {
        var options = new LangdockOptions();
        configuration.GetSection(LangdockOptions.SectionName).Bind(options);
        services.AddSingleton(options);

        if (options.UseMockGateway)
    {
        services.AddSingleton<ILangdockGateway, MockLangdockGateway>();
        services.AddSingleton<IEmbeddingGateway, MockEmbeddingGateway>();
        services.AddSingleton<ILangdockWorkspaceClient, MockLangdockWorkspaceClient>();
    }
    else
    {
        services.AddHttpClient<ILangdockGateway, HttpLangdockGateway>(client =>
        {
            client.BaseAddress = new Uri(options.BaseUrl);
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", options.ApiKey);
        }).AddStandardResilienceHandler();

        services.AddHttpClient<IEmbeddingGateway, HttpLangdockEmbeddingGateway>(client =>
        {
            client.BaseAddress = new Uri(options.BaseUrl);
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", options.ApiKey);
        }).AddStandardResilienceHandler();

        services.AddHttpClient<ILangdockWorkspaceClient, HttpLangdockWorkspaceClient>(client =>
        {
            client.BaseAddress = new Uri("https://api.langdock.com/");
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", options.ApiKey);
        }).AddStandardResilienceHandler();
    }

        return services;
    }
}