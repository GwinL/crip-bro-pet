using System;
using System.Collections.Generic;
using System.Windows;

enum ActionState { Walk, Held, Air, Down, Rising, Smile }

sealed partial class Motion : Walk
{
    // Position is the window's left edge and height above the work area floor, in DIPs.
    public double Height, Age, VX, VY, Pulse;
    public bool Paused, Pressed;
    public readonly CompanyCall Call=new CompanyCall();
    public readonly Routine Daily = new Routine();
    public double CrutchTime { get; private set; }
    public const double Recovery = 8;
    public ActionState State;
    public bool Dragging { get { return Pressed && State == ActionState.Held; } }
    Point start;
    double originX, originHeight;
    bool hard;
    readonly Queue<Tuple<double, Point>> samples = new Queue<Tuple<double, Point>>();

    void Enter(ActionState state)
    {
        if (state == ActionState.Walk) Daily.Start(Activity.Walk);
        State = state;
        Age = 0;
    }

    public void Press(Point point, double time)
    {
        if (Call.Active) {
            Call.Cancel();
            Daily.Start(Activity.Walk);
        }
        start = point;
        originX = X;
        originHeight = Height;
        Pressed = true;
        samples.Clear();
        samples.Enqueue(Tuple.Create(time,point));
    }

    public void ChangeFloor(double delta) { originHeight+=delta; }

    public void Move(Point point, double time, Rect area)
    {
        if (!Pressed) return;
        Vector delta = point - start;
        if (!Dragging && delta.Length < 5) return;
        if (!Dragging) {
            Enter(ActionState.Held);
            hard = false;
            Pulse = 0;
            VX = VY = 0;
        }
        X = Clamp(originX + delta.X,area.Left,area.Right);
        Height = Clamp(originHeight - delta.Y,0,area.Height);
        while (samples.Count > 0 && time - samples.Peek().Item1 > .11) samples.Dequeue();
        samples.Enqueue(Tuple.Create(time,point));
    }

    public void Release(Point point, double time, Rect area, bool cancel)
    {
        if (!Pressed) return;
        if (!cancel) Move(point,time,area);
        if (Hero!=HeroKind.None) {
            if(Dragging) { Enter(ActionState.Walk); Height=0; }
            else if(!cancel && !Paused) Kit.SwitchSkill();
        } else if (Dragging) {
            var first = samples.Peek();
            double dt = time - first.Item1;
            Vector speed = cancel || dt < .009 ? new Vector() : (point-first.Item2)/dt;
            if (speed.Length < 220) speed = new Vector();
            if (speed.Length > 2150) speed *= 2150 / speed.Length;
            VX = speed.X;
            VY = -speed.Y;
            if (Math.Abs(VX)>80) Direction = Math.Sign(VX);
            Enter(ActionState.Air);
        } else if (!cancel) {
            if (State==ActionState.Walk && CrutchTime<=0 && Daily.Current==Activity.Doze) {
                Daily.Interrupt(Activity.Wake);
            } else if (State==ActionState.Walk && CrutchTime<=0 && Daily.Current==Activity.Phone) {
                Daily.Interrupt(Activity.Caught);
            } else {
                Pulse = .42;
                if (State == ActionState.Walk || State == ActionState.Smile) Enter(ActionState.Smile);
            }
        }
        Pressed = false;
        samples.Clear();
    }

    static double Clamp(double v,double min,double max) { return Math.Max(min,Math.Min(v,max)); }

    public void Tick(double dt, Rect area)
    {
        X = Clamp(X,area.Left,area.Right);
        Height = Clamp(Height,0,area.Height);
        if (Pressed && !Dragging) return;
        Age += dt;
        Pulse = Math.Max(0,Pulse-dt);
        switch (State) {
            case ActionState.Walk:
                if (!Paused) {
                    if(Hero!=HeroKind.None) Kit.Tick(this,dt,area);
                    else if (CrutchTime > 0) {
                        CrutchTime = Math.Max(0, CrutchTime-dt);
                        double cycle = (Recovery-CrutchTime)*2*Math.PI/1.04;
                        Advance(dt*(.50+.32*Math.Sin(cycle)),area.Left,area.Right);
                    } else if (!Call.Advance(this,dt,area)) {
                        Daily.Tick(dt);
                        if (Daily.Current==Activity.Walk) Advance(dt,area.Left,area.Right);
                    }
                }
                break;
            case ActionState.Air:
                // Small substeps keep rebounds consistent even when rendering stalls.
                while (dt > 0 && State == ActionState.Air) {
                    double h = Math.Min(dt,1.0/120);
                    Fly(h,area);
                    dt -= h;
                }
                break;
            case ActionState.Down:
                if (Age >= .92) Enter(ActionState.Rising);
                break;
            case ActionState.Rising:
                if (Age >= .95) Enter(ActionState.Smile);
                break;
            case ActionState.Smile:
                if (Age >= .85) Enter(ActionState.Walk);
                break;
        }
    }

    void Fly(double dt, Rect area)
    {
        X += VX * dt;
        VY -= 2350 * dt;
        Height += VY * dt;
        if (X < area.Left || X > area.Right) {
            hard |= Math.Abs(VX) > 950;
            X = Clamp(X,area.Left,area.Right);
            VX *= -.58;
            Direction = VX >= 0 ? 1 : -1;
        }
        if (Height > area.Height) {
            Height = area.Height;
            VY = -Math.Abs(VY)*.48;
        }
        if (Height > 0 || VY > 0) return;
        Height = 0;
        hard |= VY < -1050 || Math.Abs(VX) > 900;
        if (VY < -320) {
            VY *= -.39;
            VX *= .72;
            return;
        }
        VY = 0;
        VX *= Math.Exp(-8*dt);
        if (Math.Abs(VX) > 45) return;
        VX = 0;
        if (hard) CrutchTime = Recovery;
        Enter(hard ? ActionState.Down : ActionState.Smile);
        Pulse = .32;
    }
}
