using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Lexora.Infrastructure.Email;

public class SignatureEmailWorker : BackgroundService
{
    private readonly IServiceScopeFactory scopes;
    private readonly ILogger<SignatureEmailWorker> logger;

    public SignatureEmailWorker(IServiceScopeFactory scopes, ILogger<SignatureEmailWorker> logger)
    {
        this.scopes = scopes;
        this.logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var signatures = scopes.CreateAsyncScope();
                await using var uploads = scopes.CreateAsyncScope();
                var sentSignature = await signatures.ServiceProvider.GetRequiredService<SignatureEmailDelivery>().DeliverNextAsync(stoppingToken);
                var sentUpload = await uploads.ServiceProvider.GetRequiredService<UploadRequestEmailDelivery>().DeliverNextAsync(stoppingToken);
                if (sentSignature || sentUpload) continue;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception error)
            {
                logger.LogError("Lexora email worker could not process the queue ({ErrorType}).", error.GetType().Name);
            }

            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
    }
}
