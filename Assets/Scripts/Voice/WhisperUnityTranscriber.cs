using System;
using System.Threading.Tasks;
using Whisper;

namespace LoketNusantara.Voice
{
    public sealed class WhisperUnityTranscriber : ITranscriber
    {
        public const string DefaultStreamingModelPath = "Whisper/ggml-tiny.bin";
        private readonly WhisperManager _manager;

        public bool IsReady => _manager != null && _manager.IsLoaded;

        public WhisperUnityTranscriber(WhisperManager manager)
        {
            _manager = manager ?? throw new ArgumentNullException(nameof(manager));
            ConfigureIndonesianOfflineDefaults(_manager);
        }

        public static void ConfigureIndonesianOfflineDefaults(WhisperManager manager)
        {
            manager.language = "id";
            manager.translateToEnglish = false;
            manager.noContext = true;
            if (!manager.IsLoaded && !manager.IsLoading)
            {
                manager.IsModelPathInStreamingAssets = true;
                manager.ModelPath = DefaultStreamingModelPath;
            }
        }

        public async Task EnsureLoadedAsync()
        {
            if (_manager == null)
            {
                return;
            }

            if (!_manager.IsLoaded && !_manager.IsLoading)
            {
                await _manager.InitModel();
            }

            while (_manager.IsLoading)
            {
                await Task.Yield();
            }
        }

        public async Task<string> TranscribeAsync(float[] pcm16kMono)
        {
            if (pcm16kMono == null || pcm16kMono.Length == 0)
            {
                return string.Empty;
            }

            await EnsureLoadedAsync();
            if (!_manager.IsLoaded)
            {
                return string.Empty;
            }

            WhisperResult res = await _manager.GetTextAsync(pcm16kMono, 16000, 1);
            return res != null && res.Result != null ? res.Result.Trim() : string.Empty;
        }
    }
}
