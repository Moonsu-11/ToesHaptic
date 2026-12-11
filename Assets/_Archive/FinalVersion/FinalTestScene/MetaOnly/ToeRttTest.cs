//using System;
//using System.Collections.Concurrent;
//using System.Diagnostics;
//using System.Globalization;
//using System.IO;
//using System.ComponentModel;
//using System.Runtime.InteropServices;
//using Microsoft.Win32.SafeHandles;
//using System.Threading;
//using UnityEngine;

//public class ToeRttTest : MonoBehaviour
//{
//    public string portName = "COM18";
//    public enum Connection { USB, HC05 }
//    public Connection connection;
//    private const int Trials = 10;
//    private const int TimeoutMs = 2000;
//    private readonly ConcurrentQueue<string> messages = new ConcurrentQueue<string>();
//    private readonly ManualResetEvent cancel = new ManualResetEvent(false);
//    private Thread worker;
//    private string status = "Ready";

//    void OnGUI()
//    {
//        bool running = worker != null && worker.IsAlive;
//        if (GUI.Button(new Rect(16, 16, 210, 38), running ? "Measuring..." : "Start 10 RTT trials") && !running)
//        {
//            if (Application.platform != RuntimePlatform.WindowsEditor &&
//                Application.platform != RuntimePlatform.WindowsPlayer)
//            {
//                status = "Run this test in the Windows Unity Editor or Windows standalone player.";
//                return;
//            }
//            cancel.Reset();
//            string port = portName.Trim();
//            string label = connection.ToString();
//            string folder = Application.persistentDataPath;
//            worker = new Thread(() => Measure(port, label, folder)) { IsBackground = true };
//            worker.Start();
//        }
//        GUI.Label(new Rect(16, 60, 650, 60), status);
//    }

//    void Update()
//    {
//        while (messages.TryDequeue(out string message))
//        {
//            status = message;
//            UnityEngine.Debug.Log(message);
//        }
//    }

//    void OnDisable()
//    {
//        cancel.Set();
//    }

//    static byte[] MakePacket(int trial)
//    {
//        // Header, trial ID, 80 test bytes (10 channels x 8 samples), XOR checksum.
//        byte[] packet = new byte[83];
//        packet[0] = 0xA5;
//        packet[1] = (byte)trial;
//        byte checksum = packet[1];
//        for (int i = 2; i < 82; i++)
//        {
//            packet[i] = (byte)(i - 2);
//            checksum ^= packet[i];
//        }
//        packet[82] = checksum;
//        return packet;
//    }

//    // All I/O and timestamps live on this thread, independent of Unity's frame rate.
//    void Measure(string portNameValue, string label, string folder)
//    {
//        try
//        {
//            using (var port = new WindowsPort(portNameValue))
//            {
//                if (cancel.WaitOne(2500)) return; // allow UNO reset after opening USB
//                port.DiscardInBuffer();
//                string path = Path.Combine(folder, $"ToeRTT_{label}_{DateTime.Now:yyyyMMdd_HHmmss_fff}.csv");
//                using (var csv = new StreamWriter(path))
//                {
//                    csv.AutoFlush = true;
//                    csv.WriteLine("connection,trial,status,rtt_ms");
//                    int successes = 0;
//                    double total = 0;
//                    for (int trial = 1; trial <= Trials; trial++)
//                    {
//                        if (cancel.WaitOne(0)) return;
//                        byte[] request = MakePacket(trial);
//                        long start = Stopwatch.GetTimestamp();
//                        port.Write(request);
//                        double? rtt = WaitForAck(port, trial, start);
//                        if (cancel.WaitOne(0)) return;
//                        string value = "";
//                        if (rtt.HasValue)
//                        {
//                            total += rtt.Value;
//                            successes++;
//                            value = rtt.Value.ToString("F3", CultureInfo.InvariantCulture);
//                        }
//                        string result = rtt.HasValue ? "OK" : "TIMEOUT";
//                        csv.WriteLine($"{label},{trial},{result},{value}");
//                        messages.Enqueue($"{label} {trial}/{Trials}  {result} {value} ms");
//                        if (trial < Trials && cancel.WaitOne(1000)) return;
//                    }
//                    string mean = successes == 0 ? "N/A" :
//                        (total / successes).ToString("F3", CultureInfo.InvariantCulture);
//                    csv.WriteLine($"{label},mean,success_{successes}_of_{Trials},{mean}");
//                    messages.Enqueue($"{label}  Mean = {mean} ms  ({successes}/{Trials} OK)\n{path}");
//                }
//            }
//        }
//        catch (Exception ex)
//        {
//            messages.Enqueue($"Measurement stopped ({portNameValue}): {ex.Message}");
//        }
//    }

