using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;

namespace FH6CarUnlockAll.Core;

/// <summary>
/// Resolves FH6's in-memory CDatabase and executes SQL through the game's own
/// ExecuteQuery virtual function. This code is derived from the GPL-3.0
/// FH6-AllInOne-Trainer project and its Autoshow Unlocker lineage.
/// </summary>
internal sealed class SqlExecutor
{
    private static readonly string[] DatabaseSignatures =
    [
        "48 8B 0D ? ? ? ? 48 8B 01 4C 8D 45 ? 48 8D 55 ? FF 50 48 90 48 8B 4D ? 48 85 C9",
        "0F 84 ? ? ? ? 48 8B 35 ? ? ? ? 48 85 F6 74",
        "0F 85 ? ? ? ? 48 8B 35 ? ? ? ? 48 85 F6 74",
        "48 8B 35 ? ? ? ? 48 85 F6 74",
        "48 8B 35 ? ? ? ? 48 85 F6 0F 84",
        "48 8B 35 ? ? ? ? 48 85 F6 0F 85",
    ];

    private readonly GameMemory _memory;
    private DatabaseCandidate _candidate;

    public SqlExecutor(GameMemory memory)
    {
        _memory = memory;
    }

    public void Resolve()
    {
        if (_candidate.Valid)
            return;

        var module = _memory.ReadBytes(_memory.MainBase, _memory.MainSize);
        if (module.Length == 0)
            throw new InvalidOperationException("Impossible de lire le module principal de FH6.");

        foreach (var signature in DatabaseSignatures)
        {
            var parsed = Pattern.Parse(signature);
            foreach (var offset in Pattern.FindAll(module, parsed, 32))
            {
                var candidate = TryBuildCandidate(module, _memory.MainBase, offset);
                if (!candidate.Valid)
                    continue;

                _candidate = candidate;
                return;
            }
        }

        throw new InvalidOperationException(
            "La signature de la base CDatabase est introuvable. La version de FH6 a peut-être changé.");
    }

    public void Execute(string sql)
    {
        Resolve();
        ExecuteOnCandidate(sql);
    }

    private DatabaseCandidate TryBuildCandidate(byte[] module, ulong moduleBase, int matchOffset)
    {
        for (var i = 0; i < 24 && matchOffset + i + 7 < module.Length; i++)
        {
            if (module[matchOffset + i] != 0x48 ||
                module[matchOffset + i + 1] != 0x8B ||
                (module[matchOffset + i + 2] != 0x35 &&
                 module[matchOffset + i + 2] != 0x0D))
                continue;

            var displacement = BitConverter.ToInt32(module, matchOffset + i + 3);
            var nextInstruction = (long)moduleBase + matchOffset + i + 7;
            var pointerAddress = (ulong)(nextInstruction + displacement);

            var databaseObject = _memory.ReadUInt64(pointerAddress);
            if (databaseObject == 0)
                continue;

            var vtable = _memory.ReadUInt64(databaseObject);
            if (vtable == 0)
                continue;

            var queryFunction = _memory.ReadUInt64(vtable + 72);
            if (queryFunction == 0 || !_memory.IsExecutableAddress(queryFunction))
                continue;

            return new DatabaseCandidate(
                true,
                moduleBase + (ulong)matchOffset,
                pointerAddress,
                databaseObject,
                queryFunction);
        }

        return default;
    }

