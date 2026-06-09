using System;
using System.IO.Ports;
using System.Threading;
using UnityEngine;

/*
  GalagaController — Arduino serial reader.
  ------------------------------------------
  Fixes applied:
    - DtrEnable = true  (triggers Arduino reset on connect, needed for Uno R4)
    - Thread.Sleep(2000) after open (waits for Arduino to reboot)
    - Strips \r before splitting (Windows sends \r\n not just \n)
    - lock instead of volatile for thread-safe struct
*/
public class GalagaController : MonoBehaviour
{
    [Header("Serial port")]
    public string portName  = "COM3";
    public int    baudRate  = 115200;

    [Header("FSR fire threshold (0-1023)")]
    public int fireThreshold = 200;

    // ── internal state ────────────────────────────────────────────
    private struct Snapshot
    {
        public bool left, right, up, down, pause, reset, encoderPush;
        public int  encoderDelta, fsr;
    }

    private static Snapshot _s    = new Snapshot();
    private static readonly object _lock = new object();

    private SerialPort    _port;
    private Thread        _thread;
    private volatile bool _running;

    // ── public API ────────────────────────────────────────────────
    public static bool Left        { get { lock (_lock) return _s.left;        } }
    public static bool Right       { get { lock (_lock) return _s.right;       } }
    public static bool Up          { get { lock (_lock) return _s.up;          } }
    public static bool Down        { get { lock (_lock) return _s.down;        } }
    public static bool Pause       { get { lock (_lock) return _s.pause;       } }
    public static bool Reset       { get { lock (_lock) return _s.reset;       } }
    public static bool EncoderPush { get { lock (_lock) return _s.encoderPush; } }
    public static int  FsrRaw      { get { lock (_lock) return _s.fsr;         } }

    public static int ConsumeEncoderDelta()
    {
        lock (_lock)
        {
            int d = _s.encoderDelta;
            _s.encoderDelta = 0;
            return d;
        }
    }

    public bool FirePressed()
    {
        lock (_lock) return _s.fsr > fireThreshold;
    }

    // ── lifecycle ─────────────────────────────────────────────────
    void Awake()
    {
        if (string.IsNullOrEmpty(portName))
        {
            Debug.LogWarning("[GalagaController] No port name set — skipping.");
            return;
        }

        try
        {
            _port = new SerialPort(portName, baudRate)
            {
                ReadTimeout  = 100,
                WriteTimeout = 100,
                NewLine      = "\n",
                DtrEnable    = true,    // triggers Arduino reset on connect
                RtsEnable    = true
            };

            _port.Open();
            Debug.Log($"[GalagaController] Port opened: {portName}");

            // Wait for Arduino to finish rebooting after DTR reset
            Thread.Sleep(2000);
            Debug.Log("[GalagaController] Arduino ready — starting read loop.");

            _running = true;
            _thread  = new Thread(ReadLoop) { IsBackground = true };
            _thread.Start();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[GalagaController] Could not open {portName}: {e.Message}");
            _port = null;
        }
    }

    void OnDestroy()
    {
        _running = false;
        _thread?.Join(300);
        try { if (_port?.IsOpen == true) _port.Close(); }
        catch { }
    }

    // ── read loop (background thread) ─────────────────────────────
    void ReadLoop()
    {
        // Flush any garbage that arrived during the reboot window
        try { _port.DiscardInBuffer(); } catch { }

        while (_running)
        {
            try
            {
                string line = _port.ReadLine();
                Parse(line);
            }
            catch (TimeoutException) { }
            catch (Exception e)
            {
                if (_running)
                    Debug.LogWarning($"[GalagaController] Read error: {e.Message}");
            }
        }
    }

    // ── parse one CSV line ─────────────────────────────────────────
    void Parse(string line)
    {
        // Strip carriage return — Windows serial often sends \r\n
        string clean = line.Trim().Replace("\r", "");
        if (string.IsNullOrEmpty(clean)) return;

        string[] f = clean.Split(',');
        if (f.Length != 9) return;

        if (!int.TryParse(f[0], out int v0)) return;
        if (!int.TryParse(f[1], out int v1)) return;
        if (!int.TryParse(f[2], out int v2)) return;
        if (!int.TryParse(f[3], out int v3)) return;
        if (!int.TryParse(f[4], out int v4)) return;
        if (!int.TryParse(f[5], out int v5)) return;
        if (!int.TryParse(f[6], out int v6)) return;
        if (!int.TryParse(f[7], out int v7)) return;
        if (!int.TryParse(f[8], out int v8)) return;

        lock (_lock)
        {
            _s.left         = v0 == 1;
            _s.right        = v1 == 1;
            _s.up           = v2 == 1;
            _s.down         = v3 == 1;
            _s.pause        = v4 == 1;
            _s.reset        = v5 == 1;
            _s.encoderDelta += v6;
            _s.encoderPush  = v7 == 1;
            _s.fsr          = v8;
        }

        // Uncomment this line to debug in Unity Console:
        Debug.Log($"L={v0} R={v1} U={v2} D={v3} P={v4} X={v5} E={v6} S={v7} FSR={v8}");
    }
}