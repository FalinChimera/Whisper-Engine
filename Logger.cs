using System;
using System.IO;
using System.Text;
using System.Diagnostics;

namespace MalkavianWhispers
{
    public static class Logger
    {
        private static readonly object _lock = new object();
        private static string _logFile;

        public static void Init()
        {
            try
            {
                string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs");
                Directory.CreateDirectory(dir);

                _logFile = Path.Combine(
                    dir,
                    $"WhisperEngine_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.log"
                );

                Write("=== Whisper Engine Started ===");
                Write($"OS: {Environment.OSVersion}");
                Write($".NET: {Environment.Version}");
                Write($"64-bit OS: {Environment.Is64BitOperatingSystem}");
                Write($"Process ID: {Process.GetCurrentProcess().Id}");
            }
            catch { }
        }

        public static void Write(string msg)
        {
            try
            {
                lock (_lock)
                {
                    File.AppendAllText(
                        _logFile,
                        $"[{DateTime.Now:HH:mm:ss.fff}] {msg}\n",
                        Encoding.UTF8
                    );
                }
            }
            catch { }
        }

        public static void Error(string context, Exception ex)
        {
            Write("!!! ERROR !!!");
            Write($"Context: {context}");
            if (ex != null)
                Write(ex.ToString());
        }
    }
}