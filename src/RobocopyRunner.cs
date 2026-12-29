using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace RobocopyGUI
{
    public enum RunnerState
    {
        Idle,
        Running,
        Paused,
        Stopping
    }

    public enum LogLevel
    {
        Normal,
        Info,
        Success,
        Warning,
        Error,
        Muted
    }

    public class RobocopyCompletedEventArgs : EventArgs
    {
        public int ExitCode { get; set; }
        public bool WasInterrupted { get; set; }
        public bool WasSimulation { get; set; }
        public bool IsSuccess { get; set; }
        public string SummaryTitle { get; set; }
        public string SummaryDetails { get; set; }
        public TimeSpan Elapsed { get; set; }
        public int FilesDetected { get; set; }
        public int ErrorsDetected { get; set; }
    }

    public class RobocopyRunner : IDisposable
    {
        private readonly object _lock = new object();
        private Process _process;
        private RunnerState _state = RunnerState.Idle;
        private bool _wasInterrupted;
        private bool _wasSimulation;
        private Stopwatch _stopwatch = new Stopwatch();
        private int _filesDetected;
        private int _errorsDetected;

        private static readonly Regex PercentRegex = new Regex(@"^\s*(\d+(?:[\.,]\d+)?)\s*%\s*$", RegexOptions.Compiled);
        private static readonly Regex FileLineRegex = new Regex(@"^\s*(Nuevo archivo|New File|Más reciente|Newer|Más antiguo|Older|Modificado|Modified|Mismo|Same|Extra|EXTRA|Copiado|100%)\s+", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex ErrorLineRegex = new Regex(@"(ERROR\s+\d+|Acceso denegado|Access is denied|El sistema no puede encontrar|cannot find the path|no es válido|INVALID)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public RunnerState State
        {
            get { lock (_lock) { return _state; } }
        }

        public TimeSpan Elapsed
        {
            get { return _stopwatch.Elapsed; }
        }

        public int FilesDetected { get { return _filesDetected; } }
        public int ErrorsDetected { get { return _errorsDetected; } }

        public event Action<RunnerState> StateChanged;
        public event Action<string, LogLevel> OutputReceived;
        public event Action<double> FileProgressChanged;
        public event Action<string> CurrentFileChanged;
        public event Action<RobocopyCompletedEventArgs> Completed;

        public bool Start(string arguments, bool isUnicode, bool isSimulation)
        {
            lock (_lock)
            {
                if (_state != RunnerState.Idle) return false;
                _state = RunnerState.Running;
                _wasInterrupted = false;
                _wasSimulation = isSimulation;
                _filesDetected = 0;
                _errorsDetected = 0;
                _stopwatch.Reset();
                _stopwatch.Start();
            }

            RaiseStateChanged(RunnerState.Running);

            var thread = new Thread(delegate()
            {
                RunInternal(arguments, isUnicode, isSimulation);
            });
            thread.IsBackground = true;
            thread.Start();
            return true;
        }

        private void RunInternal(string arguments, bool isUnicode, bool isSimulation)
        {
            int exitCode = -1;
            try
            {
                Encoding outputEncoding;
                if (isUnicode)
                {
                    outputEncoding = Encoding.Unicode;
                }
                else
                {
                    try
                    {
                        outputEncoding = Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.OEMCodePage);
                    }
                    catch
                    {
                        outputEncoding = Encoding.Default;
                    }
                }

                var psi = new ProcessStartInfo
                {
                    FileName = "robocopy.exe",
                    Arguments = arguments,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    StandardOutputEncoding = outputEncoding,
                    StandardErrorEncoding = outputEncoding
                };

                var proc = new Process();
                proc.StartInfo = psi;

                lock (_lock)
                {
                    _process = proc;
                }

                RaiseOutput("══════════════════════════════════════════════════════════════════════", LogLevel.Muted);
                RaiseOutput((isSimulation ? "[SIMULACIÓN /L] " : "[EJECUTANDO] ") + "robocopy " + arguments, LogLevel.Info);
                RaiseOutput("══════════════════════════════════════════════════════════════════════", LogLevel.Muted);

                proc.Start();

                var stderrThread = new Thread(delegate()
                {
                    ReadStreamLoop(proc.StandardError, true);
                });
                stderrThread.IsBackground = true;
                stderrThread.Start();

                ReadStreamLoop(proc.StandardOutput, false);

                proc.WaitForExit();
                stderrThread.Join(1500);
                exitCode = proc.ExitCode;
            }
            catch (Exception ex)
            {
                _errorsDetected++;
                RaiseOutput("Error al ejecutar Robocopy: " + ex.Message, LogLevel.Error);
            }
            finally
            {
                _stopwatch.Stop();
                bool interrupted;
                lock (_lock)
                {
                    interrupted = _wasInterrupted;
                    if (_process != null)
                    {
                        try { _process.Dispose(); } catch { }
                        _process = null;
                    }
                    _state = RunnerState.Idle;
                }

                RaiseStateChanged(RunnerState.Idle);

                var completedArgs = BuildCompletedSummary(exitCode, interrupted, isSimulation);
                if (Completed != null)
                {
                    Completed(completedArgs);
                }
            }
        }

        private void ReadStreamLoop(StreamReader reader, bool isErrorStream)
        {
            var sb = new StringBuilder();
            char[] buffer = new char[1024];
            int count;
            try
            {
                while ((count = reader.Read(buffer, 0, buffer.Length)) > 0)
                {
                    for (int i = 0; i < count; i++)
                    {
                        char c = buffer[i];
                        if (c == '\r' || c == '\n')
                        {
                            if (sb.Length > 0)
                            {
                                ProcessLine(sb.ToString(), isErrorStream);
                                sb.Clear();
                            }
                        }
                        else
                        {
                            sb.Append(c);
                        }
                    }
                }
                if (sb.Length > 0)
                {
                    ProcessLine(sb.ToString(), isErrorStream);
                }
            }
            catch
            {
                // Stream closed when process exits or is stopped
            }
        }

        private void ProcessLine(string rawLine, bool isErrorStream)
        {
            if (string.IsNullOrEmpty(rawLine)) return;

            string trimmed = rawLine.Trim();
            if (trimmed.Length == 0) return;

            // Check if this is a progress percentage update (e.g. " 45.2%")
            Match pctMatch = PercentRegex.Match(trimmed);
            if (pctMatch.Success)
            {
                string numStr = pctMatch.Groups[1].Value.Replace(',', '.');
                double pct;
                if (double.TryParse(numStr, NumberStyles.Any, CultureInfo.InvariantCulture, out pct))
                {
                    if (pct < 0) pct = 0;
                    if (pct > 100) pct = 100;
                    if (FileProgressChanged != null) FileProgressChanged(pct);
                }
                return; // Do not spam the log with raw percentage lines
            }

            // Detect errors
            LogLevel level = isErrorStream ? LogLevel.Error : LogLevel.Normal;
            if (isErrorStream || ErrorLineRegex.IsMatch(rawLine))
            {
                level = LogLevel.Error;
                Interlocked.Increment(ref _errorsDetected);
            }
            else if (trimmed.StartsWith("---") || trimmed.StartsWith("ROBOCOPY"))
            {
                level = LogLevel.Muted;
            }
            else if (trimmed.StartsWith("*EXTRA", StringComparison.OrdinalIgnoreCase))
            {
                level = LogLevel.Warning;
            }
            else if (FileLineRegex.IsMatch(rawLine))
            {
                level = LogLevel.Success;
                Interlocked.Increment(ref _filesDetected);

                // Extract approximate filename (last tab-separated segment)
                string[] parts = rawLine.Split('\t');
                if (parts.Length > 0)
                {
                    string candidate = parts[parts.Length - 1].Trim();
                    if (!string.IsNullOrEmpty(candidate) && CurrentFileChanged != null)
                    {
                        CurrentFileChanged(candidate);
                    }
                }
            }
            else if (rawLine.IndexOf('\t') >= 0 && (trimmed.EndsWith("\\") || trimmed.Contains(":\\")))
            {
                string[] parts = rawLine.Split('\t');
                string candidate = parts[parts.Length - 1].Trim();
                if (!string.IsNullOrEmpty(candidate) && CurrentFileChanged != null)
                {
                    CurrentFileChanged(candidate);
                }
            }

            RaiseOutput(rawLine, level);
        }

        public bool Pause()
        {
            Process proc;
            lock (_lock)
            {
                if (_state != RunnerState.Running || _process == null) return false;
                proc = _process;
            }

            if (NativeMethods.SuspendProcessThreads(proc))
            {
                lock (_lock)
                {
                    if (_state == RunnerState.Running)
                    {
                        _state = RunnerState.Paused;
                        _stopwatch.Stop();
                    }
                }
                RaiseOutput("⏸ Proceso PAUSADO por el usuario. Pulsa 'Reanudar' para continuar.", LogLevel.Warning);
                RaiseStateChanged(RunnerState.Paused);
                return true;
            }
            return false;
        }

        public bool Resume()
        {
            Process proc;
            lock (_lock)
            {
                if (_state != RunnerState.Paused || _process == null) return false;
                proc = _process;
            }

            NativeMethods.ResumeProcessThreads(proc);
            lock (_lock)
            {
                if (_state == RunnerState.Paused)
                {
                    _state = RunnerState.Running;
                    _stopwatch.Start();
                }
            }
            RaiseOutput("▶ Proceso REANUDADO.", LogLevel.Info);
            RaiseStateChanged(RunnerState.Running);
            return true;
        }

        public void Stop()
        {
            Process proc;
            bool wasPaused;
            lock (_lock)
            {
                if (_state == RunnerState.Idle || _process == null) return;
                wasPaused = (_state == RunnerState.Paused);
                _wasInterrupted = true;
                _state = RunnerState.Stopping;
                proc = _process;
            }

            RaiseStateChanged(RunnerState.Stopping);
            RaiseOutput("⏹ Interrumpiendo Robocopy de forma segura...", LogLevel.Warning);

            try
            {
                if (wasPaused)
                {
                    // Always resume threads before terminating so Windows releases handles cleanly
                    NativeMethods.ResumeProcessThreads(proc);
                }
                if (!proc.HasExited)
                {
                    proc.Kill();
                }
            }
            catch (Exception ex)
            {
                RaiseOutput("Aviso al detener el proceso: " + ex.Message, LogLevel.Warning);
            }
        }

        private RobocopyCompletedEventArgs BuildCompletedSummary(int exitCode, bool interrupted, bool isSimulation)
        {
            var args = new RobocopyCompletedEventArgs
            {
                ExitCode = exitCode,
                WasInterrupted = interrupted,
                WasSimulation = isSimulation,
                Elapsed = _stopwatch.Elapsed,
                FilesDetected = _filesDetected,
                ErrorsDetected = _errorsDetected
            };

            if (interrupted)
            {
                args.IsSuccess = false;
                args.SummaryTitle = "Operación interrumpida por el usuario";
                args.SummaryDetails = "El proceso se detuvo de forma controlada. Puedes volver a pulsar 'Iniciar' para continuar desde donde se quedó (Robocopy omitirá los archivos ya copiados).";
                return args;
            }

            if (exitCode < 0)
            {
                args.IsSuccess = false;
                args.SummaryTitle = "No se pudo ejecutar Robocopy";
                args.SummaryDetails = "Verifica los permisos y los parámetros especificados.";
                return args;
            }

            var flags = new List<string>();
            if (exitCode == 0)
            {
                flags.Add("Sin cambios: el origen y el destino ya estaban sincronizados (no se copió ningún archivo).");
            }
            else
            {
                if ((exitCode & 1) != 0) flags.Add("Uno o más archivos se copiaron correctamente.");
                if ((exitCode & 2) != 0) flags.Add("Se detectaron archivos o directorios extra en el destino.");
                if ((exitCode & 4) != 0) flags.Add("Se detectaron archivos o directorios no coincidentes (mismatched).");
                if ((exitCode & 8) != 0) flags.Add("Algunos archivos o directorios NO se pudieron copiar (se superó el límite de reintentos).");
                if ((exitCode & 16) != 0) flags.Add("Error grave: error de uso, acceso denegado o rutas inválidas (no se copiaron archivos).");
            }

            args.IsSuccess = (exitCode >= 0 && exitCode < 8);
            if (isSimulation)
            {
                args.SummaryTitle = args.IsSuccess
                    ? string.Format("Simulación (/L) completada sin errores (Código {0})", exitCode)
                    : string.Format("Simulación (/L) finalizada con errores (Código {0})", exitCode);
            }
            else
            {
                args.SummaryTitle = args.IsSuccess
                    ? string.Format("Copia finalizada correctamente (Código {0})", exitCode)
                    : string.Format("Copia finalizada con errores (Código {0})", exitCode);
            }
            args.SummaryDetails = string.Join(" ", flags.ToArray());
            return args;
        }

        private void RaiseStateChanged(RunnerState state)
        {
            if (StateChanged != null) StateChanged(state);
        }

        private void RaiseOutput(string text, LogLevel level)
        {
            if (OutputReceived != null) OutputReceived(text, level);
        }

        public void Dispose()
        {
            Stop();
        }
    }
}
