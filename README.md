# RepairTracker: production login rollout

This checklist covers finishing public registration and login with personal Microsoft accounts, Facebook, ASP.NET Core Identity, and confirmation email.

The current production base URL is `https://lpcrepair.azurewebsites.net`. The public legal URLs are:

- `https://lpcrepair.azurewebsites.net/privacy`
- `https://lpcrepair.azurewebsites.net/terms`
- `https://lpcrepair.azurewebsites.net/data-deletion`
- Meta-compatible alias: `https://lpcrepair.azurewebsites.net/datadeletion`

## Current implementation and release blockers

- The app targets **.NET 10 LTS** and registers Microsoft consumer and Facebook OAuth when their settings are present. In Production it requires both providers' credentials plus Azure Communication Services email settings.
- New accounts require confirmed email. The configured `IEmailSender` sends Identity confirmation and password-reset email through Azure Communication Services Email.
- The active `.github/workflows/main_lpcrepair.yml` now builds with **.NET 10** and retains the existing ZIP deployment to **Azure Web App**. It is not a container workflow; this repository currently has no Dockerfile or container build/push configuration. The similarly named root-level `main_lpcrepair.yml` is not the GitHub Actions workflow.
- No EF Core migrations were found in the repository. Startup seeds Identity roles and queries the database, but does not apply schema migrations. Production must already have the required application and Identity tables, or you must create and apply reviewed migrations before deployment.
- The `ConfirmEmail` handler assigns new confirmed accounts the `Guest` role; startup also assigns `Guest` to existing users without roles. Verify both local and external-provider confirmation paths succeed and that signup cannot grant privileged roles.

## 1. Register the OAuth providers

Create separate development and production credentials where practical. Register the exact public HTTPS hostname for each environment; callbacks are case-sensitive and must match exactly.

### Personal Microsoft accounts (not organizational Entra sign-in)

