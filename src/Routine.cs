using System;

enum Activity { Walk, Idle, Daze, Coffee }

// This clock advances only during autonomous play, never during physics or recovery.
sealed class Routine
{
    sealed class Choice
    {
        public Activity Kind;
        public int Weight;
        public double Min, Max, Cooldown, Ready;
        public Choice(Activity kind, int weight, double min, double max, double cooldown = 0)
        {
            Kind=kind; Weight=weight; Min=min; Max=max; Cooldown=cooldown;
        }
    }

    readonly Choice[] options = {
        new Choice(Activity.Walk,25,10,25),
        new Choice(Activity.Idle,15,5,10),
        new Choice(Activity.Daze,15,5,15),
        new Choice(Activity.Coffee,10,4,8,30)
    };
    readonly Random rng;
    double clock, blinkAt, blinkEnd;
    bool swallowed;
    public Activity Current { get; private set; }
    public double Elapsed { get; private set; }
    public double Duration { get; private set; }
    public int Cups { get; private set; }
    public double Progress { get { return Elapsed / Duration; } }
    public bool Blinking { get { return Elapsed < blinkEnd; } }

    public Routine() : this(new Random()) {}
    internal Routine(Random random)
    {
        rng=random;
        Start(Activity.Walk);
    }

    // In addition to the weighted picker, linked events can start a specific action.
    internal void Start(Activity kind)
    {
        Choice action=options[(int)kind];
        Current=kind;
        Elapsed=blinkEnd=0;
        blinkAt=1.2+rng.NextDouble()*2;
        Duration=action.Min+rng.NextDouble()*(action.Max-action.Min);
        swallowed=false;
    }

    void Next()
    {
        int sum=0;
        foreach(var action in options)
            if (action.Kind!=Current && action.Ready<=clock) sum+=action.Weight;
        int pick=rng.Next(sum);
        foreach(var action in options) {
            if (action.Kind==Current || action.Ready>clock) continue;
            pick-=action.Weight;
            if (pick<0) { Start(action.Kind); return; }
        }
        Start(Activity.Walk);
    }

    // Nine poses share a fixed ground line. Repeat the lift in reverse to set the cup down.
    public int Frame
    {
        get {
            double p=Progress;
            if (Current==Activity.Coffee) {
                if (p<.11 || p>=.89) return 0;
                if (p<.26 || p>=.75) return 6;
                if (p<.4 || p>=.63) return 7;
                return 8;
            }
            if (Current==Activity.Daze) {
                if (p<.09 || p>=.92) return 0;
                if (p<.22 || p>=.85) return 3;
                if (p>=.68 && p<.81) return 5;
                return 4;
            }
            if (Blinking) return 1;
            if (p>.22 && p<.41) return 2;
            if (p>.58 && p<.77) return 3;
            return 0;
        }
    }
    public void Tick(double dt)
    {
        clock+=dt;
        Elapsed+=dt;
        if (Elapsed>=blinkAt) {
            blinkEnd=Elapsed+.14;
            blinkAt=Elapsed+2.2+rng.NextDouble()*3;
        }
        if (Current==Activity.Coffee && !swallowed && Progress>=.54) {
            Cups++;
            swallowed=true;
            var coffee=options[(int)Current];
            coffee.Ready=clock+coffee.Cooldown;
        }
        if (Elapsed>=Duration) Next();
    }
}
