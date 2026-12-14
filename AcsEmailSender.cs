using Azure;
using Azure.Communication.Email;
using Azure.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;

public sealed class AcsEmailSender : IEmailSender
{
    private readonly EmailClient? _emailClient;
    private readonly string? _senderAddress;
    private readonly ILogger<AcsEmailSender> _logger;

    public AcsEmailSender(IConfiguration configuration, ILogger<AcsEmailSender> logger)
    {
        _logger = logger;
        _senderAddress = configuration["Email:SenderAddress"];

        var endpoint = configuration["Email:CommunicationServicesEndpoint"];
        if (!string.IsNullOrWhiteSpace(endpoint))
        {
            if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var endpointUri))
            {
                throw new InvalidOperationException("Email:CommunicationServicesEndpoint must be an absolute URI.");
            }

            _emailClient = new EmailClient(endpointUri, new DefaultAzureCredential());
        }
    }

    public async Task SendEmailAsync(string email, string subject, string htmlMessage)
    {
        if (_emailClient is null || string.IsNullOrWhiteSpace(_senderAddress))
        {
            throw new InvalidOperationException(
                "Email is not configured. Set Email:CommunicationServicesEndpoint and Email:SenderAddress.");
        }

        var content = new EmailContent(subject)
        {
            Html = htmlMessage
        };
        var message = new EmailMessage(
            _senderAddress,
            new EmailRecipients(new[] { new EmailAddress(email) }),
            content);

        try
        {
            await _emailClient.SendAsync(WaitUntil.Completed, message);
            _logger.LogInformation("Identity email sent through Azure Communication Services.");
        }
        catch (RequestFailedException exception)
        {
            _logger.LogError(exception, "Azure Communication Services failed to send an Identity email.");
            throw;
        }
    }
}
