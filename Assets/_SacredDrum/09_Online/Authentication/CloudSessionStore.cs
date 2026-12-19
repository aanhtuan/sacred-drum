using System;
using System.Runtime.InteropServices;
using System.Text;

namespace SacredDrum.Gameplay
{
    // Only the rotating refresh token is persisted, never in a save game or PlayerPrefs.
    internal static class CloudSessionStore
    {
        private const string Target = "SacredDrum.ikncbkcxsgidyisoyygp";
#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct Credential
        {
            public uint flags, type;
            public string target, comment;
            public System.Runtime.InteropServices.ComTypes.FILETIME modified;
            public uint size;
            public IntPtr data;
            public uint persist, attributes;
            public IntPtr attributeList;
            public string alias, username;
        }

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool CredReadW(string target, uint type, uint flags, out IntPtr pointer);
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
        private static extern bool CredWriteW(ref Credential credential, uint flags);
        [DllImport("advapi32.dll")]
        private static extern void CredFree(IntPtr pointer);

        internal static string Read()
        {
            if (!CredReadW(Target, 1, 0, out var ptr))
                return Marshal.GetLastWin32Error() == 1168 ? "" : null;
            try
            {
                var credential = Marshal.PtrToStructure<Credential>(ptr);
                return Marshal.PtrToStringUni(credential.data, (int)credential.size / 2);
            }
            finally { CredFree(ptr); }
        }

        internal static bool Write(string value)
        {
            var item = new Credential { target = Target, type = 1, persist = 2, username = "player",
                data = Marshal.StringToCoTaskMemUni(value), size = (uint)Encoding.Unicode.GetByteCount(value) };
            try { return CredWriteW(ref item, 0); }
            finally { Marshal.ZeroFreeCoTaskMemUnicode(item.data); }
        }
#elif UNITY_EDITOR_LINUX || UNITY_STANDALONE_LINUX
        internal static string Read() => Keyring(null);
        internal static bool Write(string value) => Keyring(value) != null;

        private static string Keyring(string value)
        {
            try
            {
                var command = value == null ? "lookup" : "store --label=SacredDrum";
                using var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "/usr/bin/secret-tool", Arguments = command + " service " + Target + " user player",
                    UseShellExecute = false, RedirectStandardInput = true,
                    RedirectStandardOutput = true, RedirectStandardError = true
                });
                if (value != null) process.StandardInput.Write(value);
                process.StandardInput.Close();
                if (!process.WaitForExit(5000)) { process.Kill(); return null; }
                if (process.ExitCode == 0) return process.StandardOutput.ReadToEnd().Trim();
                if (value == null && process.ExitCode == 1 && process.StandardError.ReadToEnd().Length == 0) return "";
            }
            catch (Exception) { }
            return null;
        }
#else
        internal static string Read() => null;
        internal static bool Write(string value) => false;
#endif
    }
}
