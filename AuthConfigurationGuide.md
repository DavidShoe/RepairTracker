# Authentication and Email Configuration

The app uses ASP.NET Core Identity with external sign-in through **personal Microsoft accounts** and Facebook. New accounts require email confirmation. Provider credentials and email settings must be configured outside source control.

## Register OAuth applications

### Personal Microsoft accounts

1. In the [Microsoft Entra admin center](https://entra.microsoft.com/), create an app registration. This portal is used to register the OAuth client; the app is configured for **personal Microsoft accounts only**, not organizational Entra ID sign-in.
2. Add a **Web** redirect URI for production: `https://lpcrepair.azurewebsites.net/signin-microsoft`. For local HTTPS, register the actual localhost port separately if needed.
3. Create a client secret and copy its **Value** when created. Store the Application (client) ID and secret as described below.

### Facebook

1. Create an app at [Meta for Developers](https://developers.facebook.com/) and add/configure Facebook Login for the Web.
2. Enable the `email` permission and set the app to Live when it is ready for public users.
3. Add the production callback URL to Valid OAuth Redirect URIs: `https://lpcrepair.azurewebsites.net/signin-facebook`. Add a separate local callback URL if needed for development.
4. Store the App ID and App Secret outside source control.

The app's login and registration pages show each button only when that provider's ID and secret are configured. ASP.NET Core handles the callback paths above; do not point provider callbacks at the Identity Razor page URL.

## Configure credentials

For local development, store values in .NET User Secrets (never commit these values):

```powershell
dotnet user-secrets set "Authentication:Microsoft:ClientId" "<client-id>"
dotnet user-secrets set "Authentication:Microsoft:ClientSecret" "<client-secret>"
dotnet user-secrets set "Authentication:Facebook:AppId" "<app-id>"
dotnet user-secrets set "Authentication:Facebook:AppSecret" "<app-secret>"
dotnet user-secrets set "Email:CommunicationServicesEndpoint" "https://<resource>.communication.azure.com/"
dotnet user-secrets set "Email:SenderAddress" "<verified-mail-from-address>"
```

In the Azure container, configure these same keys as container environment variables using `__` for hierarchy, and store secret values as platform secrets/Key Vault references:

- `Authentication__Microsoft__ClientId`
- `Authentication__Microsoft__ClientSecret`
- `Authentication__Facebook__AppId`
- `Authentication__Facebook__AppSecret`
- `Email__CommunicationServicesEndpoint`
- `Email__SenderAddress`

The app fails at startup in Production if any required setting is missing. In Development, an OAuth provider without credentials is disabled with a warning; email sending reports a configuration error if attempted without its settings.

## Set up confirmation email

This app sends Identity confirmation and password-reset messages through Azure Communication Services Email.

1. Create an Azure Communication Services resource and an Email Communication Services resource/domain, verify the sender domain, and link the domain to the Communication Services resource. Use the verified domain's MailFrom address for `Email:SenderAddress`.
2. Enable a managed identity for the container host and grant it the minimum Azure Communication Services data-plane permission needed to send email on the Communication Services resource. The sender uses `DefaultAzureCredential`; no ACS access key is stored in the app.
3. For local development, sign in with a developer credential supported by `DefaultAzureCredential` and grant that identity the same send permission.

Email confirmation is required for new local and external accounts. Configure the email resource before opening registration to the public; otherwise users cannot complete signup. Email delivery and authentication also depend on valid, publicly reachable HTTPS callback URLs. If the Azure container is behind a TLS-terminating ingress, configure ASP.NET Core forwarded headers to trust that ingress; otherwise the app may generate an HTTP OAuth callback URL. The trusted proxy/network depends on the selected container host.
