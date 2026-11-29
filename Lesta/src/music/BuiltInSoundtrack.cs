using System;
using System.IO;
using NAudio.Wave;

public static class BuiltInSoundtrack
{
    private const int FrameBytes = 4;
    private const int MaxDelay = 4096;

    // Different Windows MP3 decoders can retain different amounts of encoder padding.
    // Locate the original beat waveform in the decoded PCM before copying the clip.
    private static int FindDelay(byte[] prefix, byte[] anchor, int beat)
    {
        if (anchor.Length != 1024 * FrameBytes)
            throw new InvalidDataException("Invalid soundtrack reference.");
        double best = 0;
        int delay = 0;
        for (int offset = 0; offset <= MaxDelay; offset++)
        {
            double dot = 0, signal = 0, reference = 0;
            for (int i = 0; i < anchor.Length; i += FrameBytes)
            {
                double x = BitConverter.ToInt16(anchor, i);
                double y = BitConverter.ToInt16(prefix, (beat + offset) * FrameBytes + i);
                dot += x * y;
                signal += y * y;
                reference += x * x;
            }
            double score = dot / Math.Sqrt(signal * reference);
            if (score > best) { best = score; delay = offset; }
        }
        if (best < 0.95)
            throw new InvalidDataException("Could not align the soundtrack to its beat.");
        return delay;
    }

    public static void Decode(string source, string destination, byte[] anchor, int beat, int frames)
    {
        var format = new WaveFormat(BeatSchedule.SampleRate, 16, 2);
        using (var input = new MediaFoundationReader(source))
        using (var pcm = new MediaFoundationResampler(input, format))
        using (var output = new WaveFileWriter(destination, format))
        {
            var prefix = new byte[checked((beat + MaxDelay) * FrameBytes + anchor.Length)];
            int read = 0;
            while (read < prefix.Length)
            {
                int count = pcm.Read(prefix, read, prefix.Length - read);
                if (count == 0) throw new EndOfStreamException();
                read += count;
            }
            int start = FindDelay(prefix, anchor, beat) * FrameBytes;
            int remaining = checked(frames * FrameBytes);
            int first = Math.Min(remaining, prefix.Length - start);
            output.Write(prefix, start, first);
            remaining -= first;
            var buffer = new byte[format.AverageBytesPerSecond];
            while (remaining > 0)
            {
                int count = pcm.Read(buffer, 0, Math.Min(buffer.Length, remaining));
                if (count == 0) throw new EndOfStreamException("Incomplete soundtrack.");
                output.Write(buffer, 0, count);
                remaining -= count;
            }
        }
    }
}
