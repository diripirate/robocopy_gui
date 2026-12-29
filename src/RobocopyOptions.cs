using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Serialization;

namespace RobocopyGUI
{
    public class ValidationResult
    {
        public List<string> Errors { get; set; }
        public List<string> Warnings { get; set; }
        public List<string> DestructiveNotes { get; set; }

        public ValidationResult()
        {
            Errors = new List<string>();
            Warnings = new List<string>();
            DestructiveNotes = new List<string>();
        }

        public bool IsValid { get { return Errors.Count == 0; } }
        public bool IsDestructive { get { return DestructiveNotes.Count > 0; } }
    }

    [Serializable]
    public class RobocopyOptions
    {
        // --- Rutas y archivos ---
        public string Source { get; set; }
        public string Destination { get; set; }
        public string FilePatterns { get; set; }

        // --- 1. Opciones de copia ---
        public bool SubdirsNonEmpty { get; set; }      // /S
        public bool SubdirsEmpty { get; set; }         // /E
        public bool UseLevels { get; set; }            // /LEV:n
        public string Levels { get; set; }

        public bool RestartableMode { get; set; }      // /Z
        public bool BackupMode { get; set; }           // /B
        public bool RestartableOrBackup { get; set; }  // /ZB
        public bool UnbufferedIO { get; set; }         // /J
        public bool EfsRaw { get; set; }               // /EFSRAW

        // /COPY:DATSOUX
        public bool UseCustomCopyFlags { get; set; }
        public bool CopyD { get; set; }
        public bool CopyA { get; set; }
        public bool CopyT { get; set; }
        public bool CopyS { get; set; }
        public bool CopyO { get; set; }
        public bool CopyU { get; set; }
        public bool CopyX { get; set; }

        public bool CopySec { get; set; }              // /SEC
        public bool CopyAll { get; set; }              // /COPYALL
        public bool NoCopy { get; set; }               // /NOCOPY
        public bool SecFix { get; set; }               // /SECFIX
        public bool TimFix { get; set; }               // /TIMFIX

        // /DCOPY:DATEX
        public bool UseCustomDCopyFlags { get; set; }
        public bool DCopyD { get; set; }
        public bool DCopyA { get; set; }
        public bool DCopyT { get; set; }
        public bool DCopyE { get; set; }
        public bool DCopyX { get; set; }
        public bool NoDCopy { get; set; }              // /NODCOPY

        // Opciones potencialmente destructivas
        public bool Purge { get; set; }                // /PURGE
        public bool Mirror { get; set; }               // /MIR
        public bool MoveFiles { get; set; }            // /MOV
        public bool MoveFilesAndDirs { get; set; }     // /MOVE

        // Atributos post-copia
        public string AddAttributes { get; set; }      // /A+:
        public string RemoveAttributes { get; set; }   // /A-:

        // Estructura / compatibilidad / vinculos
        public bool CreateTreeZeroLen { get; set; }    // /CREATE
        public bool FatNames { get; set; }             // /FAT
        public bool DisableLongPaths { get; set; }     // /256
        public bool CopyJunctions { get; set; }        // /SJ
        public bool CopySymlinks { get; set; }         // /SL

        // Rendimiento
        public bool UseMultithread { get; set; }       // /MT[:n]
        public string ThreadCount { get; set; }
        public bool NoOffload { get; set; }            // /NOOFFLOAD
        public bool Compress { get; set; }             // /COMPRESS
        public string SparseMode { get; set; }         // "", "DEFAULT", "Y", "N" (/SPARSE[:Y/N])
        public bool NoClone { get; set; }              // /NOCLONE

        // --- 2. Opciones de seleccion de archivos ---
        public bool OnlyArchiveAttr { get; set; }      // /A
        public bool OnlyArchiveReset { get; set; }     // /M
        public string IncludeAttributes { get; set; }  // /IA:
        public string ExcludeAttributes { get; set; }  // /XA:
        public string ExcludeFiles { get; set; }       // /XF
        public string ExcludeDirs { get; set; }        // /XD