//    double? WaitForAck(WindowsPort port, int trial, long start)
//    {
//        while (!cancel.WaitOne(0))
//        {
//            double elapsed = (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
//            if (elapsed >= TimeoutMs) break;
//            try
//            {
//                int reply = port.ReadByte();
//                long end = Stopwatch.GetTimestamp();
//                double ms = (end - start) * 1000.0 / Stopwatch.Frequency;
//                if (reply == (0xE0 | trial) && ms <= TimeoutMs) return ms;
//            }
//            catch (TimeoutException) { /* Recheck cancellation and the overall deadline. */ }
//        }
//        return null;
//    }
//}

//// Win32 serial transport for USB and Bluetooth SPP virtual COM ports.
//internal sealed class WindowsPort : IDisposable
//{
//    [StructLayout(LayoutKind.Sequential)]
//    private struct Dcb
//    {
//        public uint length, baud, flags;
//        public ushort reserved, xonLimit, xoffLimit;
//        public byte bits, parity, stop, xon, xoff, error, eof, evt;
//        public ushort reserved1;
//    }
//    [StructLayout(LayoutKind.Sequential)]
//    private struct Timeouts
//    {
//        public uint interval, readMultiplier, readConstant, writeMultiplier, writeConstant;
//    }

//    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
//    private static extern SafeFileHandle CreateFileW(string path, uint access, uint share,
//        IntPtr security, uint creation, uint flags, IntPtr template);
//    [DllImport("kernel32.dll", SetLastError = true)]
//    private static extern bool GetCommState(SafeFileHandle h, ref Dcb dcb);
//    [DllImport("kernel32.dll", SetLastError = true)]
//    private static extern bool SetCommState(SafeFileHandle h, ref Dcb dcb);
//    [DllImport("kernel32.dll", SetLastError = true)]
//    private static extern bool SetCommTimeouts(SafeFileHandle h, ref Timeouts t);
//    [DllImport("kernel32.dll", SetLastError = true)]
//    private static extern bool PurgeComm(SafeFileHandle h, uint flags);
//    [DllImport("kernel32.dll", SetLastError = true)]
//    private static extern bool WriteFile(SafeFileHandle h, byte[] data, int size, out int count, IntPtr overlapped);
//    [DllImport("kernel32.dll", SetLastError = true)]
//    private static extern bool ReadFile(SafeFileHandle h, [Out] byte[] data, int size, out int count, IntPtr overlapped);

//    private readonly SafeFileHandle handle;
//    private readonly byte[] reply = new byte[1];

//    private static void Check(bool ok)
//    {
//        if (!ok) throw new Win32Exception(Marshal.GetLastWin32Error());
//    }

//    public WindowsPort(string name)
//    {
//        handle = CreateFileW(@"\\.\" + name, 0xC0000000, 0, IntPtr.Zero, 3, 0, IntPtr.Zero);
//        try
//        {
//            Check(!handle.IsInvalid);
//            var dcb = new Dcb { length = (uint)Marshal.SizeOf(typeof(Dcb)) };
//            Check(GetCommState(handle, ref dcb));
//            dcb.baud = 9600;
//            dcb.bits = 8;
//            dcb.parity = 0;
//            dcb.stop = 0;
//            dcb.flags = 0x11; // binary mode and DTR enabled
//            if (dcb.xon == dcb.xoff) { dcb.xon = 17; dcb.xoff = 19; }
//            Check(SetCommState(handle, ref dcb));
//            var t = new Timeouts { readConstant = 50, writeConstant = 2000 };
//            Check(SetCommTimeouts(handle, ref t));
//        }
//        catch { handle.Dispose(); throw; }
//    }
//    public void DiscardInBuffer() { Check(PurgeComm(handle, 8)); }
//    public void Write(byte[] data)
//    {
//        Check(WriteFile(handle, data, data.Length, out int count, IntPtr.Zero));
//        if (count != data.Length) throw new IOException("Incomplete COM write.");
//    }
//    public int ReadByte()
//    {
//        Check(ReadFile(handle, reply, 1, out int count, IntPtr.Zero));
//        return count == 1 ? reply[0] : -1;
//    }
//    public void Dispose() { handle.Dispose(); }
//}

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Win32.SafeHandles;
using UnityEngine;

