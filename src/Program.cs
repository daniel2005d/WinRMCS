
using PortableWinRm;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using WinRMCS.Config;

namespace WinRMCS
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            
            
            try
            {
                WinRmConfig arguments = Args.ParseArgs(args);
            

                if (arguments == null)
                {
                    Args.PrintHelp();
                    return;
                }

                var ips = Utils.GetIpAddress(arguments.Server).ToList();
                if (ips.Count > 1 && arguments.Interactive)
                {
                    Console.WriteLine("[-] Only a single command can be sent to multiple destinations; it is not possible to create an interactive console.");
                    Console.WriteLine("You must specify the command using -c. For example: -c whoami");
                    return;
                }
                else if (ips.Count > 1)
                {
                    Console.WriteLine($"Total Address: {ips.Count}");
                }
                

                foreach (var addr in ips)
                {
                    try
                    {
                        arguments.Server = addr;
                        
                        if (ips.Count > 1)
                        {
                            Console.WriteLine($"Running on {arguments.EndpointUrl}");
                        }
                        

                        using (var winRm = new WinRmClient(arguments))
                        {
                            await winRm.OpenShellAsync();

                            if (!arguments.Interactive)
                            {
                                await RunSingleCommandAsync(winRm, arguments.Command);
                            }
                            else
                            {
                                await RunInteractiveShellAsync(winRm, arguments.Command);
                            }
                        }
                    }
                    catch(Exception ex)
                    {
                        Console.WriteLine(ex.Message);
                    }
                    
                }
                
            }
            catch(Exception ex)
            {
                Console.WriteLine(ex.Message);
            }
            
         
        }

        static async Task RunSingleCommandAsync(WinRmClient winRm, string command)
        {
            await winRm.StartCommandAsync(command);

            while (true)
            {
                var (stdout, stderr, isDone) = await winRm.ReceiveOutputAsync();

                if (!string.IsNullOrEmpty(stdout))
                    Console.Write(stdout);

                if (!string.IsNullOrEmpty(stderr))
                    Console.Write(stderr);

                if (isDone)
                    break;
            }
        }

        static async Task RunInteractiveShellAsync(WinRmClient winRm, string shellExecutable)
        {
            await winRm.StartCommandAsync(shellExecutable);
            
            using (var cts = new CancellationTokenSource())
            {
                Task receiveTask = Task.Run(() => ReceiveLoopAsync(winRm, cts.Token));

                while (!cts.IsCancellationRequested)
                {
                    string input = Console.ReadLine();
                    if (input == null) continue;

                    await winRm.SendInputAsync(input + "\r\n");

                    if (input.Trim().Equals("exit", StringComparison.OrdinalIgnoreCase))
                    {
                        await Task.Delay(500);
                        cts.Cancel();
                        break;
                    }
                }

                await receiveTask;
            }
        }

        static async Task ReceiveLoopAsync(WinRmClient client, CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    var (stdout, stderr, isDone) = await client.ReceiveOutputAsync();

                    if (!string.IsNullOrEmpty(stdout))
                        Console.Write(stdout);

                    if (!string.IsNullOrEmpty(stderr))
                        Console.Write(stderr);

                    if (isDone)
                        break;
                }
                catch
                {
                    // Ignore transient timeouts while waiting for output
                    if (!token.IsCancellationRequested)
                        await Task.Delay(200, token);
                }
            }
        }


    }
}
