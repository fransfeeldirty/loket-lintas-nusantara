using System.Threading.Tasks;

namespace LoketNusantara.Voice
{
    public interface ITranscriber
    {
        bool IsReady { get; }
        Task<string> TranscribeAsync(float[] pcm16kMono);
    }
}