public class ToeRttTest : MonoBehaviour
{
    [Header("Serial Port")]
    public string portName = "COM18";

    public enum Connection
    {
        USB,
        HC05
    }

    public Connection connection = Connection.USB;

    private const int Trials = 10;
    private const int TimeoutMs = 5000;
    private const int AckOk = 0xAC;
    private const int AckError = 0xAD;

    private readonly ConcurrentQueue<string> messages =
        new ConcurrentQueue<string>();

    private readonly ManualResetEvent cancel =
        new ManualResetEvent(false);

    private Thread worker;
    private string status = "Ready";

    private void OnGUI()
    {
        bool running = worker != null && worker.IsAlive;

        if (GUI.Button(
                new Rect(16, 16, 260, 40),
                running ? "Measuring..." : "Start 10 RTT trials")
            && !running)
        {
            StartMeasurement();
        }

        GUI.Label(new Rect(16, 66, 1200, 180), status);
    }

    private void Update()
    {
        while (messages.TryDequeue(out string message))
        {
            status = message;
            UnityEngine.Debug.Log(message);
        }
    }

    private void OnDisable()
    {
        cancel.Set();
    }

    private void StartMeasurement()
    {
        if (Application.platform != RuntimePlatform.WindowsEditor &&
            Application.platform != RuntimePlatform.WindowsPlayer)
        {
            status = "Windows Unity Editor / Windows Player only.";
            return;
        }

        if (string.IsNullOrWhiteSpace(portName))
        {
            status = "Set the COM port first.";
            return;
        }

        cancel.Reset();

        string selectedPort = portName.Trim();
        string label = connection.ToString();
        string folder = Application.persistentDataPath;

        status = "Opening port...";

        worker = new Thread(
            () => Measure(selectedPort, label, folder))
        {
            IsBackground = true
        };

        worker.Start();
    }

    private static byte[] MakePacket()
    {
        int[][] levels =
        {
            new int[] {180,146,119,96,78,64,52,42},
            new int[] {190,154,125,102,83,67,54,44},
            new int[] {200,162,132,107,87,71,57,47},
            new int[] {210,170,138,112,91,74,60,49},
            new int[] {255,207,168,136,111,90,73,59},
            new int[] {255,207,168,136,111,90,73,59},
            new int[] {210,170,138,112,91,74,60,49},
            new int[] {200,162,132,107,87,71,57,47},
            new int[] {190,154,125,102,83,67,54,44},
            new int[] {180,146,119,96,78,64,52,42}
        };

        // BatchedBluetoothHapticManager와 동일한 문자열 형식:
        // 25|a:값,값,...;b:값,값,...;...;j:값,값,...;\n
        var sb = new StringBuilder(512);
        sb.Append("25|");

        for (int channel = 0; channel < levels.Length; channel++)
        {
            sb.Append((char)('a' + channel));
            sb.Append(':');

            for (int step = 0; step < levels[channel].Length; step++)
            {
                if (step > 0)
                    sb.Append(',');

                sb.Append(
                    levels[channel][step].ToString(
                        CultureInfo.InvariantCulture));
            }

            sb.Append(';');
        }

        sb.Append('\n');

        return Encoding.ASCII.GetBytes(sb.ToString());
    }

