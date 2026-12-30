Es una implementación en C# de WinRM.

# Menu

-i: IP address, CIDR, IP range.
-u: username. With or without domain
-p: password
-c: Command to execute. Leave blank if an interactive shell with cmd is desired.
-x: Command to execute. Leave blank if an interactive shell with powershell is desired.


## Usage

```powershell
.\WinRMCS.exe -i 192.168.56.11-192.168.56.12 -u username -p password -c whoami
.\WinRMCS.exe -i 192.168.56.11/24 -u username -p password -c whoami
.\WinRMCS.exe -i 192.168.56.11 -u username -p password -c whoami
``` 