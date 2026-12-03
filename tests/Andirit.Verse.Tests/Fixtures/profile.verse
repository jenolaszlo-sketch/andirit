# Independently authored structural fixture.
using { /Lab.example/Devices }

Arena<public> := module:
    Counter := class:
        var Total:int = 0
        Tick<public>(
            Count:int,
            Owner:Lab.Player
        )<transacts>:void =
            Route.Ping("🎮", Next(1), Owner.State)
            Route.Ping("again")
    ScoreView := interface:
        Read(Value:int):int

Prize := struct { Label:string }
Status := enum { Ready }
Trigger():void = Arena.Launch()
