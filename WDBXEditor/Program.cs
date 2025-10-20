using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using WDBXEditor.ConsoleHandler;

namespace WDBXEditor
{
    static class Program
    {
        public static bool PrimaryInstance = false;

        [STAThread]
        static void Main(string[] args)
        {
            InstanceManager.InstanceCheck(args);
            InstanceManager.LoadDll("StormLib.dll");

            Application.SetCompatibleTextRenderingDefault(false);
            
            Application.ApplicationExit += (s, e) => { };

			UpdateManager.Clean();

            if (args != null && args.Length > 0)
            {
                ConsoleManager.LoadCommandDefinitions();

                if (ConsoleManager.CommandHandlers.ContainsKey(args[0].ToLower()))
                    ConsoleManager.ConsoleMain(args);
                else
                    Application.Run(new Main(args));
            }
            else
            {
                Application.Run(new Main());
            }            

            InstanceManager.Stop();
        }    
    }
}
