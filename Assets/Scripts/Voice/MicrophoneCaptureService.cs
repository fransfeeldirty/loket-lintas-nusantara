using System;
using System.Collections.Generic;
using UnityEngine;

namespace LoketNusantara.Voice
{
    public interface IMicrophoneService
    {
        IReadOnlyList<string> AvailableDevices { get; }
        string SelectedDevice { get; set; }
        bool HasMicrophone { get; }
        bool IsRecording { get; }
        bool AutoVadEnabled { get; set; }
        event Action<float[]> OnAutoVadUtteranceCaptured;

        void RefreshDevices();
        bool TryBeginRecording(out string errorMessage);
        float[] EndRecordingAndGetPcm16k();
        void FillLiveWaveformBars(float[] bars24);
    }

    public sealed class MicrophoneCaptureService : MonoBehaviour, IMicrophoneService
    {
        public const int SampleRate = 16000;
        public const int MaxRecordSeconds = 10;

        private readonly List<string> _devices = new List<string>();
        private AudioClip _activeClip;
        private string _recordingDevice;
        private readonly float[] _meterWindow = new float[512];

        private AudioClip _vadLoopClip;
        private int _vadReadPos;
        private readonly List<float> _vadSpeechBuffer = new List<float>(SampleRate * 6);
        private float _vadSilenceTimer;
        private bool _vadSpeaking;

        public IReadOnlyList<string> AvailableDevices => _devices;
        public string SelectedDevice { get; set; }
        public bool HasMicrophone => _devices.Count > 0 && !string.IsNullOrEmpty(SelectedDevice);
        public bool IsRecording { get; private set; }
        public bool AutoVadEnabled { get; set; }

        public event Action<float[]> OnAutoVadUtteranceCaptured;

        private void Awake()
        {
            RefreshDevices();
        }

        public void RefreshDevices()
        {
            _devices.Clear();
            string[] detected = Microphone.devices;
            if (detected != null)
            {
                _devices.AddRange(detected);
            }

            if (_devices.Count == 0)
            {
                SelectedDevice = null;
                StopAllCaptures();
                return;
            }

            if (string.IsNullOrEmpty(SelectedDevice) || !_devices.Contains(SelectedDevice))
            {
                SelectedDevice = _devices[0];
            }
        }

        public bool TryBeginRecording(out string errorMessage)
        {
            RefreshDevices();
            if (!HasMicrophone)
            {
                IsRecording = false;
                errorMessage = "Mikrofon tidak terdeteksi. Hubungkan mikrofon lalu tekan Periksa Ulang Mikrofon.";
                return false;
            }

            StopVadMonitorIfNeeded();
            _recordingDevice = SelectedDevice;
            _activeClip = Microphone.Start(_recordingDevice, false, MaxRecordSeconds, SampleRate);
            if (_activeClip == null)
            {
                IsRecording = false;
                errorMessage = "Gagal membuka perangkat mikrofon yang dipilih.";
                return false;
            }

            IsRecording = true;
            errorMessage = string.Empty;
            return true;
        }

        public float[] EndRecordingAndGetPcm16k()
        {
            if (!IsRecording || _activeClip == null || string.IsNullOrEmpty(_recordingDevice))
            {
                IsRecording = false;
                return Array.Empty<float>();
            }

            int position = Microphone.GetPosition(_recordingDevice);
            Microphone.End(_recordingDevice);
            IsRecording = false;

            if (position <= 0)
            {
                position = Mathf.Min(_activeClip.samples, SampleRate);
            }

            float[] pcm = new float[position];
            _activeClip.GetData(pcm, 0);
            _activeClip = null;
            return pcm;
        }

