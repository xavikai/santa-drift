using Godot;
using System.Linq;

namespace SantaDrift;

public partial class Race
{
    private bool _abilitiesTest,_abilitiesPreview;
    private void RunAbilityChecks()
    {
        if(_abilitiesPreview)
        {
            if(_testStep==0)
            {
                foreach(var rival in Racers.Skip(1)){rival.Finish(1);rival.Visible=false;}
                Player.Reposition(.32f,0);Player.ActivateShield();Player.StoreAbility(HolidayAbility.Cookies);
                Toast("CAIXES SORPRESA · F PER ACTIVAR",5);_testStep++;
            }
            if(_testTime>1.3f)
            {
                GetViewport().GetTexture().GetImage().SavePng(_capturePath);
                GD.Print("ABILITIES VISUAL PASS");GetTree().Quit();
            }
            return;
        }
        if(_testStep!=0)return;
        _testStep++;
        foreach(var rival in Racers.Skip(1))rival.AiSpeed=0;
        var box=MysteryBoxes[0];Player.Reposition(box.Angle,box.Lane);
        Check(box.TryCollect(Player,this)&&Player.Cargo==20&&Player.Ability!=HolidayAbility.None,"mystery box fills separate slot without changing delivery gifts");
        box.Reset();
        Check(!box.TryCollect(Player,this)&&box.Available,"full slot leaves box for another racer");
        Player.ConsumeAbility();
        Check(box.TryCollect(Player,this)&&!box.Available,"empty slot can collect once");
        Player.Reposition(.05f,0);
        box.Tick(7.9f,this);Check(!box.Available,"box remains unavailable before eight seconds");
        box.Tick(.11f,this);Check(box.Available,"box respawns after eight seconds");
        Player.ConsumeAbility();Player.StoreAbility(HolidayAbility.Snowball);
        Paused=true;Check(!UseAbility(Player)&&Player.Ability==HolidayAbility.Snowball,"pause prevents item consumption");Paused=false;
        Countdown=2;Check(!UseAbility(Player),"countdown prevents ability use");Countdown=0;
        Player.Stun=1;Check(!UseAbility(Player),"stunned racer keeps held ability");Player.Stun=0;
        Player.TakeGifts(20);
        using(var key=new InputEventKey {PhysicalKeycode=Key.F,Pressed=true})_UnhandledInput(key);
        Check(Player.Ability==HolidayAbility.None&&Player.Cargo==0&&_gifts.Count==1&&_gifts[0].IsSnowball,"F launches snowball even with zero delivery gifts");
        if(_testFailed)return;
        var target=Racers[1];target.Reposition(.05f,0);target.Position=Player.Position+Player.AimDirection*8;
        int supply=Pickups.Count;
        Check(!_gifts[0].Tick(.15f,this)&&target.Stun>0&&target.Cargo==20&&Pickups.Count==supply,"swept snowball impact stops rival without dropping delivery gifts");
        _gifts[0].QueueFree();_gifts.Clear();
        target.Invulnerability=target.Stun=0;target.StoreAbility(HolidayAbility.Shield);
        Check(UseAbility(target)&&target.ShieldTime==6,"rivals activate held shield");
        Check(!GiftImpact(target,Player)&&target.ShieldTime==0&&target.Cargo==20&&target.Stun==0,"shield absorbs delivery projectile with no cargo loss or stun");
        Check(GiftImpact(target,Player)&&target.Cargo==17&&Pickups.Count==supply+3,"next delivery projectile still drops three collectible gifts");
        target.Invulnerability=target.Stun=0;target.ActivateShield();
        Check(!SnowballImpact(target,Player)&&target.ShieldTime==0&&target.Cargo==17,"shield also absorbs a snowball");
        Player.StoreAbility(HolidayAbility.Cookies);Check(UseAbility(Player)&&Player.CookieTime==2.5f&&Player.Cargo==0,"cookies activate turbo without delivery ammunition");
        for(int i=0;i<240;i++)Player.Tick(1f/120,this,true);
        Check(Player.Speed>38&&Player.CookieTime>0,"cookies accelerate team beyond normal speed");
        for(int i=0;i<72;i++)Player.Tick(1f/120,this,true);
        Check(Player.CookieTime==0,"cookie turbo expires");
        Player.ActivateShield();for(int i=0;i<721;i++)Player.Tick(1f/120,this,true);
        Check(Player.ShieldTime==0,"shield expires without a hit");
        Player.StoreAbility(HolidayAbility.Snowball);Player.Finish(30);
        Check(!UseAbility(Player)&&Player.DeliveredGifts==0,"finished racer cannot activate items or change delivered score");
        Reset();
        Check(Racers.All(r=>r.Cargo==20&&r.Ability==HolidayAbility.None&&r.ShieldTime==0&&r.CookieTime==0)&&MysteryBoxes.All(b=>b.Available)&&Pickups.Count==39,"restart clears abilities and restores independent supplies");
        GD.Print(_testFailed?"ABILITIES FAIL":"ABILITIES PASS");GetTree().Quit(_testFailed?4:0);
    }
}
