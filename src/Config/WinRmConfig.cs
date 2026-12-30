using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WinRMCS.Config
{
    public class WinRmConfig
    {
        public string Server { get; set; }
        public int Port { get; set; } = 5985;
        public bool UseSsl { get; set; } = false;
        public string Username { get; set; }
        public string Password { get; set; }
        public string Command { get; set; }
        public bool Interactive { get; set; }

        
        public string EndpointUrl => $"{(UseSsl ? "https" : "http")}://{Server}:{Port}/wsman";
    }
}
