using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace WinRMCS.Config
{
    public static class Args
    {
        public static WinRmConfig ParseArgs(string[] args)
        {
            WinRmConfig config = null;
            try
            {

                if (args.Length > 0)
                {
                    config = new WinRmConfig();
                    for (int i = 0; i < args.Length; i++)
                    {
                        string option = args[i].ToLower();

                        bool hasNextValue = (i + 1 < args.Length) && !args[i + 1].StartsWith("-");

                        if (option.StartsWith("-"))
                        {
                            if (option.Equals("-v"))
                            {
                                return null;

                            }

                            if (option.Equals("-i"))
                            {
                                config.Server = args[++i];
                            }
                            if (option.Equals("-u"))
                            {
                                config.Username = args[++i];
                            }
                            if (option.Equals("-p"))
                            {
                                config.Password = args[++i];
                            }
                            if (option.Equals("-c"))
                            {
                                if (hasNextValue)
                                {
                                    config.Command = $"cmd.exe /c {args[++i]}";
                                }
                                else
                                {
                                    config.Interactive = true;
                                    config.Command = $"cmd.exe";
                                }
                            }
                            else if (option.Equals("-x"))
                            {
                                if (hasNextValue)
                                {
                                    
                                    config.Command = $"powershell.exe -windowstyle hidden -noninteractive -nologo -ep bypass -Command {args[++i]}";
                                }
                                else
                                {
                                    config.Interactive = true;
                                    config.Command = $"powershell.exe -windowstyle hidden -noninteractive -nologo -ep bypass";
                                }
                            }

                        }

                    }
                }


            }
            catch (ArgumentException ex)
            {
                Console.WriteLine("");
                Console.WriteLine(ex.Message);
            }

            return config;

        }



        public static void PrintHelp()
        {
            string version = Assembly.GetExecutingAssembly().GetName().Version.ToString();
            Console.Write("\nWinRMCS (v1.0.2) - C# Windows Remote Management\nAuthor: Daniel Vargas\n\n");
            Console.Write("DESCRIPTION:\n\nRunning command through WINRM\n\n");
            Console.Write("\t-i: server name or ip address\n\n");
            Console.Write("\t-u: username. With or without domain\n\n");
            Console.Write("\t-p: password\n\n");
            Console.Write("\t-c: Command to execute. Leave blank if an interactive shell with cmd is desired.\n\n");
            Console.Write("\t-x: Command to execute. Leave blank if an interactive shell with powershell is desired.\n\n");
        }
    }
}
