using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace XboxLEDControl;

/// <summary>
/// Experimental user-mode GIP LED sender based on the public reverse-engineering
/// notes for \\.\XboxGIP. This is not an official Microsoft API.
/// </summary>
internal static class GipLed
{
    private const uint IoctlAddReenumerateCallerContext = 0x40001CD0;
    private const uint GenericRead = 0x80000000;
    private const uint GenericWrite = 0x40000000;
    private const uint ShareRead = 0x1;
    private const uint ShareWrite = 0x2;
    private const uint OpenExisting = 3;
    private const uint FileAttributeNormal = 0x80;
    private const uint FileFlagOverlapped = 0x40000000;
    private const uint WaitObject0 = 0;
    private const uint ErrorIoPending = 997;
    private const int HeaderSize = 20;

    /// <summary>
    /// Devuelve los identificadores de los mandos que anuncia el controlador GIP,
    /// ordenados para que su numeración en la interfaz sea estable.
    /// </summary>
    public static IReadOnlyList<ulong> Enumerate()
    {
        using SafeFileHandle handle = OpenAndRegister();
        var ids = new List<ulong>();
        byte[] buffer = new byte[4096];

        // Los anuncios son asíncronos: se lee hasta que dejan de llegar.
        for (int attempt = 0; attempt < 6; attempt++)
        {
            int count = ReadOverlapped(handle, buffer, ids.Count == 0 ? 2000 : 900);
            if (count >= HeaderSize)
            {
                ParseAnnouncements(buffer, count, ids);
                continue;
            }
            if (ids.Count > 0 || attempt >= 2) break; // silencio: ya no llegan más
        }

        ids.Sort();
        return ids;
    }

    /// <summary>Envía la orden de LED al mando con el identificador indicado.</summary>
    public static string Set(bool enabled, ulong deviceId)
    {
        using SafeFileHandle handle = OpenAndRegister();
        var seen = new List<ulong>();
        byte[] buffer = new byte[4096];

        // Espera al anuncio del mando elegido (no al primero que aparezca).
        for (int attempt = 0; attempt < 4 && !seen.Contains(deviceId); attempt++)
        {
            int count = ReadOverlapped(handle, buffer, 2500);
            if (count >= HeaderSize) ParseAnnouncements(buffer, count, seen);
        }

        if (!seen.Contains(deviceId))
            throw new TimeoutException(
                "El mando seleccionado no respondió. Puede que se haya apagado o desconectado; pulsa «Buscar mandos» y vuelve a intentarlo.");

        byte[] packet = new byte[23];
        BitConverter.GetBytes(deviceId).CopyTo(packet, 0);
        packet[8] = 0x0A;                 // GIP LED command
        packet[9] = 0x20;                 // internal client flag
        packet[10] = 1;                   // sequence
        packet[11] = 0;
        BitConverter.GetBytes((uint)3).CopyTo(packet, 12);
        BitConverter.GetBytes((uint)0).CopyTo(packet, 16);
        packet[20] = 0x00;                // guide-button LED sub-command
        packet[21] = enabled ? (byte)0x01 : (byte)0x00; // on / off
        packet[22] = enabled ? (byte)47 : (byte)0;

        int written = WriteOverlapped(handle, packet, 3000);
        if (written != packet.Length)
            throw new InvalidOperationException($"El controlador aceptó {written} de {packet.Length} bytes.");

        return enabled
            ? "Orden de encendido enviada. Comprueba si el botón Xbox se ilumina."
            : "Orden de apagado enviada. Comprueba si el botón Xbox se ha apagado.";
    }