        public bool ExcludeChanged { get; set; }       // /XC
        public bool ExcludeNewer { get; set; }         // /XN
        public bool ExcludeOlder { get; set; }         // /XO
        public bool ExcludeExtra { get; set; }         // /XX
        public bool ExcludeLonely { get; set; }        // /XL
        public bool IncludeSame { get; set; }          // /IS
        public bool IncludeTweaked { get; set; }       // /IT
        public bool IncludeModified { get; set; }      // /IM

        public string MaxSize { get; set; }            // /MAX:n
        public string MinSize { get; set; }            // /MIN:n
        public string MaxAge { get; set; }             // /MAXAGE:n
        public string MinAge { get; set; }             // /MINAGE:n
        public string MaxLastAccess { get; set; }      // /MAXLAD:n
        public string MinLastAccess { get; set; }      // /MINLAD:n

        public bool FatFileTimes { get; set; }         // /FFT
        public bool CompensateDst { get; set; }        // /DST
        public bool ExcludeAllJunctions { get; set; }  // /XJ
        public bool ExcludeDirJunctions { get; set; }  // /XJD
        public bool ExcludeFileSymlinks { get; set; }  // /XJF

        // --- 3. Reintentos, limitacion de E/S y programacion ---
        public bool UseRetries { get; set; }           // /R:n
        public string Retries { get; set; }
        public bool UseWait { get; set; }              // /W:n
        public string WaitSeconds { get; set; }
        public bool SaveRetriesToReg { get; set; }     // /REG
        public bool WaitForShareNames { get; set; }    // /TBD

        public bool LowFreeSpaceMode { get; set; }     // /LFSM
        public string LowFreeSpaceFloor { get; set; }  // /LFSM:n[KMG]

        public string InterPacketGap { get; set; }     // /IPG:n
        public string IoMaxSize { get; set; }          // /IoMaxSize:n[KMG]
        public string IoRate { get; set; }             // /IoRate:n[KMG]
        public string IoThreshold { get; set; }        // /Threshold:n[KMG]

        public string MonitorChanges { get; set; }     // /MON:n
        public string MonitorMinutes { get; set; }     // /MOT:m
        public string RunHours { get; set; }           // /RH:hhmm-hhmm
        public bool CheckRunHoursPerFile { get; set; } // /PF

        // --- 4. Registro y trabajos ---
        public bool ListOnly { get; set; }             // /L
        public bool ReportExtra { get; set; }          // /X
        public bool Verbose { get; set; }              // /V
        public bool IncludeTimestamps { get; set; }    // /TS
        public bool IncludeFullPath { get; set; }      // /FP
        public bool SizesInBytes { get; set; }         // /BYTES
        public bool NoSizes { get; set; }              // /NS
        public bool NoClasses { get; set; }            // /NC
        public bool NoFileList { get; set; }           // /NFL
        public bool NoDirList { get; set; }            // /NDL
        public bool NoProgress { get; set; }           // /NP
        public bool ShowEta { get; set; }              // /ETA
        public bool NoJobHeader { get; set; }          // /NJH
        public bool NoJobSummary { get; set; }         // /NJS
        public bool OutputUnicode { get; set; }        // /UNICODE

        public string LogMode { get; set; }            // "", "LOG", "LOG+", "UNILOG", "UNILOG+"
        public string LogFilePath { get; set; }
        public bool TeeOutput { get; set; }            // /TEE

        public string LoadJobName { get; set; }        // /JOB:name
        public string SaveJobName { get; set; }        // /SAVE:name
        public bool QuitAfterParse { get; set; }       // /QUIT
        public bool NoSourceDir { get; set; }          // /NOSD
        public bool NoDestDir { get; set; }            // /NODD
        public bool IncludeFollowingFiles { get; set; }// /IF
        public string ExtraRawArgs { get; set; }

        public RobocopyOptions()
        {
            ApplySafeDefault();
        }