1. Open the [Microsoft Entra admin center](https://entra.microsoft.com/) and create an app registration.
2. Select the supported account type for **personal Microsoft accounts only**. The registration portal is used to configure the OAuth application; the app's sign-in authority is explicitly restricted to consumers.
3. Under Authentication, add a **Web** redirect URI for the production hostname: https://lpcrepair.azurewebsites.net/signin-microsoft
4. Under Certificates & secrets, create a client secret. Copy the secret **Value** when it is created; the secret ID is not the secret.
5. Record the Application (client) ID and secret for the configuration step below.

Microsoft setup reference: [Microsoft account external login in ASP.NET Core](https://learn.microsoft.com/aspnet/core/security/authentication/social/microsoft-logins?view=aspnetcore-10.0).

### Facebook

1. Create an app in [Meta for Developers](https://developers.facebook.com/) and add/configure Facebook Login for the Web.
2. Add the production callback to **Valid OAuth Redirect URIs**:
	  `https://lpcrepair.azurewebsites.net/signin-facebook`
3. Configure the app's website/domain and privacy-policy/data-deletion information required by Meta. Enable the `email` permission and complete any required review; switch the app to Live before public use.
4. Record the Facebook App ID and App Secret.

Facebook setup reference: [Facebook external login in ASP.NET Core](https://learn.microsoft.com/aspnet/core/security/authentication/social/facebook-logins?view=aspnetcore-10.0).

The callback URLs above are provider middleware endpoints. Do not use `/Identity/Account/ExternalLogin` as the provider redirect URI.

## 2. Configure secrets and production settings

In the chosen Azure host's application settings/secrets, set the following values. Use the host's Key Vault reference/secret integration for secret values; do not put secrets in `appsettings.json`, the repository, workflow YAML, or container image.

| Setting name | Value |
| --- | --- |
| `Authentication__Microsoft__ClientId` | Microsoft Application (client) ID |
| `Authentication__Microsoft__ClientSecret` | Microsoft client-secret **Value** |
| `Authentication__Facebook__AppId` | Meta/Facebook App ID |
| `Authentication__Facebook__AppSecret` | Meta/Facebook App Secret |
| `Email__CommunicationServicesEndpoint` | ACS endpoint, e.g. `https://<resource>.communication.azure.com/` |
| `Email__SenderAddress` | Verified sender/MailFrom address linked to the ACS Email domain |
| `ASPNETCORE_ENVIRONMENT` | `Production` |

The application explicitly checks that all six authentication/email settings are non-empty in Production and fails startup if any are missing. Confirm the application logs show the expected configuration error names only; never log secret values.

The production SQL connection is separate from those six settings. `Program.cs` currently checks `SQLAZURECONNSTR_AZURE_SQL_CONNECTIONSTRING` first, then `AZURESQLCONNECTIONSTRING`, then the `ConnectionStrings:AZURESQLCONNECTIONSTRING` configuration key. Configure the first name as a secret in the hosting platform and grant the app only the database permissions it needs. Ensure SQL network rules/firewall allow the selected host to connect over TLS.

For local development, use .NET User Secrets rather than committed settings:

```powershell
dotnet user-secrets set "Authentication:Microsoft:ClientId" "<client-id>"
dotnet user-secrets set "Authentication:Microsoft:ClientSecret" "<client-secret>"
dotnet user-secrets set "Authentication:Facebook:AppId" "<app-id>"
dotnet user-secrets set "Authentication:Facebook:AppSecret" "<app-secret>"
dotnet user-secrets set "Email:CommunicationServicesEndpoint" "https://<resource>.communication.azure.com/"
dotnet user-secrets set "Email:SenderAddress" "<verified-mail-from-address>"
```

## 3. Provision email sending

The app sends confirmation and password-reset email using [Azure Communication Services Email](https://learn.microsoft.com/azure/communication-services/quickstarts/email/send-email).

1. Create an Azure Communication Services resource and an Email Communication Services resource/domain.
2. Verify the sender domain and link it to the Communication Services resource. Configure the verified MailFrom address as `Email__SenderAddress`.
3. Enable a system-assigned or user-assigned managed identity for the production host.
4. In Azure portal, open the Communication Services resource's **Access control (IAM)** and assign the managed identity the minimum supported data-plane role that permits sending Email. Scope it to the resource; do not use an access key in the application. Confirm the selected identity is the one the application host actually uses.
5. Configure `Email__CommunicationServicesEndpoint` with the resource endpoint. Test delivery to external mailboxes and check ACS email delivery status/monitoring, including spam-folder behavior and sender reputation.

For local testing, authenticate with a developer identity supported by `DefaultAzureCredential` and grant it the same required send permission. Do not copy production keys to a developer machine.

## 4. Prepare the database

Before deployment, verify the production database has the tables expected by both `GameRepairContext` and `RepairTrackerIdentityContext`, including ASP.NET Identity users, roles, claims, logins, and tokens. The app expects the tables to exist during startup when it seeds roles.

There are no checked-in migrations currently. If production schema is not already provisioned:

1. Inspect the live schema and back it up. Confirm whether Identity tables already exist; do not apply an initial create-table migration over existing tables without a reviewed baseline/adoption plan.
2. Add and review migrations for each context as needed (`GameRepairContext` and `RepairTrackerIdentityContext`). Use the matching EF Core 10 tooling (`Microsoft.EntityFrameworkCore.Tools` is 10.0.16) and specify the context explicitly.
3. Apply the reviewed schema changes to a staging database first, then deploy them to production through a controlled release step. Do not make application startup run unreviewed migrations against production.
4. Confirm the production app can connect and that the seeded Identity roles are present.

The root-level `main_lpcrepair.yml` copy contains an EF migrations-bundle command, but the active `.github/workflows/main_lpcrepair.yml` workflow does not. This repository has no checked-in migrations and the app has multiple contexts, so add and test a migration step targeting the intended context(s) only after reviewed migrations exist; do not rely on the root-level copy as a deployed workflow.

## 5. Align deployment and HTTPS

- `.github/workflows/main_lpcrepair.yml` now installs **.NET 10** and builds/publishes the `net10.0` project. The existing Azure Web App ZIP deployment and Azure login configuration are unchanged. Keep deployment credentials in GitHub Actions secrets or federated credentials—not in the workflow file.
- If deploying to the currently configured Azure Web App, configure the app settings, connection string, managed identity, and custom HTTPS hostname there. The workflow presently deploys a published ZIP.
- If deploying to a container host instead, add/maintain a Dockerfile and image build/push/deploy workflow; configure the same settings through that host's secret store and expose the port the app listens on. These container deployment pieces are not currently in the repository.
- Provider callbacks and confirmation-email links must be generated with the production HTTPS hostname. If TLS terminates at a proxy/ingress, configure ASP.NET Core forwarded headers for the actual trusted host/proxy and test generated URLs; do not trust arbitrary forwarded headers.
- Set and verify the host's HTTPS-only/redirect policy. Restrict allowed hosts to production domains instead of leaving `AllowedHosts` as `*` for the public deployment.

## 6. Pre-launch acceptance test

Run this in staging with production-like OAuth settings, HTTPS, database schema, and email permissions before switching Meta to Live or inviting public signups:

- Open `/Identity/Account/Login` and `/Identity/Account/Register` while signed out; confirm both provider buttons appear.
- Register a local account, receive its confirmation message, follow the link over HTTPS, and log in. Verify an unconfirmed user cannot log in.
- Create a new account via Microsoft personal account and Facebook. Verify callback returns to the right host, an email is available or can be supplied, confirmation mail arrives, and the account can log in afterward.
- Test denied/cancelled provider consent, unknown provider failure, password reset email, logout, and a return URL that stays on the local site.
- Verify new accounts receive only the intended default role and cannot obtain administrative/technician roles through signup. Test role-protected pages with the new account.
- Restart/scale the app and confirm authentication cookies, database access, outbound mail, and callback URLs continue to work. Review app and ACS logs for errors without exposing credentials or tokens.

Do not enable public registration until the database, HTTPS callbacks, production secrets, managed identity/email delivery, default role assignment, and the full staging flow are confirmed.
