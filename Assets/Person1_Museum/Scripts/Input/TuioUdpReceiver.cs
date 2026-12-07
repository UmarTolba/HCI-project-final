using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;

namespace GameMuseum.Person1.Input
{
    /// <summary>
    /// Lightweight TUIO 1.1 UDP receiver (default port 3333).
    /// Runs UDP reception on a background thread and marshals object state to Unity's main thread.
    /// </summary>
    public class TuioUdpReceiver : MonoBehaviour
    {
        [Header("TUIO UDP Settings")]
        [SerializeField] private int listenPort = 3333;
        [SerializeField] private int targetSymbolId = -1; // -1 accepts any TUIO marker
        [SerializeField] private float staleTimeoutSeconds = 0.75f;

        private readonly object _stateLock = new object();
        private readonly Dictionary<int, TuioObjectData> _workingObjects = new Dictionary<int, TuioObjectData>();
        private readonly List<TuioObjectData> _mainThreadObjects = new List<TuioObjectData>();

        private UdpClient _udpClient;
        private Thread _receiveThread;
        private volatile bool _running;
        private volatile bool _hasPendingSnapshot;
        private long _lastPacketTicksUtc;
        private int _lastFseq;

        public bool IsListening { get; private set; }
        public int ActivePort { get; private set; }
        public bool HasActiveTuioObject { get; private set; }
        public TuioObjectData PrimaryObject { get; private set; }
        public string LastError { get; private set; }

        public event Action<TuioObjectData> OnPrimaryObjectUpdated;
        public event Action OnPrimaryObjectLost;

        private void OnEnable()
        {
            StartListening();
        }

        private void OnDisable()
        {
            StopListening();
        }

        private void OnDestroy()
        {
            StopListening();
        }

        public void StartListening()
        {
            if (_running)
                return;

            try
            {
                // Port 3333 may already be bound by the Java TUIO bridge (TuioMonitor --forward)
                // or a second Unity instance, so scan a small range and take the first free port.
                Exception bindError = null;
                for (int port = listenPort; port < listenPort + 10; port++)
                {
                    try
                    {
                        _udpClient = new UdpClient(port);
                        ActivePort = port;
                        break;
                    }
                    catch (Exception ex)
                    {
                        bindError = ex;
                        _udpClient = null;
                    }
                }

                if (_udpClient == null)
                    throw bindError ?? new Exception("No free UDP port in range");

                if (ActivePort != listenPort)
                    Debug.Log($"[TuioUdpReceiver] Port {listenPort} busy, bound UDP port {ActivePort} instead.");

                _udpClient.Client.ReceiveTimeout = 500;
                _running = true;
                IsListening = true;
                LastError = string.Empty;

                _receiveThread = new Thread(ReceiveLoop)
                {
                    IsBackground = true,
                    Name = "Person1_TuioUdpReceiver"
                };
                _receiveThread.Start();
            }
            catch (Exception ex)
            {
                IsListening = false;
                _running = false;
                LastError = ex.Message;
                Debug.LogWarning($"[TuioUdpReceiver] Could not bind any UDP port {listenPort}-{listenPort + 9}: {ex.Message}. " +
                    "Another app is already using these ports (e.g. TuioMonitor in receive mode). " +
                    "For the Java forwarder setup run: TuioMonitor --forward=<this port>. Keyboard/mouse fallback remains active.");
            }
        }

        public void StopListening()
        {
            _running = false;
            IsListening = false;

            try
            {
                _udpClient?.Close();
                _udpClient?.Dispose();
            }
            catch { /* Ignore shutdown socket exceptions */ }
            _udpClient = null;

            if (_receiveThread != null && _receiveThread.IsAlive)
            {
                _receiveThread.Join(200);
                _receiveThread = null;
            }
        }

        private void ReceiveLoop()
        {
            var remoteEndPoint = new IPEndPoint(IPAddress.Any, 0);
            while (_running)
            {
                try
                {
                    byte[] packet = _udpClient.Receive(ref remoteEndPoint);
                    if (packet == null || packet.Length == 0)
                        continue;

                    List<OscMiniParser.OscMessage> messages = OscMiniParser.ParsePacket(packet, packet.Length);
                    if (messages.Count > 0)
                        ProcessOscMessages(messages);
                }
                catch (SocketException ex) when (ex.SocketErrorCode == SocketError.TimedOut)
                {
                    // Normal timeout so the loop checks _running periodically
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    if (_running)
                        LastError = ex.Message;
                }
            }
        }

