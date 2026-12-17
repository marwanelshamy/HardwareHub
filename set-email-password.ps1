# Asks for the Gmail App Password (hidden input), saves it in the project's user-secrets,
# then checks that Gmail accepts it. The password is never shown or written to the repo.
$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'HardwareHub'

Write-Host ''
Write-Host 'Paste your 16-letter Gmail App Password and press Enter (nothing shows while you type):' -ForegroundColor Yellow
$secure = Read-Host -AsSecureString
$plain = [System.Net.NetworkCredential]::new('', $secure).Password -replace '\s', ''
if ($plain.Length -ne 16) { Write-Host "That is $($plain.Length) characters; an App Password has 16. Nothing saved." -ForegroundColor Red; exit 1 }

dotnet user-secrets set 'Email:SmtpPassword' $plain --project $project | Out-Null
$user = (dotnet user-secrets list --project $project | Select-String '^Email:SmtpUser = ').ToString().Split('=')[1].Trim()
Write-Host "Saved for $user. Checking the login with Gmail..."

# Log in to smtp.gmail.com (STARTTLS) and report whether the password is accepted
$client = [System.Net.Sockets.TcpClient]::new('smtp.gmail.com', 587)
$stream = $client.GetStream()
$reader = [System.IO.StreamReader]::new($stream); $writer = [System.IO.StreamWriter]::new($stream); $writer.AutoFlush = $true
function Read-Reply($r) { do { $line = $r.ReadLine() } while ($line -match '^\d{3}-'); $line }
Read-Reply $reader | Out-Null
$writer.WriteLine('EHLO hardwarehub'); Read-Reply $reader | Out-Null
$writer.WriteLine('STARTTLS'); Read-Reply $reader | Out-Null
$ssl = [System.Net.Security.SslStream]::new($stream); $ssl.AuthenticateAsClient('smtp.gmail.com')
$reader = [System.IO.StreamReader]::new($ssl); $writer = [System.IO.StreamWriter]::new($ssl); $writer.AutoFlush = $true
$writer.WriteLine('EHLO hardwarehub'); Read-Reply $reader | Out-Null
$auth = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes("`0$user`0$plain"))
$writer.WriteLine("AUTH PLAIN $auth"); $reply = Read-Reply $reader
$writer.WriteLine('QUIT'); $client.Close()
$plain = $null; $auth = $null

if ($reply -like '235*') { Write-Host 'Gmail accepted it. Restart the site and real emails will be sent.' -ForegroundColor Green }
else { Write-Host "Gmail refused it: $reply" -ForegroundColor Red; Write-Host 'Check that it is an App Password for this same Gmail account.' }
