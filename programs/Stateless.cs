using System;
using Stateless;

enum State { Off, On, Ringing }
enum Trigger { Power, Call, HangUp }

class Program
{
    static void Main()
    {
        var sm = new StateMachine<State, Trigger>(State.Off);
        sm.Configure(State.Off).Permit(Trigger.Power, State.On);
        sm.Configure(State.On).Permit(Trigger.Call, State.Ringing).Permit(Trigger.Power, State.Off);
        sm.Configure(State.Ringing).Permit(Trigger.HangUp, State.On);
        sm.Fire(Trigger.Power);
        Console.WriteLine(sm.State);
        sm.Fire(Trigger.Call);
        Console.WriteLine(sm.State);
        sm.Fire(Trigger.HangUp);
        Console.WriteLine(sm.State);
        Console.WriteLine(sm.CanFire(Trigger.Call));
    }
}
