using System;
using System.IO;
using System.Diagnostics;
using System.Reflection;

[assembly: AssemblyTitle("Yarik Strike")]
[assembly: AssemblyProduct("Yarik Strike")]
[assembly: AssemblyDescription("Yarik Strike launcher")]
[assembly: AssemblyCompany("Yarik Projects")]
[assembly: AssemblyVersion("3.0.0.0")]
[assembly: AssemblyFileVersion("3.0.0.0")]

static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        string baseDir = AppDomain.CurrentDomain.BaseDirectory;
        string project = Path.Combine(baseDir, "YarikStrike");
        string runtime = Path.Combine(baseDir, "tools", "Godot_v4.7.2-stable_win64.exe");
        string console = Path.Combine(baseDir, "tools", "Godot_v4.7.2-stable_win64_console.exe");

        if (!Directory.Exists(project))
        {
            Console.WriteLine("Project folder not found: " + project);
            return 2;
        }
        if (!File.Exists(runtime))
        {
            Console.WriteLine("Godot runtime not found: " + runtime);
            return 2;
        }

        if (args.Length > 0 && args[0] == "--test")
        {
            ProcessStartInfo ti = new ProcessStartInfo(console);
            ti.UseShellExecute = false;
            ti.RedirectStandardOutput = true;
            ti.RedirectStandardError = true;
            ti.Arguments = "--headless --path \"" + project + "\" --quit-after 120";
            ti.WorkingDirectory = baseDir;
            Process p = Process.Start(ti);
            string o = p.StandardOutput.ReadToEnd();
            string e = p.StandardError.ReadToEnd();
            p.WaitForExit();
            Console.WriteLine(o);
            if (e.Length > 0) Console.WriteLine(e);
            return p.ExitCode;
        }

        ProcessStartInfo psi = new ProcessStartInfo(runtime);
        psi.UseShellExecute = true;
        psi.Arguments = "--path \"" + project + "\"";
        psi.WorkingDirectory = baseDir;
        Process.Start(psi);
        return 0;
    }
}


