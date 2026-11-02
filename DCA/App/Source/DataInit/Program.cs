using System;
using System.Reflection;
using Promatis.Core.CommandLine;
using Promatis.Core.Extensions;
using Promatis.Migration.Runner;

namespace Promatis.Demo.MES.TS.DCA.DataInit
{
    class Program
    {
        static void Main(string[] args)
        {
            if (!CommandLine.TryParse<MigrationArgs>(out var arguments) || arguments == null)
                return;
            try
            {
                var assembly = Assembly.GetExecutingAssembly().GetFileName();
                var executor = new CommandExecutor(assembly, Environment.CurrentDirectory);
                if (arguments.Info)
                {
                    executor.GetMigrationInfo(arguments.Version).WriteLog(Console.Out);
                }
                else
                {
                    executor.UpdateDatabase(arguments.Version, !arguments.Seed, arguments.Sql).WriteLog(Console.Out);
                }
            }
            catch (Exception ex)
            {
                CommandLine.WriteLineColor(ConsoleColor.DarkRed, "{0}", ex);
            }

            CommandLine.Pause();
        }
    }
}