    private void Measure(
        string selectedPort,
        string label,
        string folder)
    {
        try
        {
            byte[] request = MakePacket();
            var results = new List<double>();

            Directory.CreateDirectory(folder);

            string path = Path.Combine(
                folder,
                $"ToeRTT_ActualBatch_{label}_" +
                $"{DateTime.Now:yyyyMMdd_HHmmss_fff}.csv");

            using (var port = new WindowsPort(selectedPort))
            {
                // USB 포트 개방 시 발생하는 UNO 리셋 대기
                if (cancel.WaitOne(2500))
                    return;

                port.DiscardInBuffer();

                messages.Enqueue(
                    $"Connection: {label}, Port: {selectedPort}\n" +
                    $"9600 baud / Request: {request.Length} bytes\n" +
                    Encoding.ASCII.GetString(request).TrimEnd());

                using (var csv = new StreamWriter(path))
                {
                    csv.AutoFlush = true;

                    csv.WriteLine(
                        "connection,baud,request_bytes,trial,status,rtt_ms");

                    for (int trial = 1; trial <= Trials; trial++)
                    {
                        if (cancel.WaitOne(0))
                            break;

                        port.DiscardInBuffer();

                        // 전송 직전부터 ACK 수신까지 측정
                        long start = Stopwatch.GetTimestamp();

                        port.Write(request);

                        string resultStatus;
                        double? rtt = WaitForAck(
                            port,
                            start,
                            out resultStatus);

                        string value = rtt.HasValue
                            ? Format(rtt.Value)
                            : "";

                        csv.WriteLine(
                            $"{label},9600,{request.Length}," +
                            $"{trial},{resultStatus},{value}");

                        messages.Enqueue(
                            $"{label} {trial}/{Trials}: " +
                            $"{resultStatus} {value} ms");

                        if (!rtt.HasValue)
                        {
                            // 지연된 ACK가 다음 시행에 섞이지 않도록 중단
                            messages.Enqueue(
                                $"Test stopped: {resultStatus}");
                            break;
                        }

                        results.Add(rtt.Value);

                        if (trial < Trials && cancel.WaitOne(1000))
                            break;
                    }

                    WriteSummary(csv, results, label, path);
                }
            }
        }
        catch (Exception ex)
        {
            messages.Enqueue(
                $"Measurement stopped ({selectedPort}): {ex.Message}");
        }
    }

    private double? WaitForAck(
        WindowsPort port,
        long start,
        out string resultStatus)
    {
        while (!cancel.WaitOne(0))
        {
            if (ElapsedMs(start) >= TimeoutMs)
            {
                resultStatus = "TIMEOUT";
                return null;
            }

            int reply = port.ReadByte();
            double elapsed = ElapsedMs(start);

            if (elapsed >= TimeoutMs)
            {
                resultStatus = "TIMEOUT";
                return null;
            }

            if (reply == AckOk)
            {
                resultStatus = "OK";
                return elapsed;
            }

            if (reply == AckError)
            {
                resultStatus = "PARSE_ERROR";
                return null;
            }
        }

        resultStatus = "CANCELLED";
        return null;
    }

    private void WriteSummary(
        StreamWriter csv,
        List<double> results,
        string label,
        string path)
    {
        csv.WriteLine();
        csv.WriteLine("metric,value");
        csv.WriteLine($"successful_trials,{results.Count}");
        csv.WriteLine($"planned_trials,{Trials}");

        if (results.Count == 0)
        {
            messages.Enqueue(
                $"No successful measurements.\nCSV: {path}");
            return;
        }

        double sum = 0;
        double min = double.MaxValue;
        double max = double.MinValue;

        foreach (double value in results)
        {
            sum += value;
            min = Math.Min(min, value);
            max = Math.Max(max, value);
        }

        double mean = sum / results.Count;
        double squaredSum = 0;

        foreach (double value in results)
        {
            double difference = value - mean;
            squaredSum += difference * difference;
        }

        // 표본 표준편차: n - 1
        string sd = results.Count > 1
            ? Format(Math.Sqrt(squaredSum / (results.Count - 1)))
            : "N/A";

        csv.WriteLine($"mean_ms,{Format(mean)}");
        csv.WriteLine($"sample_sd_ms,{sd}");
        csv.WriteLine($"min_ms,{Format(min)}");
        csv.WriteLine($"max_ms,{Format(max)}");

        messages.Enqueue(
            $"{label}: {results.Count}/{Trials} successful\n" +
            $"Mean = {Format(mean)} ms, SD = {sd} ms\n" +
            $"Min = {Format(min)} ms, Max = {Format(max)} ms\n" +
            $"CSV: {path}");
    }

