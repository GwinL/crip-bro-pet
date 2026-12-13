using System;

enum Activity { Walk, Idle, Daze, Coffee, Yawn, Doze, Wake, Stretch, Phone, Caught, Gaming, Overtime, Flat, Spin, Resign }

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
        new Choice(Activity.Stretch,6,4.5,6),
        new Choice(Activity.Phone,10,8,20),
        new Choice(Activity.Caught,0,2.2,2.6),
        new Choice(Activity.Gaming,10,10,25),
        new Choice(Activity.Overtime,5,12,21),
        new Choice(Activity.Flat,3,9,14,120),
        new Choice(Activity.Spin,2,6,7,180),
        new Choice(Activity.Resign,1,10,11,300)
    };
    readonly Random rng;
    double clock, blinkAt, blinkEnd;
    bool swallowed;
    public bool Won { get; private set; }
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
        Won=kind==Activity.Gaming && rng.Next(100)<30;
        Elapsed=blinkEnd=0;
        blinkAt=1.2+rng.NextDouble()*2;
        Duration=action.Min+rng.NextDouble()*(action.Max-action.Min);
        swallowed=false;
        if (kind>=Activity.Flat) action.Ready=clock+Duration+action.Cooldown;
    }

    int Weight(Choice action)
    {
        if (action.Kind==Current || action.Ready>clock) return 0;
        if (Caffeinated && action.Kind==Activity.Doze) return 2;
        return action.Weight;
    }

    void Next()
    {
        if (Current>=Activity.Flat) {
            Start(Current==Activity.Resign && Weight(options[(int)Activity.Coffee])>0
                ? Activity.Coffee : Activity.Walk);
            return;
        }
        if (Current==Activity.Caught) { Start(Activity.Walk); return; }
        if (Current==Activity.Phone && rng.Next(100)<35) { Start(Activity.Gaming); return; }
        if (Current==Activity.Gaming && rng.Next(100)<40) { Start(Activity.Stretch); return; }
        if (Current==Activity.Gaming && !Won) {
            var reaction=rng.Next(2)==0 ? Activity.Flat : Activity.Spin;
            if (Weight(options[(int)reaction])>0 && rng.Next(100)<40) { Start(reaction); return; }
        }
        if (Current==Activity.Overtime) {
            int roll=rng.Next(100);
            if (roll<40 && Weight(options[(int)Activity.Coffee])>0) { Start(Activity.Coffee); return; }
            if (roll<75) { Start(Activity.Yawn); return; }
            if (roll<85 && Weight(options[(int)Activity.Resign])>0) { Start(Activity.Resign); return; }
        }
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

    // Non-physical interruptions, including future incoming calls, replace the current routine.
    public void Interrupt(Activity next) { Start(next); }

    public int DeviceFrame
    {
        get {
            double p=Progress;
            switch(Current) {
                case Activity.Phone:
                    if (p<.09 || p>.93) return 0;
                    if (p<.17 || p>.85) return 1;
                    return (p>.38 && p<.55 || p>.72 && p<.81) ? 3 : 2;
                case Activity.Caught: return Elapsed<.44 ? 4 : 5;
                case Activity.Gaming:
                    if (Elapsed<1.25) return 0;
                    if (Duration-Elapsed<3) return Won ? 3 : Duration-Elapsed>1.6 ? 4 : 5;
                    return (Elapsed%3.4>2.5 || p>.63) ? 2 : 1;
                case Activity.Overtime:
                    if (p<.09) return 0;
                    if (p<.36) return 1;
                    if (p<.52 || (p>.63 && p<.78)) return 2;
                    if (p<=.63) return 3;
                    return p<.92 ? 4 : 5;
                default: throw new InvalidOperationException();
            }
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
