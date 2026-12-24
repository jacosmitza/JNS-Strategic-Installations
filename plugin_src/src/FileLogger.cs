// Author: Jaco Smit & Google Gemini
// Date: 2026-12-17

using System;
using System.IO;
using System.Text;

namespace JNS.AirfieldOps
{
    /// <summary>
    /// Thread-safe, local-first, size-capped file logger writing sanitised diagnostics
    /// alongside BepInEx logs without accumulating unbounded disk usage.
    /// </summary>
    internal sealed class FileLogger
    {
        private const long MaxLogBytes = 256 * 1024; // 256 KB cap
        private readonly object _sync = new object();
        private readonly string _logPath;
        private readonly string _backupPath;

        public FileLogger(string logDirectory, string fileName)
        {
            if (string.IsNullOrEmpty(logDirectory))
            {
                logDirectory = ".";
            }
            if (string.IsNullOrEmpty(fileName))
            {
                fileName = "JNS.AirfieldOps.log";
            }

            _logPath = Path.Combine(logDirectory, fileName);
            _backupPath = _logPath + ".old";
        }

        public void Info(string message)
        {
            Write("INFO", message);
        }

        public void Warn(string message)
        {
            Write("WARN", message);
        }

        public void Error(string message, Exception ex)
        {
            string full = ex == null ? message : message + " | " + ex.GetType().Name + ": " + ex.Message;
            Write("ERROR", full);
        }

        private void Write(string level, string message)
        {
            lock (_sync)
            {
                try
                {
                    PruneIfOversized();
                    string line = string.Format(
                        "[{0:yyyy-MM-dd HH:mm:ss} UTC] [{1}] {2}{3}",
                        DateTime.UtcNow,
                        level,
                        message ?? string.Empty,
                        Environment.NewLine);
                    File.AppendAllText(_logPath, line, new UTF8Encoding(false));
                }
                catch
                {
                    // Never allow logging failures to disrupt game execution.
                }
            }
        }

        private void PruneIfOversized()
        {
            if (!File.Exists(_logPath))
            {
                return;
            }

            FileInfo fi = new FileInfo(_logPath);
            if (fi.Length < MaxLogBytes)
            {
                return;
            }

            if (File.Exists(_backupPath))
            {
                File.Delete(_backupPath);
            }
            File.Move(_logPath, _backupPath);
        }
    }
}
