using System;

enum Activity { Walk, Idle, Daze, Coffee, Yawn, Doze, Wake, Stretch }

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
        new Choice(Activity.Coffee,10,4,8,30),
        new Choice(Activity.Yawn,8,3.8,5.2),
        new Choice(Activity.Doze,10,10,25),
        new Choice(Activity.Wake,0,3.1,3.6),
        new Choice(Activity.Stretch,6,4.5,6)
    };
    readonly Random rng;
    double clock, blinkAt, blinkEnd;
    bool swallowed;
    double alertUntil;
    public bool Caffeinated { get { return clock<alertUntil; } }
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

    int Weight(Choice action)
    {
        if (action.Kind==Current || action.Ready>clock) return 0;
        if (Caffeinated && action.Kind==Activity.Doze) return 2;
        return action.Weight;
    }

    void Next()
    {
        if (Current==Activity.Doze) {
            Start(rng.Next(100)<70 ? Activity.Wake : Activity.Stretch);
            return;
        }
        if (Current==Activity.Yawn && rng.Next(100)<(Caffeinated ? 10 : 60)) {
            Start(Activity.Doze);
            return;
        }
        if (Current==Activity.Wake) {
            if (Weight(options[(int)Activity.Coffee])>0 && rng.Next(100)<65)
                Start(Activity.Coffee);
            else Start(Activity.Walk);
            return;
        }
        int sum=0;
        foreach(var action in options) sum+=Weight(action);
        int pick=rng.Next(sum);
        foreach(var action in options) {
            pick-=Weight(action);
            if (pick<0) { Start(action.Kind); return; }
        }
    }

    public int FatigueFrame
    {
        get {
            double p=Progress;
            switch(Current) {
                case Activity.Yawn: return p<.2 ? 0 : p<.48 ? 1 : p<.78 ? 2 : 3;
                case Activity.Doze:
                    if (Elapsed<.45) return 0;
                    return (Duration-Elapsed<.24 || Nod>.74) ? 5 : 4;
                case Activity.Wake: return Elapsed<.78 ? 6 : 7;
                case Activity.Stretch: return p<.18 ? 8 : p<.43 ? 9 : p<.76 ? 10 : p<.86 ? 9 : 11;
                default: throw new InvalidOperationException();
            }
        }
    }
    public double Nod { get { return .5-.5*Math.Cos(Elapsed*2*Math.PI/3.4); } }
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
            if (Current==Activity.Wake) return 0;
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
            alertUntil=clock+45;
            swallowed=true;
            var coffee=options[(int)Current];
            coffee.Ready=clock+coffee.Cooldown;
        }
        if (Elapsed>=Duration) Next();
    }
}
