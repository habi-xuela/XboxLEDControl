using System;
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

    public static string Set(bool enabled)
    {
        using SafeFileHandle handle = CreateFile(
            @"\\.\XboxGIP", GenericRead | GenericWrite, ShareRead | ShareWrite,
            IntPtr.Zero, OpenExisting, FileAttributeNormal | FileFlagOverlapped, IntPtr.Zero);

        if (handle.IsInvalid)
            throw new Win32Exception(Marshal.GetLastWin32Error(),
                "No se pudo abrir \\\\.\\XboxGIP. Comprueba que el controlador Xbox de Windows esté instalado.");

        // Register this process as a listener for GIP device announcements.
        DeviceIoControlOverlapped(handle, IoctlAddReenumerateCallerContext, 3000);

        ulong? deviceId = null;
        byte[] buffer = new byte[4096];

        // Announcements are asynchronous; wait briefly for a connected controller.
        for (int attempt = 0; attempt < 4 && deviceId is null; attempt++)
        {
            int count = ReadOverlapped(handle, buffer, 2500);
            if (count < HeaderSize) continue;

            // A read may contain one or more framed messages. The announce header
            // begins with deviceId (8 bytes), then commandId at offset 8.
            int offset = 0;
            while (offset + HeaderSize <= count)
            {
                ulong id = BitConverter.ToUInt64(buffer, offset);
                byte command = buffer[offset + 8];
                uint payloadLength = BitConverter.ToUInt32(buffer, offset + 12);
                if ((command == 0x01 || command == 0x02) && id != 0)
                {
                    deviceId = id;
                    break;
                }

                int packetLength = HeaderSize + checked((int)payloadLength);
                if (packetLength < HeaderSize || offset + packetLength > count) break;
                offset += packetLength;
            }
        }

        if (deviceId is null)
            throw new TimeoutException(
                "No llegó ningún anuncio de mando a Xbox GIP. Puede que el adaptador inalámbrico no publique el mando en esta interfaz, o que el mando esté apagado/no sincronizado.");

        byte[] packet = new byte[23];
        BitConverter.GetBytes(deviceId.Value).CopyTo(packet, 0);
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
