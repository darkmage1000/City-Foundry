using System;

namespace CityFoundry
{
    internal sealed partial class CityClock
    {
        public bool Paused { get; private set; } = true;
        public int Speed { get; private set; } = 1;
        public double Elapsed { get; private set; }

        public double Hour=>(8 + Elapsed/5) % 24;
        public bool Night=>Hour<6 || Hour>=21;
        public string TimeLabel { get { int minutes=(int)(Hour*60); return $"{minutes/60:00}:{minutes%60:00}"; } }
        public float Darkness
        {
            get
            {
                double h=Hour;
                if (h<5 || h>=21) return 1;
                if (h<8) return (float)((8-h)/3);
                if (h>=18) return (float)((h-18)/3);
                return 0;
            }
        }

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