        public void ResetAll()
        {
            Source = Source ?? "";
            Destination = Destination ?? "";
            FilePatterns = "*.*";

            SubdirsNonEmpty = false;
            SubdirsEmpty = false;
            UseLevels = false;
            Levels = "";
            RestartableMode = false;
            BackupMode = false;
            RestartableOrBackup = false;
            UnbufferedIO = false;
            EfsRaw = false;

            UseCustomCopyFlags = false;
            CopyD = true; CopyA = true; CopyT = true;
            CopyS = false; CopyO = false; CopyU = false; CopyX = false;

            CopySec = false;
            CopyAll = false;
            NoCopy = false;
            SecFix = false;
            TimFix = false;

            UseCustomDCopyFlags = false;
            DCopyD = true; DCopyA = true; DCopyT = true; DCopyE = false; DCopyX = false;
            NoDCopy = false;

            Purge = false;
            Mirror = false;
            MoveFiles = false;
            MoveFilesAndDirs = false;

            AddAttributes = "";
            RemoveAttributes = "";

            CreateTreeZeroLen = false;
            FatNames = false;
            DisableLongPaths = false;
            CopyJunctions = false;
            CopySymlinks = false;

            UseMultithread = false;
            ThreadCount = "8";
            NoOffload = false;
            Compress = false;
            SparseMode = "";
            NoClone = false;

            OnlyArchiveAttr = false;
            OnlyArchiveReset = false;
            IncludeAttributes = "";
            ExcludeAttributes = "";
            ExcludeFiles = "";
            ExcludeDirs = "";

            ExcludeChanged = false;
            ExcludeNewer = false;
            ExcludeOlder = false;
            ExcludeExtra = false;
            ExcludeLonely = false;
            IncludeSame = false;
            IncludeTweaked = false;
            IncludeModified = false;

            MaxSize = "";
            MinSize = "";
            MaxAge = "";
            MinAge = "";
            MaxLastAccess = "";
            MinLastAccess = "";

            FatFileTimes = false;
            CompensateDst = false;
            ExcludeAllJunctions = false;
            ExcludeDirJunctions = false;
            ExcludeFileSymlinks = false;

            UseRetries = true;
            Retries = "3";
            UseWait = true;
            WaitSeconds = "5";
            SaveRetriesToReg = false;
            WaitForShareNames = false;

            LowFreeSpaceMode = false;
            LowFreeSpaceFloor = "";

            InterPacketGap = "";
            IoMaxSize = "";
            IoRate = "";
            IoThreshold = "";

            MonitorChanges = "";
            MonitorMinutes = "";
            RunHours = "";
            CheckRunHoursPerFile = false;

            ListOnly = false;
            ReportExtra = false;
            Verbose = false;
            IncludeTimestamps = false;
            IncludeFullPath = false;
            SizesInBytes = false;
            NoSizes = false;
            NoClasses = false;
            NoFileList = false;
            NoDirList = false;
            NoProgress = false;
            ShowEta = true;
            NoJobHeader = false;
            NoJobSummary = false;
            OutputUnicode = false;

            LogMode = "";
            LogFilePath = "";
            TeeOutput = false;

            LoadJobName = "";
            SaveJobName = "";
            QuitAfterParse = false;
            NoSourceDir = false;
            NoDestDir = false;
            IncludeFollowingFiles = false;
            ExtraRawArgs = "";
        }

        public void ApplySafeDefault()
        {
            string src = Source;
            string dst = Destination;
            ResetAll();
            Source = src ?? "";
            Destination = dst ?? "";
            SubdirsEmpty = true;          // /E
            UseCustomDCopyFlags = true;
            DCopyD = true; DCopyA = true; DCopyT = true; // /DCOPY:DAT
            UseMultithread = true;
            ThreadCount = "8";            // /MT:8
            UseRetries = true;
            Retries = "3";                // /R:3
            UseWait = true;
            WaitSeconds = "5";            // /W:5
            ShowEta = true;               // /ETA
        }

