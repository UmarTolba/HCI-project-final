using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using GameMuseum.Person1.Data;
using UnityEngine;

namespace GameMuseum.Person1.Integration
{
    /// <summary>
    /// Optional non-blocking newline-delimited JSON TCP client that receives routed events
    /// from Person 4's Java socket integration component.
    /// Does not block Unity's main thread if the Java server is offline.
    /// </summary>
    public class MuseumSocketClient : MonoBehaviour
    {
        [Header("Person 4 Socket Settings (Optional)")]
        [SerializeField] private bool connectOnStart = false;
        [SerializeField] private string host = "127.0.0.1";
        [SerializeField] private int port = 5055;
        [SerializeField] private float reconnectDelaySeconds = 3.0f;

        private readonly ConcurrentQueue<MuseumIncomingEvent> _eventQueue = new ConcurrentQueue<MuseumIncomingEvent>();
        private Thread _workerThread;
        private TcpClient _client;
        private volatile bool _running;

        public bool IsConnected { get; private set; }
        public string ConnectionStatus { get; private set; } = "Disconnected (Standalone Mode)";

        public event Action<MuseumIncomingEvent> OnEventReceived;

        private void Start()
        {
            if (connectOnStart)
                StartClient();
        }

        private void OnDisable()
        {
            StopClient();
        }

        private void OnDestroy()
        {
            StopClient();
        }

        public void StartClient()
        {
            if (_running)
                return;

            _running = true;
            _workerThread = new Thread(ClientLoop)
            {
                IsBackground = true,
                Name = "Person1_MuseumSocketClient"
            };
            _workerThread.Start();
        }

        public void StopClient()
        {
            _running = false;
            IsConnected = false;
            try
            {
                _client?.Close();
                _client?.Dispose();
            }
            catch { }
            _client = null;

            if (_workerThread != null && _workerThread.IsAlive)
            {
                _workerThread.Join(200);
                _workerThread = null;
            }
            ConnectionStatus = "Disconnected";
        }

        private void ClientLoop()
        {
            while (_running)
            {
                try
                {
                    ConnectionStatus = $"Connecting {host}:{port}...";
                    _client = new TcpClient();
                    IAsyncResult connectResult = _client.BeginConnect(host, port, null, null);
                    bool success = connectResult.AsyncWaitHandle.WaitOne(TimeSpan.FromSeconds(1.5));
                    if (!success || !_client.Connected)
                    {
                        _client.Close();
                        IsConnected = false;
                        ConnectionStatus = $"Offline ({host}:{port})";
                        SleepInterruptible(reconnectDelaySeconds);
                        continue;
                    }

                    _client.EndConnect(connectResult);
                    IsConnected = true;
                    ConnectionStatus = $"Connected ({host}:{port})";

                    using NetworkStream stream = _client.GetStream();
                    using var reader = new StreamReader(stream, Encoding.UTF8);

                    while (_running && _client.Connected)
                    {
                        string line = reader.ReadLine();
                        if (line == null)
                            break;
                        if (string.IsNullOrWhiteSpace(line))
                            continue;

                        EnqueueRawJson(line);
                    }
                }
                catch
                {
                    // Server closed or unreachable; retry cleanly
                }
                finally
                {
                    IsConnected = false;
                    try { _client?.Close(); } catch { }
                    _client = null;
                }

                if (_running)
                {
                    ConnectionStatus = $"Reconnecting ({host}:{port})...";
                    SleepInterruptible(reconnectDelaySeconds);
                }
            }
        }

        private void SleepInterruptible(float seconds)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(seconds / 0.2f));
            for (int i = 0; i < steps && _running; i++)
                Thread.Sleep(200);
        }

        private void Update()
        {
            while (_eventQueue.TryDequeue(out MuseumIncomingEvent evt))
                OnEventReceived?.Invoke(evt);
        }

        public void EnqueueRawJson(string json)
        {
            try
            {
                MuseumIncomingEvent evt = JsonUtility.FromJson<MuseumIncomingEvent>(json);
                if (evt != null && !string.IsNullOrEmpty(evt.@event))
                    _eventQueue.Enqueue(evt);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[MuseumSocketClient] Malformed JSON event ignored: {ex.Message}");
            }
        }

        /// <summary>
        /// Allows Person 1 UI or tests to inject an integration event locally without a live socket server.
        /// </summary>
        public void InjectLocalEvent(MuseumIncomingEvent evt)
        {
            if (evt != null)
                _eventQueue.Enqueue(evt);
        }
    }
}
