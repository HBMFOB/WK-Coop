using System;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Windows.Forms;

public static class Restart
{
    public static string Digest(byte[] bytes)
    {
        using (var hash = SHA256.Create())
            return BitConverter.ToString(hash.ComputeHash(bytes));
    }

    public static void Replace(string path, string digest)
    {
        string staged = path + ".pending";
        using (var stream = File.Open(staged, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
        using (var hash = SHA256.Create())
        {
            if (BitConverter.ToString(hash.ComputeHash(stream)) != digest)
                throw new InvalidDataException("Staged file changed");
        }
        File.Replace(staged, path, path + ".bak");
    }

    [STAThread]
    static void Main(string[] args)
    {
        if (args.Length != 3 || Path.GetFileName(args[1]) != "WKCoop.dll") return;
        try
        {
            Process game = null;
            try { game = Process.GetProcessById(int.Parse(args[0])); }
            catch (ArgumentException) { /* Already closed. */ }
            if (game != null && !game.WaitForExit(120000))
                throw new TimeoutException("White Knuckle is still running.");
            Replace(args[1], args[2]);
            System.Threading.Thread.Sleep(2500);
            Process.Start(new ProcessStartInfo("steam://rungameid/3195790") { UseShellExecute = true });
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "WKCoop Update"); }
    }
}