        public void FillLiveWaveformBars(float[] bars24)
        {
            if (bars24 == null || bars24.Length == 0)
            {
                return;
            }

            AudioClip sourceClip = IsRecording ? _activeClip : _vadLoopClip;
            string device = IsRecording ? _recordingDevice : SelectedDevice;

            if (sourceClip == null || string.IsNullOrEmpty(device) || !Microphone.IsRecording(device))
            {
                for (int i = 0; i < bars24.Length; i++)
                {
                    bars24[i] = Mathf.MoveTowards(bars24[i], 0.05f, Time.unscaledDeltaTime * 3f);
                }
                return;
            }

            int pos = Microphone.GetPosition(device);
            if (pos < _meterWindow.Length)
            {
                return;
            }

            sourceClip.GetData(_meterWindow, pos - _meterWindow.Length);
            int chunk = Mathf.Max(1, _meterWindow.Length / bars24.Length);
            for (int b = 0; b < bars24.Length; b++)
            {
                int offset = b * chunk;
                float sumSq = 0f;
                for (int k = 0; k < chunk && offset + k < _meterWindow.Length; k++)
                {
                    float s = _meterWindow[offset + k];
                    sumSq += s * s;
                }
                float rms = Mathf.Sqrt(sumSq / chunk);
                float target = Mathf.Clamp01(0.06f + rms * 6.5f);
                bars24[b] = Mathf.Lerp(bars24[b], target, 0.45f);
            }
        }

        private void Update()
        {
            if (!AutoVadEnabled || IsRecording || !HasMicrophone)
            {
                StopVadMonitorIfNeeded();
                return;
            }

            if (_vadLoopClip == null || !Microphone.IsRecording(SelectedDevice))
            {
                _vadLoopClip = Microphone.Start(SelectedDevice, true, 4, SampleRate);
                _vadReadPos = 0;
                return;
            }

            int writePos = Microphone.GetPosition(SelectedDevice);
            if (writePos < 0 || writePos == _vadReadPos)
            {
                return;
            }

            int total = _vadLoopClip.samples;
            int available = writePos >= _vadReadPos ? writePos - _vadReadPos : (total - _vadReadPos) + writePos;
            if (available < 320)
            {
                return;
            }

            float[] chunk = new float[available];
            _vadLoopClip.GetData(chunk, _vadReadPos);
            _vadReadPos = writePos;

            float sumSq = 0f;
            for (int i = 0; i < chunk.Length; i++)
            {
                sumSq += chunk[i] * chunk[i];
            }
            float rms = Mathf.Sqrt(sumSq / chunk.Length);

            if (rms >= 0.024f)
            {
                _vadSpeaking = true;
                _vadSilenceTimer = 0f;
                if (_vadSpeechBuffer.Count < SampleRate * MaxRecordSeconds)
                {
                    _vadSpeechBuffer.AddRange(chunk);
                }
            }
            else if (_vadSpeaking)
            {
                _vadSpeechBuffer.AddRange(chunk);
                _vadSilenceTimer += chunk.Length / (float)SampleRate;
                if (_vadSilenceTimer >= 0.55f)
                {
                    float[] captured = _vadSpeechBuffer.ToArray();
                    _vadSpeechBuffer.Clear();
                    _vadSpeaking = false;
                    _vadSilenceTimer = 0f;
                    if (captured.Length >= SampleRate / 2)
                    {
                        OnAutoVadUtteranceCaptured?.Invoke(captured);
                    }
                }
            }
        }

        private void StopVadMonitorIfNeeded()
        {
            if (_vadLoopClip != null && !string.IsNullOrEmpty(SelectedDevice))
            {
                Microphone.End(SelectedDevice);
            }
            _vadLoopClip = null;
            _vadSpeaking = false;
            _vadSpeechBuffer.Clear();
        }

        private void StopAllCaptures()
        {
            StopVadMonitorIfNeeded();
            if (IsRecording && !string.IsNullOrEmpty(_recordingDevice))
            {
                Microphone.End(_recordingDevice);
            }
            IsRecording = false;
            _activeClip = null;
        }
    }
}
