using NAudio.Wave;

namespace StudyControl3
{
    internal sealed class LoopingAudioPlayer : IDisposable
    {
        private readonly object syncRoot = new();
        private WaveOutEvent? output;
        private AudioFileReader? reader;
        private LoopingWaveStream? loopingStream;
        private string? playingPath;
        private int playbackGeneration;
        private int volumePercent = 25;

        public event Action<Exception>? PlaybackFailed;

        public int VolumePercent
        {
            get
            {
                lock (syncRoot)
                {
                    return volumePercent;
                }
            }
            set
            {
                lock (syncRoot)
                {
                    volumePercent = Math.Clamp(value, 0, 100);
                    if (reader is not null)
                    {
                        reader.Volume = volumePercent / 100f;
                    }
                }
            }
        }

        public bool IsPlaying(string path)
        {
            lock (syncRoot)
            {
                return output is not null && string.Equals(playingPath, path, StringComparison.OrdinalIgnoreCase);
            }
        }

        public void PlayLooping(string path)
        {
            if (IsPlaying(path))
            {
                return;
            }

            Stop();
            var currentReader = new AudioFileReader(path);
            var currentOutput = new WaveOutEvent();
            var currentLoopingStream = new LoopingWaveStream(currentReader);
            var playbackStarted = false;
            try
            {
                currentOutput.Init(currentLoopingStream);
                var generation = Interlocked.Increment(ref playbackGeneration);
                lock (syncRoot)
                {
                    currentReader.Volume = volumePercent / 100f;
                    reader = currentReader;
                    output = currentOutput;
                    loopingStream = currentLoopingStream;
                    playingPath = path;
                }

                currentOutput.PlaybackStopped += (_, eventArgs) =>
                {
                    if (eventArgs.Exception is not null && generation == Volatile.Read(ref playbackGeneration))
                    {
                        PlaybackFailed?.Invoke(eventArgs.Exception);
                    }
                };
                currentOutput.Play();
                playbackStarted = true;
            }
            finally
            {
                if (!playbackStarted)
                {
                    currentOutput.Dispose();
                    currentLoopingStream.Dispose();
                    currentReader.Dispose();
                    lock (syncRoot)
                    {
                        if (ReferenceEquals(output, currentOutput))
                        {
                            output = null;
                            reader = null;
                            loopingStream = null;
                            playingPath = null;
                        }
                    }
                }
            }
        }

        public void Stop()
        {
            Interlocked.Increment(ref playbackGeneration);
            WaveOutEvent? currentOutput;
            AudioFileReader? currentReader;
            LoopingWaveStream? currentLoopingStream;
            lock (syncRoot)
            {
                currentOutput = output;
                currentReader = reader;
                currentLoopingStream = loopingStream;
                output = null;
                reader = null;
                loopingStream = null;
                playingPath = null;
            }

            currentOutput?.Stop();
            currentOutput?.Dispose();
            currentLoopingStream?.Dispose();
            currentReader?.Dispose();
        }

        public void Dispose() => Stop();

        private sealed class LoopingWaveStream : WaveStream
        {
            private readonly WaveStream source;

            public LoopingWaveStream(WaveStream source)
            {
                this.source = source;
            }

            public override WaveFormat WaveFormat => source.WaveFormat;
            public override long Length => source.Length;

            public override long Position
            {
                get => source.Position;
                set => source.Position = value;
            }

            public override int Read(byte[] buffer, int offset, int count)
            {
                var totalBytesRead = 0;
                while (totalBytesRead < count)
                {
                    var bytesRead = source.Read(buffer, offset + totalBytesRead, count - totalBytesRead);
                    if (bytesRead > 0)
                    {
                        totalBytesRead += bytesRead;
                        continue;
                    }

                    if (source.Length == 0)
                    {
                        break;
                    }

                    source.Position = 0;
                    bytesRead = source.Read(buffer, offset + totalBytesRead, count - totalBytesRead);
                    if (bytesRead <= 0)
                    {
                        break;
                    }

                    totalBytesRead += bytesRead;
                }

                return totalBytesRead;
            }
        }
    }
}
