using System.Runtime.InteropServices;
using System.Text;

namespace FH6CarUnlockAll.Core;

internal static class Native
{
    public const uint ProcessCreateThread = 0x0002;
    public const uint ProcessVmOperation = 0x0008;
    public const uint ProcessVmRead = 0x0010;
    public const uint ProcessVmWrite = 0x0020;
    public const uint ProcessQueryInformation = 0x0400;
    public const uint ProcessRequiredAccess =
        ProcessCreateThread |
        ProcessVmOperation |
        ProcessVmRead |
        ProcessVmWrite |
        ProcessQueryInformation;

    public const uint MemCommit = 0x00001000;
    public const uint MemReserve = 0x00002000;
    public const uint MemRelease = 0x00008000;

    public const uint PageExecuteReadWrite = 0x40;
    public const uint PageExecuteRead = 0x20;
    public const uint PageReadWrite = 0x04;
    public const uint PageNoAccess = 0x01;
    public const uint PageGuard = 0x100;

    public const uint ListModulesAll = 0x03;
    public const uint SePrivilegeEnabled = 0x00000002;
    public const uint TokenAdjustPrivileges = 0x0020;
    public const uint TokenQuery = 0x0008;
    public const string SeDebugName = "SeDebugPrivilege";

    public const uint WaitObject0 = 0x00000000;
    public const uint WaitTimeout = 0x00000102;
    public const uint WaitFailed = 0xFFFFFFFF;

