using UnityEngine;

namespace CityFoundry
{
    // Local synthesis keeps the game independent of external music or sample files.
    internal sealed class CitySound
    {
        const int Rate=22050;
        const string Preference="Foundry.Soundscape";
        static readonly string[] Modes={"Off","Ambience","Music + ambience"};
        static CitySound current;
        readonly AudioSource tide,music,click;
        readonly AudioClip tick;
        int mode;
        public static string Label=>"Sound    /    "+Modes[Level];
        public static int Level=>current?.mode??Mathf.Clamp(PlayerPrefs.GetInt(Preference,0),0,2);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()=>current=null;

        static AudioClip Clip(string name,float[] samples)
        {
            var clip=AudioClip.Create(name,samples.Length,1,Rate,false);
            clip.SetData(samples,0);
            return clip;
        }
        CitySound(int level)
        {
            var root=new GameObject("Foundry sound");
            Object.DontDestroyOnLoad(root);

            AudioSource Channel()
            {
                var source=root.AddComponent<AudioSource>();
                source.playOnAwake=false; source.spatialBlend=0;
                return source;
            }
            click=Channel(); music=Channel(); tide=Channel();
            var data=new float[Rate/14];
            Note(data,0,.06f,74,.095f,.003f);
            tick=Clip("Ceramic tap",data);
            tide.volume=0; music.volume=0;
            tide.loop=music.loop=true;
            tide.clip=Clip("Breakwater",Surf());
            Apply(level);
        }
        void Apply(int level)
        {
            mode=level;
            if (mode==0) { tide.Pause(); music.Pause(); return; }
            if (tide.timeSamples==0) tide.Play(); else tide.UnPause();
            if (mode==1) { music.Pause(); return; }
            if (!music.clip) music.clip=Clip("Evening ferry",Score());
            if (music.timeSamples==0) music.Play(); else music.UnPause();
        }
        public static void Cycle()
        {
            int level=(Level+1)%Modes.Length;
            if (current==null) current=new CitySound(level);
            else current.Apply(level);
            PlayerPrefs.SetInt(Preference,level);
            PlayerPrefs.Save();
            Tap();
        }
        public static void Tap()
        {
            if (current!=null && current.mode!=0) current.click.PlayOneShot(current.tick,.48f);
        }
        public static void Start()
        {
            if (current==null && Level!=0) current=new CitySound(Level);
        }
        public static void Mix(float x,float z,CoastalWeather weather,bool night)
        {
            if (current==null || current.mode==0) return;
            float coast=Mathf.InverseLerp(65,0,Waterfront.BankX(z)-x);
            float rain=weather.Kind==WeatherKind.Storm?1:weather.Kind==WeatherKind.Showers?.6f:0;
            float delta=Time.unscaledDeltaTime;
            current.tide.volume=Mathf.MoveTowards(current.tide.volume,.07f+coast*.21f+rain*.19f,delta*.14f);
            current.tide.pitch=Mathf.MoveTowards(current.tide.pitch,.87f+rain*.68f,delta*.21f);
            current.music.volume=Mathf.MoveTowards(current.music.volume,night?.25f:.36f,delta*.16f);
        }
        internal static float[] Surf()
        {
            var samples=new float[Rate*14];
            var rng=new System.Random(1031);
            float bass=0,air=0;
            for (int i=0;i<samples.Length;i++)
            {
                float noise=(float)(rng.NextDouble()*2-1);
                bass+=.052f*(noise-bass); air+=.32f*(noise-air);
                float t=i*(Mathf.PI*2/samples.Length);
                float wave=.46f+.19f*Mathf.Sin(t*3)+.17f*Mathf.Sin(t*5);
                samples[i]=(.55f*bass+.26f*air)*wave*Mathf.Clamp01(Mathf.Min(i,samples.Length-1-i)/900f);
            }
            return samples;
        }
        static void Note(float[] samples,float at,float length,int key,float gain,float attack)
        {
            float rate=Mathf.Pow(2,(key-69)/12f)*440*2*Mathf.PI/Rate;
            int start=Mathf.RoundToInt(at*Rate),n=Mathf.RoundToInt(length*Rate);
            for (int j=0;j<n;j++)
            {
                float tail=1-j/(float)n;
                float v=gain*tail*tail*Mathf.Min(1,j/(attack*Rate));
                float phase=j*rate;
                samples[(start+j)%samples.Length]+=v*(Mathf.Sin(phase)+.22f*tail*Mathf.Sin(phase*2.002f)+.08f*tail*Mathf.Sin(phase*3.005f));
            }
        }
        internal static float[] Score()
        {
            // Two 8-bar phrases in D. Sustain across the loop point.
            int[,] chords={
                {38,57,61,66,69,76,73},{42,57,61,64,68,73,69},{43,59,62,66,74,69,66},{45,57,62,64,71,69,64},
                {47,54,62,66,69,73,74},{42,57,61,64,73,69,68},{40,55,59,66,71,66,64},{45,55,61,64,69,76,73}};
            var samples=new float[Rate*64];
            for (int bar=0;bar<16;bar++)
            {
                int row=bar%8;
                float t=bar*4;
                Note(samples,t,5.5f,chords[row,0],.13f,.17f);
                for (int i=1;i<4;i++) Note(samples,t+i*.09f,5.6f,chords[row,i],.062f,.32f);
                if (bar==7 || bar==15) continue;
                for (int i=0;i<3;i++)
                {
                    int key=chords[row,bar<8?4+i:6-i];
                    float beat=t+(i==0?.35f:i==1?1.85f:2.57f);
                    Note(samples,beat,3.4f,key,.093f,.012f);
                    Note(samples,beat+.43f,2.2f,key,.021f,.044f);
                }
            }
            return samples;
        }
    }
}
