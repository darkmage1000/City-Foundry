using System;

namespace CityFoundry
{
    internal sealed class CityClock
    {
        public bool Paused { get; private set; } = true;
        public int Speed { get; private set; } = 1;
        public double Elapsed { get; private set; }

        public void TogglePause() => Paused = !Paused;

        public void Play(int speed)
        {
            if (speed != 1 && speed != 2 && speed != 4) throw new ArgumentOutOfRangeException(nameof(speed));
            Speed = speed;
            Paused = false;
        }

        public float Advance(float frameSeconds)
        {
            float delta = Paused ? 0 : frameSeconds * Speed;
            Elapsed += delta;
            return delta;
        }
    }
}
