using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace RobocopyGUI
{
    internal static class NativeMethods
    {
        private const uint THREAD_SUSPEND_RESUME = 0x0002;

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenThread(uint dwDesiredAccess, bool bInheritHandle, uint dwThreadId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern uint SuspendThread(IntPtr hThread);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern int ResumeThread(IntPtr hThread);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CloseHandle(IntPtr hObject);

        /// <summary>
        /// Suspends all threads of a child process owned by this application (used to pause robocopy.exe).
        /// </summary>
        public static bool SuspendProcessThreads(Process process)
        {
            if (process == null || process.HasExited) return false;
            try
            {
                process.Refresh();
                bool anySuspended = false;
                foreach (ProcessThread pt in process.Threads)
                {
                    IntPtr hThread = OpenThread(THREAD_SUSPEND_RESUME, false, (uint)pt.Id);
                    if (hThread != IntPtr.Zero)
                    {
                        try
                        {
                            if (SuspendThread(hThread) != unchecked((uint)-1))
                                anySuspended = true;
                        }
                        finally
                        {
                            CloseHandle(hThread);
                        }
                    }
                }
                return anySuspended;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Resumes all threads of a previously paused child process.
        /// </summary>
        public static bool ResumeProcessThreads(Process process)
        {
            if (process == null || process.HasExited) return false;
            try
            {
                process.Refresh();
                bool anyResumed = false;
                foreach (ProcessThread pt in process.Threads)
                {
                    IntPtr hThread = OpenThread(THREAD_SUSPEND_RESUME, false, (uint)pt.Id);
                    if (hThread != IntPtr.Zero)
                    {
                        try
                        {
                            int prevCount;
                            do
                            {
                                prevCount = ResumeThread(hThread);
                                if (prevCount > 0) anyResumed = true;
                            }
                            while (prevCount > 1);
                        }
                        finally
                        {
                            CloseHandle(hThread);
                        }
                    }
                }
                return anyResumed;
            }
            catch
            {
                return false;
            }
        }

        // --- Modern Windows Vista/10/11 Folder Picker (IFileOpenDialog) ---
        [ComImport]
        [Guid("DC1C5A9C-E88A-4dde-A5A1-60F82A20AEF7")]
        private class FileOpenDialogRCW { }

        [ComImport]
        [Guid("42f85136-db7e-439c-85f1-e4075d135fc8")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IFileOpenDialog
        {
            [PreserveSig] int Show(IntPtr parent);
            void SetFileTypes();
            void SetFileTypeIndex(uint iFileType);
            void GetFileTypeIndex(out uint piFileType);
            void Advise();
            void Unadvise();
            void SetOptions(uint fos);
            void GetOptions(out uint pfos);
            void SetDefaultFolder(IShellItem psi);
            void SetFolder(IShellItem psi);
            void GetFolder(out IShellItem ppsi);
            void GetCurrentSelection(out IShellItem ppsi);
            void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string pszName);
            void GetFileName([MarshalAs(UnmanagedType.LPWStr)] out string pszName);
            void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string pszTitle);
            void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string pszText);
            void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string pszLabel);
            void GetResult(out IShellItem ppsi);
            void AddPlace(IShellItem psi, int alignment);
            void SetDefaultExtension([MarshalAs(UnmanagedType.LPWStr)] string pszDefaultExtension);
            void Close(int hr);
            void SetClientGuid();
            void ClearClientData();
            void SetFilter(IntPtr pFilter);
            void GetResults(out IntPtr ppenum);
            void GetSelectedItems(out IntPtr ppsai);
        }

        [ComImport]
        [Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellItem
        {
            void BindToHandler();
            void GetParent();
            void GetDisplayName(uint sigdnName, [MarshalAs(UnmanagedType.LPWStr)] out string ppszName);
            void GetAttributes();
            void Compare();
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
        private static extern void SHCreateItemFromParsingName(
            [MarshalAs(UnmanagedType.LPWStr)] string pszPath,
            IntPtr pbc,
            [MarshalAs(UnmanagedType.LPStruct)] Guid riid,
            [MarshalAs(UnmanagedType.Interface)] out IShellItem ppv);

        private const uint FOS_PICKFOLDERS = 0x00000020;
        private const uint FOS_FORCEFILESYSTEM = 0x00000040;
        private const uint FOS_PATHMUSTEXIST = 0x00000800;
        private const uint SIGDN_FILESYSPATH = 0x80058000;

        public static string PickFolder(IntPtr ownerHandle, string title, string initialPath)
        {
            IFileOpenDialog dialog = null;
            try
            {
                dialog = (IFileOpenDialog)new FileOpenDialogRCW();
                uint options;
                dialog.GetOptions(out options);
                dialog.SetOptions(options | FOS_PICKFOLDERS | FOS_FORCEFILESYSTEM | FOS_PATHMUSTEXIST);
                if (!string.IsNullOrWhiteSpace(title))
                    dialog.SetTitle(title);

                if (!string.IsNullOrWhiteSpace(initialPath) && System.IO.Directory.Exists(initialPath))
                {
                    try
                    {
                        IShellItem folderItem;
                        SHCreateItemFromParsingName(initialPath, IntPtr.Zero, typeof(IShellItem).GUID, out folderItem);
                        if (folderItem != null)
                        {
                            dialog.SetFolder(folderItem);
                            Marshal.ReleaseComObject(folderItem);
                        }
                    }
                    catch { }
                }

                int hr = dialog.Show(ownerHandle);
                if (hr == 0)
                {
                    IShellItem resultItem;
                    dialog.GetResult(out resultItem);
                    if (resultItem != null)
                    {
                        try
                        {
                            string path;
                            resultItem.GetDisplayName(SIGDN_FILESYSPATH, out path);
                            return path;
                        }
                        finally
                        {
                            Marshal.ReleaseComObject(resultItem);
                        }
                    }
                }
                return null;
            }
            catch
            {
                // Fallback to classic FolderBrowserDialog
                using (var dlg = new System.Windows.Forms.FolderBrowserDialog())
                {
                    dlg.Description = title;
                    if (!string.IsNullOrWhiteSpace(initialPath) && System.IO.Directory.Exists(initialPath))
                        dlg.SelectedPath = initialPath;
                    if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                        return dlg.SelectedPath;
                    return null;
                }
            }
            finally
            {
                if (dialog != null) Marshal.ReleaseComObject(dialog);
            }
        }
    }
}