        public void ApplyPreset(string presetId)
        {
            string src = Source;
            string dst = Destination;
            ResetAll();
            Source = src ?? "";
            Destination = dst ?? "";

            switch (presetId)
            {
                case "fast":
                    SubdirsEmpty = true;
                    UnbufferedIO = true;      // /J
                    UseMultithread = true;
                    ThreadCount = "16";       // /MT:16
                    UseCustomDCopyFlags = true;
                    DCopyD = true; DCopyA = true; DCopyT = true;
                    UseRetries = true; Retries = "2";
                    UseWait = true; WaitSeconds = "3";
                    ShowEta = true;
                    break;

                case "resumable":
                    SubdirsEmpty = true;
                    RestartableMode = true;   // /Z
                    UseMultithread = true;
                    ThreadCount = "8";
                    UseCustomDCopyFlags = true;
                    DCopyD = true; DCopyA = true; DCopyT = true;
                    UseRetries = true; Retries = "5";
                    UseWait = true; WaitSeconds = "5";
                    ShowEta = true;
                    break;

                case "mirror":
                    Mirror = true;            // /MIR
                    UseMultithread = true;
                    ThreadCount = "8";
                    UseCustomDCopyFlags = true;
                    DCopyD = true; DCopyA = true; DCopyT = true;
                    UseRetries = true; Retries = "3";
                    UseWait = true; WaitSeconds = "5";
                    ShowEta = true;
                    break;

                case "move":
                    SubdirsEmpty = true;
                    MoveFilesAndDirs = true;  // /MOVE
                    UseMultithread = true;
                    ThreadCount = "8";
                    UseRetries = true; Retries = "3";
                    UseWait = true; WaitSeconds = "5";
                    ShowEta = true;
                    break;

                case "backup":
                    SubdirsEmpty = true;
                    RestartableOrBackup = true; // /ZB
                    CopyAll = true;             // /COPYALL
                    UseCustomDCopyFlags = true;
                    DCopyD = true; DCopyA = true; DCopyT = true;
                    UseRetries = true; Retries = "3";
                    UseWait = true; WaitSeconds = "5";
                    ShowEta = true;
                    break;

                default: // "safe"
                    ApplySafeDefault();
                    break;
            }
        }

        public static string QuoteRobocopyPath(string rawPath)
        {
            if (string.IsNullOrWhiteSpace(rawPath)) return "\"\"";
            string p = rawPath.Trim().Trim('"');

            // Preserve drive root like C:\ as "C:\\" so Windows CommandLineToArgvW does not escape closing quote
            if (Regex.IsMatch(p, @"^[A-Za-z]:\\+$"))
            {
                p = p.Substring(0, 2) + @"\\";
                return "\"" + p + "\"";
            }

            // Strip trailing backslashes for regular paths and UNC shares
            p = p.TrimEnd('\\');
            if (Regex.IsMatch(p, @"^[A-Za-z]:$"))
            {
                p = p + @"\\";
            }
            return "\"" + p + "\"";
        }

        public static List<string> SplitTokens(string input)
        {
            var result = new List<string>();
            if (string.IsNullOrWhiteSpace(input)) return result;

            bool inQuotes = false;
            var current = new StringBuilder();
            for (int i = 0; i < input.Length; i++)
            {
                char c = input[i];
                if (c == '"')
                {
                    inQuotes = !inQuotes;
                }
                else if (char.IsWhiteSpace(c) && !inQuotes)
                {
                    if (current.Length > 0)
                    {
                        result.Add(current.ToString());
                        current.Clear();
                    }
                }
                else
                {
                    current.Append(c);
                }
            }
            if (current.Length > 0) result.Add(current.ToString());
            return result;
        }

        private static string QuoteTokenIfNeeded(string token)
        {
            if (string.IsNullOrEmpty(token)) return "\"\"";
            string clean = token.Trim().Trim('"');
            if (clean.EndsWith("\\") && !Regex.IsMatch(clean, @"^[A-Za-z]:\\$"))
            {
                clean = clean.TrimEnd('\\');
            }
            if (clean.IndexOf(' ') >= 0 || clean.IndexOf('\t') >= 0 || clean.EndsWith("\\"))
            {
                if (clean.EndsWith("\\")) clean = clean + "\\";
                return "\"" + clean + "\"";
            }
            return clean;
        }

