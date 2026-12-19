using System;
using System.Windows;

enum HeroKind { None, Alchemist }
enum Skill { Q, W, E, R }

// One kit owns its own timing. Passive abilities and form changes can live
// here later without adding them to the daily activity scheduler.
sealed class Alchemist
{
    public static readonly string[] Labels={"Q    劇毒蹤跡","W    強力粘膠","E    過肩摔","R    瘋狂藥劑"};
    static readonly double[] Seconds={7.2,3.6,3.1,5.8};
    readonly Random random=new Random();
    readonly Motion actor;
    public Alchemist(Motion motion) { actor=motion; }
    public bool Sticky { get; private set; }
    public Skill Active { get; private set; }
    public double Time { get; private set; }
    public double Duration { get { return Seconds[(int)Active]; } }
    public bool Walking { get { return Active==Skill.Q || (Active==Skill.R && Time>=2.15); } }
    public bool Surge { get { return Active==Skill.R && Time>=1.72; } }
    public int Frame {
        get {
            switch(Active) {
                case Skill.Q: return (int)(actor.Phase*8)%8;
                case Skill.W: return Time<.23?0:Time<.54?1:Time<.91?2:Time<1.48?3:Time<1.91?4:5;
                case Skill.E: return Time<.25?0:Time<.55?1:Time<.79?2:Time<1.01?3:Time<1.22?4:Time<1.65?5:Time<2.42?6:7;
                default: return Time<.19?0:Time<.45?1:Time<.65?2:Time<.92?3:Time<1.24?4:
                    Time<1.46?5:Time<1.72?6:Time<2.15?7:8+(int)(actor.Phase*8)%8;
            }
        }
    }
    public void Cast(Skill skill)
    {
        Sticky=skill==Skill.E && Active==Skill.W && Time>=1.56;
        if(Sticky) actor.Direction*=-1;
        Active=skill;
        Time=0;
    }
    internal static Skill AutoSkill(int roll)
    {
        return roll<70 ? Skill.Q : roll<80 ? Skill.W : roll<90 ? Skill.E : Skill.R;
    }
    // Manual clicks always change skills, even during a long automatic Q streak.
    public void SwitchSkill() { Cast((Skill)(((int)Active+random.Next(1,4))%4)); }
    public void Tick(Motion m,double dt,Rect area)
    {
        Time+=dt;
        if(Time>=Duration) Cast(AutoSkill(random.Next(100)));
        if(Walking) m.Advance(dt*(Active==Skill.R?2.55:1.72),area.Left,area.Right);
    }
}

sealed partial class Motion
{
    public readonly Alchemist Kit;
    public Motion() { Kit=new Alchemist(this); }
    public HeroKind Hero { get; private set; }
    public void SelectHero(HeroKind hero)
    {
        Call.Cancel();
        Pressed=hard=false;
        samples.Clear();
        VX=VY=Height=Pulse=CrutchTime=0;
        Enter(ActionState.Walk);
        Hero=hero;
        Kit.Cast(Skill.Q);
    }
}
