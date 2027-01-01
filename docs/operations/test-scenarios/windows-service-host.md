# Windows service host manual checklist

Manual checks of how the installed Windows service starts, stops, and is restarted after a failure, on the [Windows test VM](../windows-test-vm.md). The rule behind them is [ADR-0030](../../architecture/decisions/0030-windows-client-local-storage.md), decision 3: only a stop request or a shutdown ends the service normally; Windows restarts it after every other end.

## Preconditions

- The test VM restored to its `clean` checkpoint.
- A self-contained Release publish of the service in the guest, made on the host from `src/` and copied to `%ProgramFiles%\Brushka\service\`:

```
dotnet publish windows/Brushka.Windows.Service/Brushka.Windows.Service.csproj -c Release -r win-x64 --self-contained -o <folder>
```

- The service registered in the guest with the options of `deploy/windows/dev-install.cs`, from an elevated PowerShell. The restart options come later:

```
sc.exe create Brushka binPath= "$env:ProgramFiles\Brushka\service\Brushka.Windows.Service.exe" start= auto obj= LocalSystem DisplayName= "Brushka"
```

- The service creates the data root at its first start. That start fails, because `Server:BaseUrl` and `Pairing:ConfirmationPage` are missing, and Windows does not restart it without the restart options. Wait until the service is stopped, then create the machine settings:

```
sc.exe start Brushka
(Get-Service Brushka).WaitForStatus('Stopped', '00:01:00')
Set-Content "$env:ProgramFiles\Brushka\data\appsettings.machine.json" '{ "Server": { "BaseUrl": "https://127.0.0.1:1" }, "Pairing": { "ConfirmationPage": "https://127.0.0.1:1/devices/add" } }'
```

- The restart options of `deploy/windows/dev-install.cs`, set after the machine settings exist:

```
sc.exe failure Brushka reset= 86400 actions= restart/5000/restart/5000/restart/30000
sc.exe failureflag Brushka 1
```

- Cases 2 to 6 run without a restart of the PC after the installation, because the failure flag takes effect only at the next system start ([SERVICE_FAILURE_ACTIONS_FLAG](https://learn.microsoft.com/en-us/windows/win32/api/winsvc/ns-winsvc-service_failure_actions_flag)). Each of them starts with the service stopped and ends with the cause removed.
- Read the state and process ID, the reason of a failure, and the restarts:

```
sc.exe queryex Brushka
Get-WinEvent -FilterHashtable @{ LogName = 'Application'; ProviderName = 'Brushka.Windows.Service' } | ForEach-Object { "$($_.TimeCreated) level $($_.Level)"; $_.Properties.Value }
Get-WinEvent -FilterHashtable @{ LogName = 'System'; ProviderName = 'Service Control Manager' } | Where-Object Message -match 'Brushka' | Format-List TimeCreated, Id, Message
```

Read the text from `Properties`, not `Message`: `Message` is empty when the event ID has no template in Windows, and a search in it finds nothing. The Event Log stores a `Critical` log record as level 2 (Error).

## Cases

"Restarted" means: an error entry of category `ServiceRunner` from source `Brushka.Windows.Service` with the reason, and at least 4 restarts with new process IDs, after about 5, 5, 30, and 30 seconds.

| # | Action | Expected |
|---|---|---|
| 1 | `sc.exe start Brushka`, then `sc.exe stop Brushka`, then wait 60 seconds | Running, then `STOPPED` with exit code 0; no restart and no error entry |
| 2 | Hold the lock in a second PowerShell: `$lock = [IO.File]::Open("$env:ProgramFiles\Brushka\data\service.lock", 'OpenOrCreate', 'ReadWrite', 'None')`, start the service, later `$lock.Dispose()` | Restarted, reason "Another Brushka service instance is running."; after the release the service runs without help |
| 3 | `icacls "$env:ProgramFiles\Brushka\data" /grant 'child-a:(OI)(CI)R'`, start the service, later `icacls "$env:ProgramFiles\Brushka\data" /remove:g child-a /T` | Restarted, reason "permissions changed"; after the removal the service runs without help |
| 4 | `Set-Content "$env:ProgramFiles\Brushka\data\appsettings.machine.json" '{'`, start the service, later write the valid file again | Restarted, reason names `appsettings.machine.json`; with the valid file the service runs without help |
| 5 | Move `brushka.db` and its `-wal` and `-shm` files away, `Set-Content "$env:ProgramFiles\Brushka\data\brushka.db" 'not a database'`, start the service, later delete the file | Restarted, the reason is the SQLite error; without the file the service runs without help |
| 6 | Install a throwaway build with a background task that throws one minute after the start, start the service | The service runs for a minute, then it is restarted with the exception of the task as the reason, every time |
| 7 | With the normal build running, restart the PC | The service runs after the start; the shutdown wrote no error entry |
| 8 | Search the text (`Properties`) of all `Brushka` entries of the Application event log for `S-1-` and for the account names | No match |

## Results

| Date | Windows build | Commit | Case | Result |
|---|---|---|---|---|
| 2026-12-23 | 26300.9457 | 044f3b8 | 1 | Pass |
| 2026-12-23 | 26300.9457 | 044f3b8 | 2 | Pass. Service Control Manager id 7031 after each failure; restarts about 5, 10, 40, and 70 seconds after the start |
| 2026-12-23 | 26300.9457 | 044f3b8 | 3 | Pass, same times as case 2 |
| 2026-12-23 | 26300.9457 | 044f3b8 | 4 | Pass, same times as case 2 |
| 2026-12-23 | 26300.9457 | 044f3b8 | 5 | Pass. Reason: SQLite error 26, file is not a database |
| 2026-12-23 | 26300.9457 | 044f3b8 | 6 | Pass. Five failures, each about a minute after a start |
| 2026-12-23 | 26300.9457 | 044f3b8 | 7 | Pass |
| 2026-12-23 | 26300.9457 | 044f3b8 | 8 | Pass, searched in `Properties` |
| 2026-12-24 | 26300.9457 | 38aa89e | 6 | Pass with a variant: the agent supervision threw after an agent exit. Four failures, exit code 1, all agents ended, each followed by a restart after 30 seconds (the failure count was already above 2) |