        public string BuildArguments(bool forceSimulation)
        {
            var args = new List<string>();

            // Source & Destination
            if (!NoSourceDir)
            {
                if (!string.IsNullOrWhiteSpace(Source))
                    args.Add(QuoteRobocopyPath(Source));
            }
            if (!NoDestDir)
            {
                if (!string.IsNullOrWhiteSpace(Destination))
                    args.Add(QuoteRobocopyPath(Destination));
            }

            // File patterns
            if (IncludeFollowingFiles)
            {
                args.Add("/IF");
            }
            var patterns = SplitTokens(FilePatterns);
            if (patterns.Count > 0)
            {
                bool isOnlyDefault = (patterns.Count == 1 && patterns[0] == "*.*");
                if (!isOnlyDefault || IncludeFollowingFiles)
                {
                    foreach (var pat in patterns)
                        args.Add(QuoteTokenIfNeeded(pat));
                }
            }

            // --- 1. Copy options ---
            if (Mirror)
            {
                args.Add("/MIR");
            }
            else
            {
                if (SubdirsEmpty) args.Add("/E");
                else if (SubdirsNonEmpty) args.Add("/S");
                if (Purge) args.Add("/PURGE");
            }

            if (UseLevels && !string.IsNullOrWhiteSpace(Levels))
                args.Add("/LEV:" + Levels.Trim());

            if (RestartableOrBackup) args.Add("/ZB");
            else if (RestartableMode) args.Add("/Z");
            else if (BackupMode) args.Add("/B");

            if (UnbufferedIO) args.Add("/J");
            if (EfsRaw) args.Add("/EFSRAW");

            if (CopyAll) args.Add("/COPYALL");
            else if (NoCopy) args.Add("/NOCOPY");
            else if (CopySec) args.Add("/SEC");
            else if (UseCustomCopyFlags)
            {
                string flags = (CopyD ? "D" : "") + (CopyA ? "A" : "") + (CopyT ? "T" : "") +
                               (CopyS ? "S" : "") + (CopyO ? "O" : "") + (CopyU ? "U" : "") + (CopyX ? "X" : "");
                if (!string.IsNullOrEmpty(flags))
                    args.Add("/COPY:" + flags);
            }

            if (SecFix) args.Add("/SECFIX");
            if (TimFix) args.Add("/TIMFIX");

            if (NoDCopy) args.Add("/NODCOPY");
            else if (UseCustomDCopyFlags)
            {
                string dflags = (DCopyD ? "D" : "") + (DCopyA ? "A" : "") + (DCopyT ? "T" : "") +
                                (DCopyE ? "E" : "") + (DCopyX ? "X" : "");
                if (!string.IsNullOrEmpty(dflags))
                    args.Add("/DCOPY:" + dflags);
            }

            if (MoveFilesAndDirs) args.Add("/MOVE");
            else if (MoveFiles) args.Add("/MOV");

            if (!string.IsNullOrWhiteSpace(AddAttributes))
                args.Add("/A+:" + AddAttributes.Trim().ToUpperInvariant());
            if (!string.IsNullOrWhiteSpace(RemoveAttributes))
                args.Add("/A-:" + RemoveAttributes.Trim().ToUpperInvariant());

            if (CreateTreeZeroLen) args.Add("/CREATE");
            if (FatNames) args.Add("/FAT");
            if (DisableLongPaths) args.Add("/256");
            if (CopyJunctions) args.Add("/SJ");
            if (CopySymlinks) args.Add("/SL");

            if (UseMultithread)
            {
                if (!string.IsNullOrWhiteSpace(ThreadCount))
                    args.Add("/MT:" + ThreadCount.Trim());
                else
                    args.Add("/MT");
            }

            if (NoOffload) args.Add("/NOOFFLOAD");
            if (Compress) args.Add("/COMPRESS");
            if (SparseMode == "DEFAULT") args.Add("/SPARSE");
            else if (SparseMode == "Y") args.Add("/SPARSE:Y");
            else if (SparseMode == "N") args.Add("/SPARSE:N");
            if (NoClone) args.Add("/NOCLONE");

            // --- 2. File selection ---
            if (OnlyArchiveReset) args.Add("/M");
            else if (OnlyArchiveAttr) args.Add("/A");

            if (!string.IsNullOrWhiteSpace(IncludeAttributes))
                args.Add("/IA:" + IncludeAttributes.Trim().ToUpperInvariant());
            if (!string.IsNullOrWhiteSpace(ExcludeAttributes))
                args.Add("/XA:" + ExcludeAttributes.Trim().ToUpperInvariant());

            var xf = SplitTokens(ExcludeFiles);
            if (xf.Count > 0)
            {
                args.Add("/XF");
                foreach (var item in xf) args.Add(QuoteTokenIfNeeded(item));
            }
            var xd = SplitTokens(ExcludeDirs);
            if (xd.Count > 0)
            {
                args.Add("/XD");
                foreach (var item in xd) args.Add(QuoteTokenIfNeeded(item));
            }

            if (ExcludeChanged) args.Add("/XC");
            if (ExcludeNewer) args.Add("/XN");
            if (ExcludeOlder) args.Add("/XO");
            if (ExcludeExtra) args.Add("/XX");
            if (ExcludeLonely) args.Add("/XL");
            if (IncludeSame) args.Add("/IS");
            if (IncludeTweaked) args.Add("/IT");
            if (IncludeModified) args.Add("/IM");

            if (!string.IsNullOrWhiteSpace(MaxSize)) args.Add("/MAX:" + MaxSize.Trim());
            if (!string.IsNullOrWhiteSpace(MinSize)) args.Add("/MIN:" + MinSize.Trim());
            if (!string.IsNullOrWhiteSpace(MaxAge)) args.Add("/MAXAGE:" + MaxAge.Trim());
            if (!string.IsNullOrWhiteSpace(MinAge)) args.Add("/MINAGE:" + MinAge.Trim());
            if (!string.IsNullOrWhiteSpace(MaxLastAccess)) args.Add("/MAXLAD:" + MaxLastAccess.Trim());
            if (!string.IsNullOrWhiteSpace(MinLastAccess)) args.Add("/MINLAD:" + MinLastAccess.Trim());

            if (FatFileTimes) args.Add("/FFT");
            if (CompensateDst) args.Add("/DST");

            if (ExcludeAllJunctions) args.Add("/XJ");
            else
            {
                if (ExcludeDirJunctions) args.Add("/XJD");
                if (ExcludeFileSymlinks) args.Add("/XJF");
            }

            // --- 3. Retries, Throttling, Monitoring ---
            if (UseRetries && !string.IsNullOrWhiteSpace(Retries))
                args.Add("/R:" + Retries.Trim());
            if (UseWait && !string.IsNullOrWhiteSpace(WaitSeconds))
                args.Add("/W:" + WaitSeconds.Trim());
            if (SaveRetriesToReg) args.Add("/REG");
            if (WaitForShareNames) args.Add("/TBD");

            if (LowFreeSpaceMode)
            {
                if (!string.IsNullOrWhiteSpace(LowFreeSpaceFloor))
                    args.Add("/LFSM:" + LowFreeSpaceFloor.Trim());
                else
                    args.Add("/LFSM");
            }

            if (!string.IsNullOrWhiteSpace(InterPacketGap)) args.Add("/IPG:" + InterPacketGap.Trim());
            if (!string.IsNullOrWhiteSpace(IoMaxSize)) args.Add("/IoMaxSize:" + IoMaxSize.Trim());
            if (!string.IsNullOrWhiteSpace(IoRate)) args.Add("/IoRate:" + IoRate.Trim());
            if (!string.IsNullOrWhiteSpace(IoThreshold)) args.Add("/Threshold:" + IoThreshold.Trim());

            if (!string.IsNullOrWhiteSpace(MonitorChanges)) args.Add("/MON:" + MonitorChanges.Trim());
            if (!string.IsNullOrWhiteSpace(MonitorMinutes)) args.Add("/MOT:" + MonitorMinutes.Trim());
            if (!string.IsNullOrWhiteSpace(RunHours)) args.Add("/RH:" + RunHours.Trim());
            if (CheckRunHoursPerFile) args.Add("/PF");

            // --- 4. Logging & Jobs ---
            if (ListOnly || forceSimulation) args.Add("/L");
            if (ReportExtra) args.Add("/X");
            if (Verbose) args.Add("/V");
            if (IncludeTimestamps) args.Add("/TS");
            if (IncludeFullPath) args.Add("/FP");
            if (SizesInBytes) args.Add("/BYTES");
            if (NoSizes) args.Add("/NS");
            if (NoClasses) args.Add("/NC");
            if (NoFileList) args.Add("/NFL");
            if (NoDirList) args.Add("/NDL");
            if (NoProgress) args.Add("/NP");
            if (ShowEta) args.Add("/ETA");
            if (NoJobHeader) args.Add("/NJH");
            if (NoJobSummary) args.Add("/NJS");
            if (OutputUnicode) args.Add("/UNICODE");

            if (!string.IsNullOrWhiteSpace(LogMode) && !string.IsNullOrWhiteSpace(LogFilePath))
            {
                string logSwitch = "/" + LogMode + ":" + QuoteRobocopyPath(LogFilePath);
                args.Add(logSwitch);
                if (TeeOutput) args.Add("/TEE");
            }
            else if (TeeOutput)
            {
                args.Add("/TEE");
            }

            if (!string.IsNullOrWhiteSpace(LoadJobName))
                args.Add("/JOB:" + QuoteTokenIfNeeded(LoadJobName));
            if (!string.IsNullOrWhiteSpace(SaveJobName))
                args.Add("/SAVE:" + QuoteTokenIfNeeded(SaveJobName));
            if (QuitAfterParse) args.Add("/QUIT");
            if (NoSourceDir) args.Add("/NOSD");
            if (NoDestDir) args.Add("/NODD");

            if (!string.IsNullOrWhiteSpace(ExtraRawArgs))
                args.Add(ExtraRawArgs.Trim());

            return string.Join(" ", args.ToArray());
        }

