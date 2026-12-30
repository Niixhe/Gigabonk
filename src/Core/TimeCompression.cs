using System;

namespace GigaBonk;

// Waveform similarity overlap-add. Read each grain at its original sample
// rate and move the grain centers faster. Use a shared alignment for stereo.
internal static class TimeCompression
{
    public static float[] Process(float[] input, int channels, int hz, int speed)
    {
        int frames = input.Length / channels;
        int length = frames / speed;
        int hop = hz / 50, overlap = hz / 100, search = hz / 125;
        var output = new float[length * channels];
        int grain = hop + overlap;
        Array.Copy(input, output, grain * channels);
        for (int dest = hop; dest + overlap < length; dest += hop)
        {
            int size = Math.Min(grain, length - dest);
            int expected = (int)((long)dest * (frames - size) / (length - size));
            int start = Math.Max(0, expected - search);
            int end = Math.Min(frames - size, expected + search);
            int best = expected;
            double bestScore = double.NegativeInfinity;
            // Coarse search then sample-accurate refinement.
            int step = Math.Max(1, hz / 12000);
            for (int pass = 0; pass < 2; pass++)
            {
                for (int candidate = start; candidate <= end; candidate += step)
                {
                    double dot = 0, energy = 1e-12;
                    for (int j = 0; j < overlap * channels; j += step * channels)
                    {
                        int a = candidate * channels + j, b = dest * channels + j;
                        for (int c = 0; c < channels; c++)
                        {
                            float x = input[a+c];
                            dot += x * output[b+c];
                            energy += x * x;
                        }
                    }
                    double score = dot / Math.Sqrt(energy);
                    if (score > bestScore) { bestScore = score; best = candidate; }
                }
                start = Math.Max(start, best - step);
                end = Math.Min(end, best + step);
                step = 1;
                bestScore = double.NegativeInfinity;
            }
            for (int j = 0; j < overlap; j++)
            {
                float blend = (j + 1f) / overlap;
                for (int c = 0; c < channels; c++)
                {
                    int to = (dest + j) * channels + c;
                    output[to] += blend * (input[(best + j) * channels + c] - output[to]);
                }
            }
            Array.Copy(input, (best + overlap) * channels, output, (dest + overlap) * channels,
                (size - overlap) * channels);
        }
        // The last alignment can fall a few milliseconds before the natural tail.
        int fade = hz / 500;
        for (int i = 0; i < fade; i++)
            for (int c = 0; c < channels; c++)
                output[(length - 1 - i) * channels + c] *= (float)i / fade;
        return output;
    }
}
