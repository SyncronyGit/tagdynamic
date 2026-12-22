using NAudio.Dsp;

namespace DynIsland;

// A single writer on the WASAPI thread and one consumer on the UI timer.
internal sealed class Spectrum
{
    private const int Size = 1024;
    private static readonly int[] Edges = [40, 120, 250, 500, 1000, 2000, 4000, 8000, 16000];
    private static readonly float[] Window = Enumerable.Range(0, Size)
        .Select(i => (float)FastFourierTransform.HammingWindow(i, Size)).ToArray();
    private readonly Complex[] samples = new Complex[Size];
    private readonly float[] peaks = new float[Edges.Length - 1];
    private int count;

    public void Add(float sample, int rate)
    {
        samples[count] = new Complex { X = sample * Window[count] };
        if (++count != Size) return;
        count = 0;
        FastFourierTransform.FFT(true, 10, samples);
        lock (peaks)
        {
            for (int band = 0; band < peaks.Length; band++)
            {
                int start = Math.Max(1, Edges[band] * Size / rate);
                int end = Math.Min(Size / 2, Edges[band + 1] * Size / rate);
                float level = 0;
                for (int i = start; i < end; i++)
                {
                    var s = samples[i];
                    level = Math.Max(level, s.X * s.X + s.Y * s.Y);
                }
                peaks[band] = Math.Max(peaks[band], Math.Clamp((MathF.Log10(level + 1e-9f) + 7) / 6, 0, 1));
            }
        }
    }

    public void Read(Span<float> destination)
    {
        lock (peaks)
        {
            peaks.CopyTo(destination);
            Array.Clear(peaks);
        }
    }
}
