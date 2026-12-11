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
        bool TryEndRecordingAndGetPcm16k(out float[] pcm, out string errorMessage);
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
        private float _recordStartRealtime;
        private readonly float[] _meterWindow = new float[512];

        private AudioClip _vadLoopClip;
        private string _vadDevice;
        private int _vadReadPos;
        private readonly List<float> _vadSpeechBuffer = new List<float>(SampleRate * 6);
        private float _vadSilenceTimer;
        private bool _vadSpeaking;

        public IReadOnlyList<string> AvailableDevices => _devices;
        public string SelectedDevice { get; set; }
        public bool HasMicrophone => _devices.Count > 0 && !string.IsNullOrEmpty(SelectedDevice);
        public bool IsRecording { get; private set; }
        public bool AutoVadEnabled { get; set; }
        public bool PassiveMonitorAllowed { get; set; } = true;
        public bool VadGateOpen { get; set; }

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

            _recordStartRealtime = Time.realtimeSinceStartup;
            IsRecording = true;
            errorMessage = string.Empty;
            return true;
        }

        public bool TryEndRecordingAndGetPcm16k(out float[] pcm, out string errorMessage)
        {
            pcm = Array.Empty<float>();
            if (!IsRecording || _activeClip == null || string.IsNullOrEmpty(_recordingDevice))
            {
                IsRecording = false;
                errorMessage = "Rekaman mikrofon tidak aktif.";
                return false;
            }

            string usedDevice = _recordingDevice;
            AudioClip usedClip = _activeClip;
            _activeClip = null;
            _recordingDevice = null;
            IsRecording = false;

            string[] liveDevices = Microphone.devices;
            bool deviceStillPresent = false;
            if (liveDevices != null)
            {
                for (int i = 0; i < liveDevices.Length; i++)
                {
                    if (string.Equals(liveDevices[i], usedDevice, StringComparison.Ordinal))
                    {
                        deviceStillPresent = true;
                        break;
                    }
                }
            }

            if (!deviceStillPresent)
            {
                RefreshDevices();
                errorMessage = "Mikrofon terputus saat merekam. Periksa sambungan mikrofon Anda.";
                return false;
            }

            bool stillRecordingHardware = Microphone.IsRecording(usedDevice);
            int framePosition = Microphone.GetPosition(usedDevice);
            Microphone.End(usedDevice);

            float elapsed = Time.realtimeSinceStartup - _recordStartRealtime;
            if (framePosition <= 0)
            {
                if (!stillRecordingHardware && elapsed >= MaxRecordSeconds - 0.35f)
                {
                    framePosition = usedClip.samples;
                }
                else
                {
                    errorMessage = string.Empty;
                    return true;
                }
            }

            int channels = Mathf.Max(1, usedClip.channels);
            float[] rawInterleaved = new float[framePosition * channels];
            usedClip.GetData(rawInterleaved, 0);
            pcm = ConvertToMono16k(rawInterleaved, channels, usedClip.frequency);
            errorMessage = string.Empty;
            return true;
        }

        public float[] EndRecordingAndGetPcm16k()
        {
            TryEndRecordingAndGetPcm16k(out float[] pcm, out _);
            return pcm;
        }

        public void CancelActiveRecording()
        {
            if (IsRecording && !string.IsNullOrEmpty(_recordingDevice))
            {
                Microphone.End(_recordingDevice);
            }
            IsRecording = false;
            _activeClip = null;
            _recordingDevice = null;
        }

        public static float[] ConvertToMono16k(float[] interleavedSamples, int channels, int sourceSampleRate)
        {
            if (interleavedSamples == null || interleavedSamples.Length == 0 || channels <= 0 || sourceSampleRate <= 0)
            {
                return Array.Empty<float>();
            }

            int frames = interleavedSamples.Length / channels;
            float[] mono;
            if (channels == 1)
            {
                mono = interleavedSamples;
            }
            else
            {
                mono = new float[frames];
                for (int i = 0; i < frames; i++)
                {
                    float sum = 0f;
                    int offset = i * channels;
                    for (int c = 0; c < channels; c++)
                    {
                        sum += interleavedSamples[offset + c];
                    }
                    mono[i] = sum / channels;
                }
            }

            if (sourceSampleRate == SampleRate)
            {
                if (ReferenceEquals(mono, interleavedSamples))
                {
                    float[] copy = new float[mono.Length];
                    Array.Copy(mono, copy, mono.Length);
                    return copy;
                }
                return mono;
            }

            int targetLen = Mathf.Max(1, (int)Math.Round(mono.Length * (SampleRate / (double)sourceSampleRate)));
            float[] resampled = new float[targetLen];
            double step = (mono.Length - 1) / (double)Mathf.Max(1, targetLen - 1);

            for (int i = 0; i < targetLen; i++)
            {
                double srcPos = i * step;
                int idx0 = Mathf.Clamp((int)srcPos, 0, mono.Length - 1);
                int idx1 = Mathf.Min(idx0 + 1, mono.Length - 1);
                float frac = (float)(srcPos - idx0);
                resampled[i] = Mathf.Lerp(mono[idx0], mono[idx1], frac);
            }

            return resampled;
        }

        public void FillLiveWaveformBars(float[] bars24)
        {
            if (bars24 == null || bars24.Length == 0)
            {
                return;
            }

            AudioClip sourceClip = IsRecording ? _activeClip : _vadLoopClip;
            string device = IsRecording ? _recordingDevice : _vadDevice;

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

            int ch = Mathf.Max(1, sourceClip.channels);
            float[] temp = ch == 1 ? _meterWindow : new float[_meterWindow.Length * ch];
            sourceClip.GetData(temp, pos - _meterWindow.Length);

            int chunk = Mathf.Max(1, _meterWindow.Length / bars24.Length);
            for (int b = 0; b < bars24.Length; b++)
            {
                int offset = b * chunk;
                float sumSq = 0f;
                for (int k = 0; k < chunk && offset + k < _meterWindow.Length; k++)
                {
                    float s = temp[(offset + k) * ch];
                    sumSq += s * s;
                }
                float rms = Mathf.Sqrt(sumSq / chunk);
                float target = Mathf.Clamp01(0.06f + rms * 6.5f);
                bars24[b] = Mathf.Lerp(bars24[b], target, 0.45f);
            }
        }

        private void Update()
        {
            bool wantsLoop = (AutoVadEnabled && VadGateOpen) || PassiveMonitorAllowed;
            if (!wantsLoop || IsRecording || !HasMicrophone)
            {
                StopVadMonitorIfNeeded();
                return;
            }

            if (_vadDevice != null && _vadDevice != SelectedDevice)
            {
                StopVadMonitorIfNeeded();
            }

            if (_vadLoopClip == null || string.IsNullOrEmpty(_vadDevice) || !Microphone.IsRecording(_vadDevice))
            {
                _vadDevice = SelectedDevice;
                _vadLoopClip = Microphone.Start(_vadDevice, true, 4, SampleRate);
                _vadReadPos = 0;
                return;
            }

            if (!AutoVadEnabled || !VadGateOpen)
            {
                _vadSpeaking = false;
                _vadSpeechBuffer.Clear();
                _vadReadPos = Microphone.GetPosition(_vadDevice);
                return;
            }

            int writePos = Microphone.GetPosition(_vadDevice);
            if (writePos < 0 || writePos == _vadReadPos)
            {
                return;
            }

            int total = _vadLoopClip.samples;
            int available = writePos >= _vadReadPos ? writePos - _vadReadPos : (total - _vadReadPos) + writePos;
            if (available < 320 || available > total)
            {
                _vadReadPos = writePos;
                return;
            }

            int ch = Mathf.Max(1, _vadLoopClip.channels);
            float[] rawChunk = new float[available * ch];
            _vadLoopClip.GetData(rawChunk, _vadReadPos);
            _vadReadPos = writePos;
            float[] chunk = ConvertToMono16k(rawChunk, ch, _vadLoopClip.frequency);

            float sumSq = 0f;
            for (int i = 0; i < chunk.Length; i++)
            {
                sumSq += chunk[i] * chunk[i];
            }
            float rms = chunk.Length > 0 ? Mathf.Sqrt(sumSq / chunk.Length) : 0f;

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
            if (_vadLoopClip != null && !string.IsNullOrEmpty(_vadDevice))
            {
                Microphone.End(_vadDevice);
            }
            _vadLoopClip = null;
            _vadDevice = null;
            _vadSpeaking = false;
            _vadSpeechBuffer.Clear();
        }

        private void StopAllCaptures()
        {
            StopVadMonitorIfNeeded();
            CancelActiveRecording();
        }
    }
}