        private void ProcessOscMessages(List<OscMiniParser.OscMessage> messages)
        {
            lock (_stateLock)
            {
                bool touched2DObj = false;
                foreach (OscMiniParser.OscMessage msg in messages)
                {
                    if (msg.Address != "/tuio/2Dobj" || msg.Arguments.Count == 0)
                        continue;

                    string command = msg.Arguments[0] as string;
                    if (string.IsNullOrEmpty(command))
                        continue;

                    if (command == "set" && msg.Arguments.Count >= 9)
                    {
                        int sessionId = Convert.ToInt32(msg.Arguments[1]);
                        int symbolId = Convert.ToInt32(msg.Arguments[2]);
                        float x = Convert.ToSingle(msg.Arguments[3]);
                        float y = Convert.ToSingle(msg.Arguments[4]);
                        float angle = Convert.ToSingle(msg.Arguments[5]);
                        float vx = Convert.ToSingle(msg.Arguments[6]);
                        float vy = Convert.ToSingle(msg.Arguments[7]);
                        float va = Convert.ToSingle(msg.Arguments[8]);

                        _workingObjects[sessionId] = new TuioObjectData
                        {
                            sessionId = sessionId,
                            symbolId = symbolId,
                            x = x,
                            y = y,
                            angleRadians = angle,
                            xSpeed = vx,
                            ySpeed = vy,
                            rotationSpeed = va,
                            lastUpdatedFrame = _lastFseq
                        };
                        touched2DObj = true;
                    }
                    else if (command == "alive")
                    {
                        var aliveIds = new HashSet<int>();
                        for (int i = 1; i < msg.Arguments.Count; i++)
                            aliveIds.Add(Convert.ToInt32(msg.Arguments[i]));

                        var toRemove = new List<int>();
                        foreach (int id in _workingObjects.Keys)
                        {
                            if (!aliveIds.Contains(id))
                                toRemove.Add(id);
                        }
                        foreach (int id in toRemove)
                            _workingObjects.Remove(id);

                        touched2DObj = true;
                    }
                    else if (command == "fseq" && msg.Arguments.Count >= 2)
                    {
                        _lastFseq = Convert.ToInt32(msg.Arguments[1]);
                        touched2DObj = true;
                    }
                }

                if (touched2DObj)
                {
                    _lastPacketTicksUtc = DateTime.UtcNow.Ticks;
                    _hasPendingSnapshot = true;
                }
            }
        }

        private void Update()
        {
            bool stale = false;
            lock (_stateLock)
            {
                if (_hasPendingSnapshot)
                {
                    _mainThreadObjects.Clear();
                    foreach (TuioObjectData obj in _workingObjects.Values)
                        _mainThreadObjects.Add(obj);
                    _hasPendingSnapshot = false;
                    ApplySnapshotOnMainThread();
                }
                else if (HasActiveTuioObject && _lastPacketTicksUtc > 0)
                {
                    double elapsed = TimeSpan.FromTicks(DateTime.UtcNow.Ticks - _lastPacketTicksUtc).TotalSeconds;
                    if (elapsed > staleTimeoutSeconds)
                    {
                        _workingObjects.Clear();
                        _mainThreadObjects.Clear();
                        stale = true;
                    }
                }
            }

            if (stale)
            {
                HasActiveTuioObject = false;
                OnPrimaryObjectLost?.Invoke();
            }
        }

        private void ApplySnapshotOnMainThread()
        {
            TuioObjectData? best = null;
            foreach (TuioObjectData obj in _mainThreadObjects)
            {
                if (targetSymbolId >= 0 && obj.symbolId != targetSymbolId)
                    continue;
                best = obj;
                break;
            }

            if (best.HasValue)
            {
                HasActiveTuioObject = true;
                PrimaryObject = best.Value;
                OnPrimaryObjectUpdated?.Invoke(PrimaryObject);
            }
            else if (HasActiveTuioObject)
            {
                HasActiveTuioObject = false;
                OnPrimaryObjectLost?.Invoke();
            }
        }

        /// <summary>
        /// Helper for unit/playmode verification or simulator injection without UDP hardware.
        /// </summary>
        public void InjectSimulatedObject(int symbolId, float normalizedX, float normalizedY, float angleRadians)
        {
            var sim = new TuioObjectData
            {
                sessionId = 999,
                symbolId = symbolId,
                x = normalizedX,
                y = normalizedY,
                angleRadians = angleRadians
            };
            HasActiveTuioObject = true;
            PrimaryObject = sim;
            lock (_stateLock)
            {
                _lastPacketTicksUtc = DateTime.UtcNow.Ticks;
            }
            OnPrimaryObjectUpdated?.Invoke(sim);
        }
    }
}
