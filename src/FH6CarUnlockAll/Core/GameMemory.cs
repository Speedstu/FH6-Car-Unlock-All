using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace FH6CarUnlockAll.Core;

internal sealed class GameMemory : IDisposable
{
    public const string ProcessName = "ForzaHorizon6";

    private IntPtr _handle;
    private Process? _process;

    public bool IsAttached =>
        _handle != IntPtr.Zero &&
        _process is not null &&
        !_process.HasExited;

    public int ProcessId => IsAttached ? _process!.Id : 0;
    public ulong MainBase { get; private set; }
    public int MainSize { get; private set; }
    public string MainModulePath { get; private set; } = string.Empty;
    public IntPtr Handle => _handle;

    public void Attach()
    {
        Dispose();

        var process = Process.GetProcessesByName(ProcessName).FirstOrDefault()
            ?? throw new InvalidOperationException(
                "ForzaHorizon6.exe n'est pas détecté. Lance le jeu et charge complètement le monde.");

        Native.EnableDebugPrivilege();

        var handle = Native.OpenProcess(Native.ProcessRequiredAccess, false, (uint)process.Id);
        if (handle == IntPtr.Zero)
        {
            process.Dispose();
            throw new Win32Exception(
                Marshal.GetLastWin32Error(),
                "OpenProcess a échoué. Lance l'outil en administrateur.");
        }

        var module = Native.FindMainModule(handle, ProcessName);
        if (module is null)
        {
            Native.CloseHandle(handle);
            process.Dispose();
            throw new InvalidOperationException(
                "Le module principal de FH6 est introuvable. Vérifie que le jeu est complètement chargé.");
        }

        _handle = handle;
        _process = process;
        MainBase = (ulong)module.Value.Base.ToInt64();
        MainSize = checked((int)module.Value.Size);
        MainModulePath = module.Value.Path;
    }

    public byte[] ReadBytes(ulong address, int length)
    {
        if (!IsAttached)
            throw new InvalidOperationException("L'outil n'est pas attaché à FH6.");

        if (length <= 0)
            return [];

        var buffer = new byte[length];
        if (!Native.ReadProcessMemory(
                _handle,
                new IntPtr((long)address),
                buffer,
                (UIntPtr)(ulong)length,
                out var bytesRead))
            return [];

        var count = checked((int)(ulong)bytesRead);
        if (count <= 0)
            return [];

        if (count == length)
            return buffer;

        Array.Resize(ref buffer, count);
        return buffer;
    }

    public ulong ReadUInt64(ulong address)
    {
        var bytes = ReadBytes(address, sizeof(ulong));
        return bytes.Length == sizeof(ulong) ? BitConverter.ToUInt64(bytes, 0) : 0;
    }

    public void WriteBytes(ulong address, byte[] data)
    {
        if (!IsAttached)
            throw new InvalidOperationException("L'outil n'est pas attaché à FH6.");

        if (data.Length == 0)
            return;

        if (!Native.WriteProcessMemory(
                _handle,
                new IntPtr((long)address),
                data,
                (UIntPtr)(ulong)data.Length,
                out var bytesWritten) ||
            (ulong)bytesWritten != (ulong)data.Length)
        {
            throw new Win32Exception(
                Marshal.GetLastWin32Error(),
                $"WriteProcessMemory a échoué à l'adresse 0x{address:X}.");
        }
    }

    public bool IsExecutableAddress(ulong address)
    {
        if (Native.VirtualQueryEx(
                _handle,
                (UIntPtr)address,
                out var information,
                (UIntPtr)(ulong)Marshal.SizeOf<Native.MemoryBasicInformation64>()) == UIntPtr.Zero)
            return false;

        return Native.IsExecutable(information.Protect);
    }

    public void Dispose()
    {
        if (_handle != IntPtr.Zero)
        {
            Native.CloseHandle(_handle);
            _handle = IntPtr.Zero;
        }

        _process?.Dispose();
        _process = null;
        MainBase = 0;
        MainSize = 0;
        MainModulePath = string.Empty;
    }
}
