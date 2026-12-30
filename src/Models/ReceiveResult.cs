using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WinRMCS.Models
{
    public class ReceiveResult
    {
        public string StdOut { get; }
        public string StdErr { get; }
        public bool IsDone { get; }

        public ReceiveResult(string stdOut, string stdErr, bool isDone)
        {
            StdOut = stdOut;
            StdErr = stdErr;
            IsDone = isDone;
        }

        
        public void Deconstruct(out string stdOut, out string stdErr, out bool isDone)
        {
            stdOut = StdOut;
            stdErr = StdErr;
            isDone = IsDone;
        }
    }
}
