using System;
using NAudio.Wave;

namespace SonicLift
{
    /// <summary>
    /// Five-band parametric equalizer with a preamp and gentle peak protection.
    /// Coefficients are updated atomically while audio is running.
    /// </summary>
    internal sealed class EqualizerSampleProvider : ISampleProvider
    {
        private static readonly float[] Frequencies = { 60f, 250f, 1000f, 4000f, 12000f };
        private static readonly float[] QValues = { 0.85f, 0.90f, 0.90f, 0.90f, 0.85f };
        private readonly ISampleProvider _source;
        private readonly object _sync = new object();
        private readonly Biquad[][] _filters;
        private float _preamp = 1f;

        public EqualizerSampleProvider(ISampleProvider source)
        {
            _source = source ?? throw new ArgumentNullException(nameof(source));
            WaveFormat = source.WaveFormat;
            _filters = new Biquad[5][];
            for (int band = 0; band < 5; band++)
            {
                _filters[band] = new Biquad[WaveFormat.Channels];
                for (int channel = 0; channel < WaveFormat.Channels; channel++)
                    _filters[band][channel] = new Biquad(WaveFormat.SampleRate, Frequencies[band], QValues[band], 0f);
            }
        }

        public WaveFormat WaveFormat { get; private set; }

        public void SetBandGain(int band, float gainDb)
        {
            if (band < 0 || band >= 5) throw new ArgumentOutOfRangeException(nameof(band));
            gainDb = Math.Max(-12f, Math.Min(12f, gainDb));
            lock (_sync)
            {
                for (int channel = 0; channel < WaveFormat.Channels; channel++)
                    _filters[band][channel].SetPeaking(WaveFormat.SampleRate, Frequencies[band], QValues[band], gainDb);
            }
        }

        public void SetPreampPercent(int percent)
        {
            percent = Math.Max(0, Math.Min(200, percent));
            lock (_sync) _preamp = percent / 100f;
        }

        public int Read(float[] buffer, int offset, int count)
        {
            int read = _source.Read(buffer, offset, count);
            if (read <= 0) return read;

            lock (_sync)
            {
                int channels = Math.Max(1, WaveFormat.Channels);
                for (int n = 0; n < read; n++)
                {
                    int channel = n % channels;
                    float sample = buffer[offset + n];
                    for (int band = 0; band < 5; band++)
                        sample = _filters[band][channel].Process(sample);
                    sample *= _preamp;
                    buffer[offset + n] = PeakGuard(sample);
                }
            }
            return read;
        }

        private static float PeakGuard(float sample)
        {
            const float threshold = 0.94f;
            float magnitude = Math.Abs(sample);
            if (magnitude <= threshold) return sample;
            float limited = threshold + (1f - threshold) *
                (1f - (float)Math.Exp(-(magnitude - threshold) / (1f - threshold)));
            return Math.Sign(sample) * Math.Min(0.9995f, limited);
        }

        private sealed class Biquad
        {
            private double _b0, _b1, _b2, _a1, _a2;
            private double _x1, _x2, _y1, _y2;

            public Biquad(int sampleRate, float frequency, float q, float gainDb)
            {
                SetPeaking(sampleRate, frequency, q, gainDb);
            }

            public void SetPeaking(int sampleRate, float frequency, float q, float gainDb)
            {
                double nyquistLimit = Math.Max(20.0, sampleRate * 0.45);
                double f = Math.Max(10.0, Math.Min(frequency, nyquistLimit));
                double w0 = 2.0 * Math.PI * f / sampleRate;
                double cos = Math.Cos(w0);
                double sin = Math.Sin(w0);
                double alpha = sin / (2.0 * Math.Max(0.1, q));
                double a = Math.Pow(10.0, gainDb / 40.0);
                double a0 = 1.0 + alpha / a;
                _b0 = (1.0 + alpha * a) / a0;
                _b1 = (-2.0 * cos) / a0;
                _b2 = (1.0 - alpha * a) / a0;
                _a1 = (-2.0 * cos) / a0;
                _a2 = (1.0 - alpha / a) / a0;
            }

            public float Process(float input)
            {
                double output = _b0 * input + _b1 * _x1 + _b2 * _x2 - _a1 * _y1 - _a2 * _y2;
                _x2 = _x1; _x1 = input;
                _y2 = _y1; _y1 = output;
                return (float)output;
            }
        }
    }
}