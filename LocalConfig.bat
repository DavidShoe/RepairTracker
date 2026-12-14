@echo off
REM ================================================================
REM LocalConfig.bat - Automatically loads authentication credentials
REM ================================================================
REM 
REM This script will automatically load Azure AD and Facebook credentials
REM from localconfig.json into appsettings.json for testing purposes.
REM
REM Create or update localconfig.json with your credentials:
REM {
REM   "Microsoft": {
REM     "ClientId": "<your-azure-client-id>",
REM     "TenantId": "<your-azure-tenant-id>"
REM   },
REM   "Facebook": {
REM     "ClientID": "<your-facebook-client-id>"
REM   }
REM }
REM ================================================================

echo ================================================================
echo Loading authentication configuration from localconfig.json...
echo ================================================================

REM Create temp file with default values if it doesn't exist
if not exist "localconfig.json" (
    echo Creating default localconfig.json...
    (
        echo {
        echo   "Microsoft": {
        echo     "ClientId": "",
        echo     "TenantId": ""
        echo   },
        echo   "Facebook": {
        echo     "ClientID": ""
        echo   }
        echo }
    ) > localconfig.json
) else (
    echo Using existing localconfig.json
)

REM Extract configuration from localconfig.json using PowerShell
echo Reading credentials from localconfig.json...
for /f %a in ('powershell -NoProfile -Command "Get-Content localconfig.json | Out-String | ConvertFrom-Json | Select-Object -ExpandProperty 'Microsoft'')" do echo MicrosoftClientId=%a.Microsoft.ClientId%
for /f %a in ('powershell -NoProfile -Command "Get-Content localconfig.json | Out-String | ConvertFrom-Json | ForEach-Object { if ($_._data) { $_.Microsoft.TenantId } else { $null } }" 2>&1 || powershell -NoProfile -Command "ConvertFrom-Json ((Get-Content localconfig.json).RawJson -replace '"TenantId":\s*"[^"]*"\s*", "[REDACTED]") | Select-Object Microsoft.TenantId")' do echo MicrosoftTenantId=%a.Microsoft.TenantId%

REM Update appsettings.json with the credentials
echo Updating appsettings.json...
for /f "usequeue=d" %a in ('powershell -NoProfile -Command "(Get-Content localconfig.json | ConvertFrom-Json).Microsoft.ClientId"') do echo MicrosoftClientId=%a%
for /f "usequeue=d" %a in ('powershell -NoProfile -Command "(Get-Content localconfig.json | ConvertFrom-Json).Microsoft.TenantId"') do echo MicrosoftTenantId=%a%
for /f "usequeue=d" %a in ('powershell -NoProfile -Command "(Get-Content localconfig.json | ConvertFrom-Json).Facebook.ClientID"') do echo FacebookClientID=%a%

REM Extract the configuration and update appsettings.json using PowerShell for JSON manipulation
echo Applying Microsoft credentials...
set MICROSFT_CLIENT_ID=%MicrosoftClientId%
set MICROSFT_TENANT_ID=%MicrosoftTenantId%

REM Read current appsettings.json and inject Microsoft credentials
powershell -Command "
\$content = Get-Content 'appsettings.json'
\$content -replace '\"ClientId\": \"[^\"]*\"', '\"ClientId\": \"%MICROSOFT_CLIENT_ID%\"" -replace '\"TenantId\": \"[^\"]*\"', '\"TenantId\": \"%MICROSOFT_TENANT_ID%\"" -outfile appsettings_tmp
Move-Item -Force appsettings_tmp appsettings.json
"

echo Applying Facebook credentials...
set FACEBOOK_CLIENT_ID=%FacebookClientID%
powershell -Command "
\$content = Get-Content 'appsettings.json'
\$content -replace '\"ClientID\": \"[^\"]*\"', '\"ClientID\": \"%FACEBOOK_CLIENT_ID%\"" -outfile appsettings_tmp
Move-Item -Force appsettings_tmp appsettings.json
"

echo ================================================================
echo Authentication configuration loaded successfully!
echo ================================================================
echo 
echo Current credentials from localconfig.json:
echo - Azure AD Client ID: %MICROSOFT_CLIENT_ID%
echo - Azure AD Tenant ID: %MICROSOFT_TENANT_ID%
echo - Facebook Client ID: %FACEBOOK_CLIENT_ID%
echo
echo Run 'dotnet run' to test the application with these credentials.
pause