    private static SafeFileHandle OpenAndRegister()
    {
        SafeFileHandle handle = CreateFile(
            @"\\.\XboxGIP", GenericRead | GenericWrite, ShareRead | ShareWrite,
            IntPtr.Zero, OpenExisting, FileAttributeNormal | FileFlagOverlapped, IntPtr.Zero);

        if (handle.IsInvalid)
        {
            int error = Marshal.GetLastWin32Error();
            handle.Dispose();
            throw new Win32Exception(error,
                "No se pudo abrir \\\\.\\XboxGIP. Comprueba que el controlador Xbox de Windows esté instalado.");
        }

        try
        {
            // Registra este proceso como oyente de los anuncios de dispositivos GIP.
            DeviceIoControlOverlapped(handle, IoctlAddReenumerateCallerContext, 3000);
            return handle;
        }
        catch
        {
            handle.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Una lectura puede traer varios mensajes. La cabecera de un anuncio empieza por
    /// el deviceId (8 bytes) y el commandId está en el desplazamiento 8.
    /// </summary>
    private static void ParseAnnouncements(byte[] buffer, int count, List<ulong> ids)
    {
        int offset = 0;
        while (offset + HeaderSize <= count)
        {
            ulong id = BitConverter.ToUInt64(buffer, offset);
            byte command = buffer[offset + 8];
            uint payloadLength = BitConverter.ToUInt32(buffer, offset + 12);
            if ((command == 0x01 || command == 0x02) && id != 0 && !ids.Contains(id))
                ids.Add(id);

            long packetLength = HeaderSize + (long)payloadLength;
            if (offset + packetLength > count) break;
            offset += (int)packetLength;
        }
    }

    private static void DeviceIoControlOverlapped(SafeFileHandle handle, uint code, int timeoutMs)
    {
        using var evt = new EventWaitHandle(false, EventResetMode.ManualReset);
        var ov = new NativeOverlappedData { hEvent = evt.SafeWaitHandle.DangerousGetHandle() };
        IntPtr pOv = Marshal.AllocHGlobal(Marshal.SizeOf<NativeOverlappedData>());
        try
        {
            Marshal.StructureToPtr(ov, pOv, false);
            bool ok = DeviceIoControl(handle, code, IntPtr.Zero, 0, IntPtr.Zero, 0, out _, pOv);
            if (!ok)
            {
                int error = Marshal.GetLastWin32Error();
                if (error != ErrorIoPending) throw new Win32Exception(error,
                    "El controlador GIP rechazó el registro de anuncios.");
                if (!evt.WaitOne(timeoutMs))
                {
                    CancelIoEx(handle, pOv);
                    throw new TimeoutException("Tiempo agotado al registrar los anuncios GIP.");
                }
                if (!GetOverlappedResult(handle, pOv, out _, false))
                    throw new Win32Exception(Marshal.GetLastWin32Error());
            }
        }
        finally { Marshal.FreeHGlobal(pOv); }
    }

    private static int ReadOverlapped(SafeFileHandle handle, byte[] buffer, int timeoutMs)
    {
        using var evt = new EventWaitHandle(false, EventResetMode.ManualReset);
        var ov = new NativeOverlappedData { hEvent = evt.SafeWaitHandle.DangerousGetHandle() };
        IntPtr pOv = Marshal.AllocHGlobal(Marshal.SizeOf<NativeOverlappedData>());
        try
        {
            Marshal.StructureToPtr(ov, pOv, false);
            bool ok = ReadFile(handle, buffer, buffer.Length, out uint read, pOv);
            if (!ok)
            {
                int error = Marshal.GetLastWin32Error();
                if (error != ErrorIoPending) throw new Win32Exception(error);
                if (evt.WaitOne(timeoutMs))
                {
                    if (!GetOverlappedResult(handle, pOv, out read, false))
                        throw new Win32Exception(Marshal.GetLastWin32Error());
                }
                else
                {
                    CancelIoEx(handle, pOv);
                    return 0;
                }
            }
            return checked((int)read);
        }
        finally { Marshal.FreeHGlobal(pOv); }
    }

    private static int WriteOverlapped(SafeFileHandle handle, byte[] buffer, int timeoutMs)
    {
        using var evt = new EventWaitHandle(false, EventResetMode.ManualReset);
        var ov = new NativeOverlappedData { hEvent = evt.SafeWaitHandle.DangerousGetHandle() };
        IntPtr pOv = Marshal.AllocHGlobal(Marshal.SizeOf<NativeOverlappedData>());
        try
        {
            Marshal.StructureToPtr(ov, pOv, false);
            bool ok = WriteFile(handle, buffer, buffer.Length, out uint written, pOv);
            if (!ok)
            {
                int error = Marshal.GetLastWin32Error();
                if (error != ErrorIoPending) throw new Win32Exception(error);
                if (!evt.WaitOne(timeoutMs))
                {
                    CancelIoEx(handle, pOv);
                    throw new TimeoutException("Tiempo agotado al enviar el comando GIP.");
                }
                if (!GetOverlappedResult(handle, pOv, out written, false))
                    throw new Win32Exception(Marshal.GetLastWin32Error());
            }
            return checked((int)written);
        }
        finally { Marshal.FreeHGlobal(pOv); }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeOverlappedData
    {
        public IntPtr Internal;
        public IntPtr InternalHigh;
        public uint Offset;
        public uint OffsetHigh;
        public IntPtr hEvent;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFile(string name, uint access, uint share,
        IntPtr security, uint creation, uint flags, IntPtr template);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool DeviceIoControl(SafeFileHandle device, uint code,
        IntPtr inBuffer, uint inSize, IntPtr outBuffer, uint outSize,
        out uint bytesReturned, IntPtr overlapped);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool ReadFile(SafeFileHandle file, byte[] buffer, int count,
        out uint read, IntPtr overlapped);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool WriteFile(SafeFileHandle file, byte[] buffer, int count,
        out uint written, IntPtr overlapped);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetOverlappedResult(SafeFileHandle file, IntPtr overlapped,
        out uint transferred, bool wait);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CancelIoEx(SafeFileHandle file, IntPtr overlapped);
}
