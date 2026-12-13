using System;
using System.Windows;

enum CallPhase { None, Leaving, Away, Returning, Searching, Answering, Deflated }

sealed class CompanyCall
{
    readonly Random random=new Random();
    public CallPhase Phase { get; private set; }
    public bool Active { get { return Phase!=CallPhase.None; } }
    public double Time { get; private set; }
    public double Offset { get; private set; }
    public double Wait { get; private set; }
    public Activity Interrupted { get; private set; }
    public int RingSeconds=12;
    public event Action<bool> Ring;
    double awayTime;
    int side;
    bool ringing;

    public CompanyCall() { Schedule(); }
    void Schedule() { Wait=1800+random.NextDouble()*900; }
    void Set(CallPhase phase) { Phase=phase; Time=0; }
    void Sound(bool on)
    {
        if (ringing==on) return;
        ringing=on;
        if (Ring!=null) Ring(on);
    }
    public void Cancel()
    {
        Sound(false);
        Offset=0;
        Set(CallPhase.None);
    }
    public void Begin(Motion m,Rect area,bool leaving)
    {
        Cancel();
        Schedule();
        Interrupted=m.Daily.Current;
        side=m.X<(area.Left+area.Right)/2 ? -1 : 1;
        awayTime=3+random.NextDouble()*2;
        Set(leaving ? CallPhase.Leaving : CallPhase.Searching);
        if(!leaving) Sound(true);
    }
    public bool Advance(Motion m,double dt,Rect area)
    {
        if(!Active) {
            Wait-=dt;
            if(Wait>0) return false;
            Begin(m,area,random.Next(4)==0);
        }
        Time+=dt;
        double edge=side<0 ? area.Left : area.Right;
        switch(Phase) {
            case CallPhase.Leaving:
                if(Time<2.5) break;
                m.Direction=side;
                // Move the artwork inside a clipped edge window, never onto another monitor.
                double step=dt*510;
                double travel=Math.Min(Math.Abs(edge-m.X),step);
                m.X+=side*travel;
                Offset+=side*(step-travel);
                if(Math.Abs(Offset)>=196) { Offset=side*196; Set(CallPhase.Away); }
                break;
            case CallPhase.Away:
                if(Time>=awayTime) {
                    Set(CallPhase.Returning);
                    m.Direction=-side;
                    Sound(true);
                }
                break;
            case CallPhase.Returning:
                if(Time>.8) {
                    Offset=side*Math.Max(0,196-(Time-.8)*85);
                    if(Offset==0) m.X=Math.Max(area.Left,Math.Min(area.Right,m.X-side*65*dt));
                }
                if(Time>=RingSeconds) { Sound(false); Set(CallPhase.Deflated); }
                break;
            case CallPhase.Searching:
                if(Time>=RingSeconds) { Sound(false); Set(CallPhase.Answering); }
                break;
            case CallPhase.Answering:
                if(Time>=6) Set(CallPhase.Deflated);
                break;
            case CallPhase.Deflated:
                if(Time>=4) {
                    Cancel();
                    m.Daily.Interrupt(Activity.Overtime);
                    Schedule();
                }
                break;
        }
        return true;
    }

    // 0..8 are the phone sheet. 9..17 are the exit and interruption sheet.
    public int Frame
    {
        get {
            switch(Phase) {
                case CallPhase.Leaving: return Time<1.4 ? 9 : Time<2.5 ? 10 : 11+(int)(Time*9)%2;
                case CallPhase.Away: return -1;
                case CallPhase.Returning: return 13+(int)(Time*3.6)%2;
                case CallPhase.Searching:
                    double t=12*Time/RingSeconds;
                    if(t<2) {
                        if(Interrupted==Activity.Gaming) return 15;
                        if(Interrupted==Activity.Doze) return 16;
                        if(Interrupted==Activity.Coffee) return 17;
                        return 0;
                    }
                    if(t<5) return 1+(int)(t*2)%2;
                    if(t<8) return 3;
                    return t<10 ? 4 : 5;
                case CallPhase.Answering: return Time%1.25>.76 ? 7 : 6;
                case CallPhase.Deflated: return 8;
                default: return -1;
            }
        }
    }
}