    [StructLayout(LayoutKind.Sequential)]
    internal struct MemoryBasicInformation64
    {
        public ulong BaseAddress;
        public ulong AllocationBase;
        public uint AllocationProtect;
        public uint Alignment1;
        public ulong RegionSize;
        public uint State;
        public uint Protect;
        public uint Type;
        public uint Alignment2;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct ModuleInfo
    {
        public IntPtr BaseOfDll;
        public uint SizeOfImage;
        public IntPtr EntryPoint;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct Luid
    {
        public uint LowPart;
        public int HighPart;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct TokenPrivileges
    {
        public uint PrivilegeCount;
        public Luid Luid;
        public uint Attributes;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    internal static extern IntPtr OpenProcess(uint desiredAccess, bool inheritHandle, uint processId);

    [DllImport("kernel32.dll", SetLastError = true)]
    internal static extern bool CloseHandle(IntPtr handle);

    [DllImport("kernel32.dll", SetLastError = true)]
    internal static extern bool ReadProcessMemory(
        IntPtr process,
        IntPtr baseAddress,
        [Out] byte[] buffer,
        UIntPtr size,
        out UIntPtr bytesRead);

    [DllImport("kernel32.dll", SetLastError = true)]
    internal static extern bool WriteProcessMemory(
        IntPtr process,
        IntPtr baseAddress,
        byte[] buffer,
        UIntPtr size,
        out UIntPtr bytesWritten);

    [DllImport("kernel32.dll", SetLastError = true)]
    internal static extern IntPtr VirtualAllocEx(
        IntPtr process,
        IntPtr address,
        UIntPtr size,
        uint allocationType,
        uint protection);

    [DllImport("kernel32.dll", SetLastError = true)]
    internal static extern bool VirtualFreeEx(
        IntPtr process,
        IntPtr address,
        UIntPtr size,
        uint freeType);

    [DllImport("kernel32.dll", SetLastError = true)]
    internal static extern UIntPtr VirtualQueryEx(
        IntPtr process,
        UIntPtr address,
        out MemoryBasicInformation64 information,
        UIntPtr length);

    [DllImport("kernel32.dll", SetLastError = true)]
    internal static extern IntPtr CreateRemoteThread(
        IntPtr process,
        IntPtr threadAttributes,
        uint stackSize,
        IntPtr startAddress,
        IntPtr parameter,
        uint creationFlags,
        out uint threadId);

    [DllImport("kernel32.dll", SetLastError = true)]
    internal static extern uint WaitForSingleObject(IntPtr handle, uint milliseconds);

    [DllImport("kernel32.dll", SetLastError = true)]
    internal static extern bool GetExitCodeThread(IntPtr thread, out uint exitCode);

    [DllImport("psapi.dll", SetLastError = true)]
    internal static extern bool EnumProcessModulesEx(
        IntPtr process,
        [Out] IntPtr[] modules,
        uint size,
        out uint needed,
        uint filterFlag);

    [DllImport("psapi.dll", SetLastError = true)]
    internal static extern bool GetModuleInformation(
        IntPtr process,
        IntPtr module,
        out ModuleInfo moduleInfo,
        uint size);

    [DllImport("psapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    internal static extern uint GetModuleBaseName(
        IntPtr process,
        IntPtr module,
        [Out] StringBuilder baseName,
        uint size);

    [DllImport("psapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    internal static extern uint GetModuleFileNameEx(
        IntPtr process,
        IntPtr module,
        [Out] StringBuilder fileName,
        uint size);

    [DllImport("advapi32.dll", SetLastError = true)]
    internal static extern bool OpenProcessToken(
        IntPtr process,
        uint desiredAccess,
        out IntPtr token);

    [DllImport("advapi32.dll", SetLastError = true)]
    internal static extern bool LookupPrivilegeValue(
        string? systemName,
        string name,
        out Luid luid);

    [DllImport("advapi32.dll", SetLastError = true)]
    internal static extern bool AdjustTokenPrivileges(
        IntPtr token,
        bool disableAll,
        ref TokenPrivileges newState,
        uint bufferLength,
        IntPtr previousState,
        IntPtr returnLength);

    [DllImport("kernel32.dll")]
    internal static extern IntPtr GetCurrentProcess();

    internal static void EnableDebugPrivilege()
    {
        if (!OpenProcessToken(GetCurrentProcess(), TokenAdjustPrivileges | TokenQuery, out var token))
            return;

        try
        {
            if (!LookupPrivilegeValue(null, SeDebugName, out var luid))
                return;

            var privileges = new TokenPrivileges
            {
                PrivilegeCount = 1,
                Luid = luid,
                Attributes = SePrivilegeEnabled,
            };

            AdjustTokenPrivileges(token, false, ref privileges, 0, IntPtr.Zero, IntPtr.Zero);
        }
        finally
        {
            CloseHandle(token);
        }
    }

    internal static (IntPtr Base, uint Size, string Path)? FindMainModule(
        IntPtr process,
        string expectedNameWithoutExtension)
    {
        var modules = new IntPtr[1024];
        var byteCount = (uint)(modules.Length * IntPtr.Size);

        if (!EnumProcessModulesEx(process, modules, byteCount, out var needed, ListModulesAll))
            return null;

        var count = Math.Min(modules.Length, (int)(needed / IntPtr.Size));
        var text = new StringBuilder(1024);

        for (var i = 0; i < count; i++)
        {
            text.Clear();
            if (GetModuleBaseName(process, modules[i], text, (uint)text.Capacity) == 0)
                continue;

            var name = text.ToString();
            if (!name.StartsWith(expectedNameWithoutExtension, StringComparison.OrdinalIgnoreCase))
                continue;

            if (!GetModuleInformation(
                    process,
                    modules[i],
                    out var moduleInfo,
                    (uint)Marshal.SizeOf<ModuleInfo>()))
                continue;

            text.Clear();
            GetModuleFileNameEx(process, modules[i], text, (uint)text.Capacity);
            return (moduleInfo.BaseOfDll, moduleInfo.SizeOfImage, text.ToString());
        }

        return null;
    }

    internal static bool IsExecutable(uint protection)
    {
        if ((protection & PageNoAccess) != 0 || (protection & PageGuard) != 0)
            return false;

        return (protection & (PageExecuteRead | PageExecuteReadWrite)) != 0;
    }
}