        public string BuildDisplayCommand(bool forceSimulation)
        {
            return "robocopy " + BuildArguments(forceSimulation);
        }

        public ValidationResult Validate(bool isSimulation)
        {
            var res = new ValidationResult();

            bool hasJob = !string.IsNullOrWhiteSpace(LoadJobName);

            // Check Source & Destination
            if (!NoSourceDir && !hasJob)
            {
                if (string.IsNullOrWhiteSpace(Source))
                    res.Errors.Add("Debes especificar una carpeta de Origen.");
                else if (!Directory.Exists(Source.Trim().Trim('"')))
                    res.Errors.Add("La carpeta de Origen no existe o no es accesible: " + Source);
            }

            if (!NoDestDir && !hasJob)
            {
                if (string.IsNullOrWhiteSpace(Destination))
                    res.Errors.Add("Debes especificar una carpeta de Destino.");
            }

            // Path safety checks (recursion / self-overwrite / destructive parent)
            if (!NoSourceDir && !NoDestDir &&
                !string.IsNullOrWhiteSpace(Source) && !string.IsNullOrWhiteSpace(Destination))
            {
                try
                {
                    string normSrc = Path.GetFullPath(Source.Trim().Trim('"')).TrimEnd('\\') + "\\";
                    string normDst = Path.GetFullPath(Destination.Trim().Trim('"')).TrimEnd('\\') + "\\";

                    if (string.Equals(normSrc, normDst, StringComparison.OrdinalIgnoreCase))
                    {
                        res.Errors.Add("El Origen y el Destino no pueden ser la misma carpeta.");
                    }
                    else if (normDst.StartsWith(normSrc, StringComparison.OrdinalIgnoreCase) && (SubdirsEmpty || SubdirsNonEmpty || Mirror))
                    {
                        res.Errors.Add("PELIGRO DE RECURSIÓN INFINITA: El Destino está dentro de la carpeta de Origen mientras se copian subdirectorios.");
                    }
                    else if (normSrc.StartsWith(normDst, StringComparison.OrdinalIgnoreCase) && (Mirror || Purge))
                    {
                        res.Errors.Add("PELIGRO CRÍTICO: El Origen está dentro del Destino con /MIR o /PURGE activo. Esto borraría el propio Origen.");
                    }
                }
                catch
                {
                    // Ignore path normalization issues for special UNC paths
                }
            }

            // Numeric & format validations
            int num;
            if (UseMultithread && !string.IsNullOrWhiteSpace(ThreadCount))
            {
                if (!int.TryParse(ThreadCount.Trim(), out num) || num < 1 || num > 128)
                    res.Errors.Add("El número de hilos (/MT) debe ser un entero entre 1 y 128.");
            }
            if (UseLevels && !string.IsNullOrWhiteSpace(Levels))
            {
                if (!int.TryParse(Levels.Trim(), out num) || num < 1)
                    res.Errors.Add("Los niveles (/LEV) deben ser un número entero mayor o igual a 1.");
            }
            if (UseRetries && !string.IsNullOrWhiteSpace(Retries))
            {
                if (!int.TryParse(Retries.Trim(), out num) || num < 0)
                    res.Errors.Add("El número de reintentos (/R) debe ser un entero >= 0.");
            }
            if (UseWait && !string.IsNullOrWhiteSpace(WaitSeconds))
            {
                if (!int.TryParse(WaitSeconds.Trim(), out num) || num < 0)
                    res.Errors.Add("El tiempo de espera (/W) debe ser un entero >= 0.");
            }
            if (!string.IsNullOrWhiteSpace(RunHours) && !Regex.IsMatch(RunHours.Trim(), @"^\d{4}-\d{4}$"))
            {
                res.Errors.Add("El horario (/RH) debe tener el formato HHMM-HHMM (ej. 2200-0600).");
            }
            if (!string.IsNullOrWhiteSpace(LogMode) && string.IsNullOrWhiteSpace(LogFilePath))
            {
                res.Errors.Add("Has elegido guardar registro (" + LogMode + ") pero no has indicado la ruta del archivo de log.");
            }

            // Official Robocopy incompatibilities
            if (UseMultithread && !string.IsNullOrWhiteSpace(InterPacketGap))
                res.Errors.Add("Incompatibilidad de Robocopy: /MT (multihilo) no es compatible con /IPG.");
            if (UseMultithread && EfsRaw)
                res.Errors.Add("Incompatibilidad de Robocopy: /MT (multihilo) no es compatible con /EFSRAW.");
            if (UseMultithread && LowFreeSpaceMode)
                res.Errors.Add("Incompatibilidad de Robocopy: /MT (multihilo) no es compatible con /LFSM.");
            if (EfsRaw && LowFreeSpaceMode)
                res.Errors.Add("Incompatibilidad de Robocopy: /EFSRAW no es compatible con /LFSM.");

            // Warnings
            if (!UseRetries && !UseWait)
                res.Warnings.Add("Sin /R ni /W, Robocopy usa por defecto 1 millón de reintentos cada 30 s (puede bloquearse si un archivo está en uso).");
            if (!string.IsNullOrWhiteSpace(LogMode) && !TeeOutput)
                res.Warnings.Add("Al usar /" + LogMode + " sin /TEE, la consola de la app no mostrará la salida en vivo (solo se escribirá en el archivo). Activa /TEE para verla aquí también.");
            if (BackupMode || RestartableOrBackup || CopyAll || CopyS || CopyO || CopyU)
                res.Warnings.Add("Opciones de seguridad/copia de seguridad (/B, /ZB, /COPYALL, S/O/U) pueden requerir ejecutar la aplicación como Administrador.");

            // Destructive warnings (when not simulating)
            if (!isSimulation && !ListOnly && !QuitAfterParse)
            {
                if (Mirror)
                    res.DestructiveNotes.Add("• /MIR (Espejo): ELIMINARÁ en el Destino todos los archivos y carpetas que no existan en el Origen.");
                else if (Purge)
                    res.DestructiveNotes.Add("• /PURGE (Purgar): ELIMINARÁ en el Destino todos los archivos y carpetas que no existan en el Origen.");
                if (MoveFilesAndDirs)
                    res.DestructiveNotes.Add("• /MOVE (Mover todo): ELIMINARÁ los archivos y carpetas del Origen después de copiarlos.");
                else if (MoveFiles)
                    res.DestructiveNotes.Add("• /MOV (Mover archivos): ELIMINARÁ los archivos del Origen después de copiarlos.");
                if (OnlyArchiveReset)
                    res.DestructiveNotes.Add("• /M: Restablecerá (quitará) el atributo Archivo de los archivos originales tras copiarlos.");
                if (CreateTreeZeroLen)
                    res.DestructiveNotes.Add("• /CREATE: Solo creará carpetas y archivos vacíos de 0 bytes.");
                if (SaveRetriesToReg)
                    res.DestructiveNotes.Add("• /REG: Modificará el Registro de Windows para cambiar los reintentos predeterminados de Robocopy.");
            }

            return res;
        }

        public void SaveToFile(string filePath)
        {
            var serializer = new XmlSerializer(typeof(RobocopyOptions));
            using (var writer = new StreamWriter(filePath, false, Encoding.UTF8))
            {
                serializer.Serialize(writer, this);
            }
        }

        public static RobocopyOptions LoadFromFile(string filePath)
        {
            var serializer = new XmlSerializer(typeof(RobocopyOptions));
            using (var reader = new StreamReader(filePath, Encoding.UTF8))
            {
                return (RobocopyOptions)serializer.Deserialize(reader);
            }
        }
    }
}