    private void ExecuteOnCandidate(string sql)
    {
        var sqlBytes = Encoding.ASCII.GetBytes(sql + "\0");
        var handle = _memory.Handle;

        var sqlMemory = Native.VirtualAllocEx(
            handle,
            IntPtr.Zero,
            (UIntPtr)(ulong)Math.Max(4096, sqlBytes.Length),
            Native.MemCommit | Native.MemReserve,
            Native.PageReadWrite);

        var resultMemory = Native.VirtualAllocEx(
            handle,
            IntPtr.Zero,
            (UIntPtr)8u,
            Native.MemCommit | Native.MemReserve,
            Native.PageReadWrite);

        var codeMemory = Native.VirtualAllocEx(
            handle,
            IntPtr.Zero,
            (UIntPtr)4096u,
            Native.MemCommit | Native.MemReserve,
            Native.PageExecuteReadWrite);

        if (sqlMemory == IntPtr.Zero || resultMemory == IntPtr.Zero || codeMemory == IntPtr.Zero)
        {
            FreeIfAllocated(handle, sqlMemory);
            FreeIfAllocated(handle, resultMemory);
            FreeIfAllocated(handle, codeMemory);

            throw new Win32Exception(
                Marshal.GetLastWin32Error(),
                "VirtualAllocEx a échoué pendant l'exécution SQL.");
        }

        var thread = IntPtr.Zero;
        var safeToFreeRemoteMemory = true;

        try
        {
            _memory.WriteBytes((ulong)sqlMemory.ToInt64(), sqlBytes);
            _memory.WriteBytes((ulong)resultMemory.ToInt64(), new byte[8]);

            var shellcode = BuildQueryShellcode(
                (ulong)resultMemory.ToInt64(),
                (ulong)sqlMemory.ToInt64(),
                _candidate.QueryFunction);

            _memory.WriteBytes((ulong)codeMemory.ToInt64(), shellcode);

            thread = Native.CreateRemoteThread(
                handle,
                IntPtr.Zero,
                0,
                codeMemory,
                new IntPtr((long)_candidate.DatabaseObject),
                0,
                out _);

            if (thread == IntPtr.Zero)
            {
                throw new Win32Exception(
                    Marshal.GetLastWin32Error(),
                    "CreateRemoteThread a échoué.");
            }

            var waitResult = Native.WaitForSingleObject(thread, 30_000);
            if (waitResult != Native.WaitObject0)
            {
                // The remote thread may still reference all three allocations.
                // Leaking them until FH6 exits is safer than freeing live memory.
                safeToFreeRemoteMemory = false;

                if (waitResult == Native.WaitTimeout)
                {
                    throw new TimeoutException(
                        "La requête SQL a dépassé 30 secondes. Redémarre FH6 avant de réessayer.");
                }

                if (waitResult == Native.WaitFailed)
                {
                    throw new Win32Exception(
                        Marshal.GetLastWin32Error(),
                        "WaitForSingleObject a échoué. Redémarre FH6 avant de réessayer.");
                }

                throw new InvalidOperationException(
                    $"Attente du thread SQL interrompue (0x{waitResult:X}). Redémarre FH6.");
            }

            if (!Native.GetExitCodeThread(thread, out _))
            {
                throw new Win32Exception(
                    Marshal.GetLastWin32Error(),
                    "GetExitCodeThread a échoué.");
            }
        }
        finally
        {
            if (thread != IntPtr.Zero)
                Native.CloseHandle(thread);

            if (safeToFreeRemoteMemory)
            {
                FreeIfAllocated(handle, codeMemory);
                FreeIfAllocated(handle, sqlMemory);
                FreeIfAllocated(handle, resultMemory);
            }
        }
    }

    private static void FreeIfAllocated(IntPtr process, IntPtr address)
    {
        if (address != IntPtr.Zero)
            Native.VirtualFreeEx(process, address, UIntPtr.Zero, Native.MemRelease);
    }

    private static byte[] BuildQueryShellcode(
        ulong resultPointer,
        ulong sqlPointer,
        ulong functionPointer)
    {
        byte[] code =
        [
            0x48, 0xBA, 0, 0, 0, 0, 0, 0, 0, 0,
            0x49, 0xB8, 0, 0, 0, 0, 0, 0, 0, 0,
            0xFF, 0x25, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0,
        ];

        Buffer.BlockCopy(BitConverter.GetBytes(resultPointer), 0, code, 2, 8);
        Buffer.BlockCopy(BitConverter.GetBytes(sqlPointer), 0, code, 12, 8);
        Buffer.BlockCopy(BitConverter.GetBytes(functionPointer), 0, code, code.Length - 8, 8);
        return code;
    }

    private readonly record struct DatabaseCandidate(
        bool Valid,
        ulong MatchAddress,
        ulong PointerAddress,
        ulong DatabaseObject,
        ulong QueryFunction);
}