    private static double ElapsedMs(long start)
    {
        return (Stopwatch.GetTimestamp() - start)
               * 1000.0 / Stopwatch.Frequency;
    }

    private static string Format(double value)
    {
        return value.ToString(
            "F3",
            CultureInfo.InvariantCulture);
    }
}


// Windows USB / Bluetooth SPP COM 포트 통신
internal sealed class WindowsPort : IDisposable
{
    [StructLayout(LayoutKind.Sequential)]
    private struct Dcb
    {
        public uint length;
        public uint baud;
        public uint flags;

        public ushort reserved;
        public ushort xonLimit;
        public ushort xoffLimit;

        public byte bits;
        public byte parity;
        public byte stop;
        public byte xon;
        public byte xoff;
        public byte error;
        public byte eof;
        public byte evt;

        public ushort reserved1;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Timeouts
    {
        public uint interval;
        public uint readMultiplier;
        public uint readConstant;
        public uint writeMultiplier;
        public uint writeConstant;
    }

    [DllImport(
        "kernel32.dll",
        CharSet = CharSet.Unicode,
        ExactSpelling = true,
        SetLastError = true)]
    private static extern SafeFileHandle CreateFileW(
        string path,
        uint access,
        uint share,
        IntPtr security,
        uint creation,
        uint flags,
        IntPtr template);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetCommState(
        SafeFileHandle handle,
        ref Dcb dcb);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetCommState(
        SafeFileHandle handle,
        ref Dcb dcb);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetCommTimeouts(
        SafeFileHandle handle,
        ref Timeouts timeouts);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool PurgeComm(
        SafeFileHandle handle,
        uint flags);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool WriteFile(
        SafeFileHandle handle,
        byte[] data,
        int size,
        out int count,
        IntPtr overlapped);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool ReadFile(
        SafeFileHandle handle,
        [Out] byte[] data,
        int size,
        out int count,
        IntPtr overlapped);

    private readonly SafeFileHandle handle;
    private readonly byte[] reply = new byte[1];

    private static void Check(bool ok)
    {
        if (!ok)
        {
            throw new Win32Exception(
                Marshal.GetLastWin32Error());
        }
    }

    public WindowsPort(string name)
    {
        handle = CreateFileW(
            @"\\.\" + name,
            0xC0000000,
            0,
            IntPtr.Zero,
            3,
            0,
            IntPtr.Zero);

        try
        {
            Check(!handle.IsInvalid);

            var dcb = new Dcb
            {
                length = (uint)Marshal.SizeOf(typeof(Dcb))
            };

            Check(GetCommState(handle, ref dcb));

            dcb.baud = 9600;
            dcb.bits = 8;
            dcb.parity = 0;
            dcb.stop = 0;

            // Binary mode + DTR enabled.
            // Hardware/software flow control disabled.
            dcb.flags = 0x11;

            if (dcb.xon == dcb.xoff)
            {
                dcb.xon = 17;
                dcb.xoff = 19;
            }

            Check(SetCommState(handle, ref dcb));

            var timeouts = new Timeouts
            {
                interval = 0,
                readMultiplier = 0,
                readConstant = 50,
                writeMultiplier = 0,
                writeConstant = 2000
            };

            Check(SetCommTimeouts(handle, ref timeouts));
        }
        catch
        {
            handle.Dispose();
            throw;
        }
    }

    public void DiscardInBuffer()
    {
        Check(PurgeComm(handle, 8));
    }

    public void Write(byte[] data)
    {
        Check(WriteFile(
            handle,
            data,
            data.Length,
            out int count,
            IntPtr.Zero));

        if (count != data.Length)
        {
            throw new IOException("Incomplete COM write.");
        }
    }

    public int ReadByte()
    {
        Check(ReadFile(
            handle,
            reply,
            1,
            out int count,
            IntPtr.Zero));

        return count == 1 ? reply[0] : -1;
    }

    public void Dispose()
    {
        handle.Dispose();
    }
}