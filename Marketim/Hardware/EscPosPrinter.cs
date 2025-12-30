using System;
using System.Runtime.InteropServices;
using System.Text;

namespace Marketim.Hardware
{
    public static class EscPosPrinter
    {
        // Windows raw printing helper
        public static void PrintRaw(string printerName, byte[] bytes)
        {
            if (string.IsNullOrWhiteSpace(printerName))
                throw new ArgumentException("PrinterName boş.");

            if (!RawPrinterHelper.SendBytesToPrinter(printerName, bytes))
                throw new InvalidOperationException("Yazıcıya gönderilemedi.");
        }

        public static void PrintText(string printerName, string text)
        {
            var bytes = Encoding.UTF8.GetBytes(text);
            PrintRaw(printerName, bytes);
        }

        public static void Cut(string printerName)
        {
            // GS V 0
            PrintRaw(printerName, new byte[] { 0x1D, 0x56, 0x00 });
        }

        public static void OpenCashDrawer(string printerName)
        {
            // ESC p m t1 t2  (m=0)
            PrintRaw(printerName, new byte[] { 0x1B, 0x70, 0x00, 0x19, 0xFA });
        }

        private static class RawPrinterHelper
        {
            [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
            private class DOCINFOA
            {
                [MarshalAs(UnmanagedType.LPStr)] public string pDocName = "Marketim POS";
                [MarshalAs(UnmanagedType.LPStr)] public string pOutputFile = null!;
                [MarshalAs(UnmanagedType.LPStr)] public string pDataType = "RAW";
            }

            [DllImport("winspool.Drv", EntryPoint = "OpenPrinterA", SetLastError = true, CharSet = CharSet.Ansi)]
            private static extern bool OpenPrinter(string szPrinter, out IntPtr hPrinter, IntPtr pd);

            [DllImport("winspool.Drv", EntryPoint = "ClosePrinter", SetLastError = true)]
            private static extern bool ClosePrinter(IntPtr hPrinter);

            [DllImport("winspool.Drv", EntryPoint = "StartDocPrinterA", SetLastError = true, CharSet = CharSet.Ansi)]
            private static extern bool StartDocPrinter(IntPtr hPrinter, int level, [In] DOCINFOA di);

            [DllImport("winspool.Drv", EntryPoint = "EndDocPrinter", SetLastError = true)]
            private static extern bool EndDocPrinter(IntPtr hPrinter);

            [DllImport("winspool.Drv", EntryPoint = "StartPagePrinter", SetLastError = true)]
            private static extern bool StartPagePrinter(IntPtr hPrinter);

            [DllImport("winspool.Drv", EntryPoint = "EndPagePrinter", SetLastError = true)]
            private static extern bool EndPagePrinter(IntPtr hPrinter);

            [DllImport("winspool.Drv", EntryPoint = "WritePrinter", SetLastError = true)]
            private static extern bool WritePrinter(IntPtr hPrinter, IntPtr pBytes, int dwCount, out int dwWritten);

            public static bool SendBytesToPrinter(string printerName, byte[] bytes)
            {
                IntPtr hPrinter = IntPtr.Zero;
                try
                {
                    if (!OpenPrinter(printerName, out hPrinter, IntPtr.Zero))
                        return false;

                    var di = new DOCINFOA();
                    if (!StartDocPrinter(hPrinter, 1, di)) return false;
                    if (!StartPagePrinter(hPrinter)) return false;

                    IntPtr unmanagedBytes = Marshal.AllocCoTaskMem(bytes.Length);
                    Marshal.Copy(bytes, 0, unmanagedBytes, bytes.Length);

                    bool ok = WritePrinter(hPrinter, unmanagedBytes, bytes.Length, out _);

                    Marshal.FreeCoTaskMem(unmanagedBytes);

                    EndPagePrinter(hPrinter);
                    EndDocPrinter(hPrinter);

                    return ok;
                }
                finally
                {
                    if (hPrinter != IntPtr.Zero) ClosePrinter(hPrinter);
                }
            }
        }
    }
}
