# Local read-only HTTP smoke checks for fictional demo accounts.
# Run from the repository root while the Development HTTPS app is running.
[CmdletBinding()]
param([ValidateRange(1,65535)][int]$Port = 7190)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$baseUrl = "https://localhost:$Port"
$results = New-Object 'System.Collections.Generic.List[object]'
function New-Session {
    $handler = New-Object System.Net.Http.HttpClientHandler
    $handler.AllowAutoRedirect = $false
    $handler.UseCookies = $true
    $handler.UseDefaultCredentials = $false
    $handler.UseProxy = $false
    $client = [System.Net.Http.HttpClient]::new($handler)
    $client.Timeout = [TimeSpan]::FromSeconds(30)
    return $client
}
function Request([System.Net.Http.HttpClient]$Client,[string]$Path,$Form = $null) {
    $response = $null
    $content = $null
    try {
        if ($null -eq $Form) {
            $response = $Client.GetAsync($baseUrl + $Path).GetAwaiter().GetResult()
        } else {
            $content = [System.Net.Http.FormUrlEncodedContent]::new($Form)
            $response = $Client.PostAsync($baseUrl + $Path,$content).GetAwaiter().GetResult()
        }
        [pscustomobject]@{
            Status = [int]$response.StatusCode
            Location = [string]$response.Headers.Location
            Body = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
        }
    } finally {
        if ($null -ne $response) { $response.Dispose() }
        if ($null -ne $content) { $content.Dispose() }
    }
}
function Record([string]$Name,[bool]$Passed,[string]$Detail) {
    $results.Add([pscustomobject]@{ Check=$Name; Result=$(if($Passed){'PASS'}else{'FAIL'}); Detail=$Detail })
    Write-Host ("{0} {1}: {2}" -f $(if($Passed){'PASS'}else{'FAIL'}),$Name,$Detail)
}
function Check-Page($Client,[string]$Path,[string]$Role,[bool]$Allowed) {
    try {
        $r = Request $Client $Path
        $denied = ($r.Status -in 401,403) -or (($r.Status -in 302,303,307,308) -and ($r.Location -match '(?i)(?:^|/)Account/(Login|AccessDenied)(?:[/?#]|$)'))
        $passed = if ($Allowed) { $r.Status -eq 200 } else { $denied }
        Record "$Role $Path" $passed ("HTTP " + $r.Status)
    } catch {
        Record "$Role $Path" $false 'Request failed; check server and trusted local HTTPS certificate.'
    }
}
function Login($Client,[string]$Email,[string]$Password) {
    $page = Request $Client '/Account/Login'
    if ($page.Status -ne 200) { throw 'Login page did not return HTTP 200.' }
    $tag = [regex]::Match($page.Body, '<input\b[^>]*\bname\s*=\s*["'']__RequestVerificationToken["''][^>]*>', 'IgnoreCase')
    if (-not $tag.Success) { throw 'Anti-forgery field not found.' }
    $token = [regex]::Match($tag.Value, '\bvalue\s*=\s*["'']([^"'']+)["'']', 'IgnoreCase')
    if (-not $token.Success) { throw 'Anti-forgery value not found.' }
    $form = [System.Collections.Generic.Dictionary[string,string]]::new()
    $form.Add('Email',$Email)
    $form.Add('Password',$Password)
    $form.Add('__RequestVerificationToken',[System.Net.WebUtility]::HtmlDecode($token.Groups[1].Value))
    $form.Add('returnUrl','')
    try {
        $result = Request $Client '/Account/Login' $form
        return ($result.Status -in 302,303)
    } finally { $form.Clear() }
}
$roles = @(
    @{Name='Patient';Email='patient@medicare-demo.test';Pages=@('/Patient/Profile','/Booking','/ClinicalWorkspace/History','/MyPrescriptions','/NotificationCenter','/NotificationCenter/Preferences');Denied=@('/Admin','/Doctor/Dashboard','/BranchAdmin')},
    @{Name='Doctor';Email='doctor1@medicare-demo.test';Pages=@('/Doctor/Dashboard','/Doctor/Profile','/Doctor/Schedules','/Doctor/Vacations','/Doctor/Certificates','/DoctorCalendar','/NotificationCenter');Denied=@('/Admin','/MyPrescriptions','/Patient/Profile')},
    @{Name='Admin';Email='admin@medicare-demo.test';Pages=@('/Admin','/Admin/Appointments','/Admin/Specializations','/BranchAdmin','/admin/manage/settings','/admin/manage/reports','/NotificationCenter');Denied=@('/Doctor/Dashboard','/MyPrescriptions','/Patient/Profile')}
)
$guest = New-Session
try {
    Check-Page $guest '/' 'Guest' $true
    Check-Page $guest '/Doctors' 'Guest' $true
    Check-Page $guest '/Account/Login' 'Guest' $true
    foreach($path in @('/Admin','/Doctor/Dashboard','/MyPrescriptions','/NotificationCenter')) { Check-Page $guest $path 'Guest' $false }
} finally { $guest.Dispose() }
# The password is entered only on the developer's machine, never committed or printed.
$secure = Read-Host 'Enter the existing shared LOCAL demo password' -AsSecureString
try {
    $password = [System.Net.NetworkCredential]::new('', $secure).Password
    foreach($role in $roles) {
        $client = New-Session
        try {
            $ok = Login $client $role.Email $password
            Record "$($role.Name) login redirect" $ok $(if($ok){'Redirect returned; protected pages verify session.'}else{'Check local demo account credentials.'})
            if ($ok) {
                foreach($path in $role.Pages) { Check-Page $client $path $role.Name $true }
                foreach($path in $role.Denied) { Check-Page $client $path $role.Name $false }
            }
        } catch {
            Record "$($role.Name) login" $false 'Login request failed; check app, demo accounts and HTTPS.'
        } finally { $client.Dispose() }
    }
} finally {
    $password = $null
    $secure.Dispose()
}
$failed = @($results | Where-Object Result -eq 'FAIL').Count
$passed = @($results | Where-Object Result -eq 'PASS').Count
$results | Format-Table -AutoSize
Write-Host "SUMMARY: $passed passed, $failed failed (HTTP smoke checks only)."
if($failed -gt 0) { exit 1 }
exit 0
