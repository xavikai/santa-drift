// Migrated from Scripts/WinterSounds.cs; Unity bridge in Port/.
using Godot;
using System;
using System.Collections.Generic;

namespace SantaDrift {

// Original PCM synthesis: bells, sleigh jingles, soft noise and a winter melody.
// All samples are generated once, never in the audio callback.
public static class WinterSounds
{
    public const int Rate=22050;
    public static readonly Dictionary<string,AudioStreamWav> Clips=new();
    private static double Bell(double t,double f)
    {
        if(t<0||t>1)return 0;
        double attack=Math.Min(1,t/.006);
        return attack*(Math.Sin((Math.PI*2)*f*t)*Math.Exp(-t*7)+.32*Math.Sin((Math.PI*2)*f*2.76*t)*Math.Exp(-t*13)+.12*Math.Sin((Math.PI*2)*f*4.08*t)*Math.Exp(-t*19));
    }
    public static AudioStreamWav Make(float seconds,Func<double,double> sample,bool loop=false)
    {
        int count=(int)(seconds*Rate);var data=new byte[count*2];
        for(int i=0;i<count;i++)
        {
            double edge=Math.Min(1,Math.Min(i,count-1-i)/(Rate*.008));
            short value=(short)(Math.Clamp(sample((double)i/Rate)*edge,-.92,.92)*32767);
            data[2*i]=(byte)(value&255);data[2*i+1]=(byte)((value>>8)&255);
        }
        return new AudioStreamWav {Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=Rate,Stereo=false,Data=data,LoopMode=loop?AudioStreamWav.LoopModeEnum.Forward:AudioStreamWav.LoopModeEnum.Disabled,LoopBegin=0,LoopEnd=count-1};
    }
    private static AudioStreamWav Chime(double[] notes,float step=.1f)
        =>Make((float)(notes.Length*step+.65),t=>{double v=0;for(int i=0;i<notes.Length;i++)v+=Bell(t-i*step,notes[i])*.23;return v;});
    public static void Prepare()
    {
        if(Clips.Count>0)return;
        Clips["tier1"]=Chime(new[]{784d,1046.5});
        Clips["tier2"]=Chime(new[]{987.8,1318.5,1568});
        Clips["tier3"]=Chime(new[]{1046.5,1318.5,1568,2093});
        Clips["pickup"]=Chime(new[]{1174.7,1568d},.07f);
        Clips["go"]=Chime(new[]{523.25,659.25,784,1046.5},.07f);
        Clips["finish"]=Chime(new[]{784d,659.25,1046.5,1318.5,1568},.14f);
        Clips["count"]=Chime(new[]{659.25},.05f);
        var rng=new Random(221225);double filtered=0;
        Clips["glide"]=Make(1.6f,t=>{double n=rng.NextDouble()*2-1;filtered=.87*filtered+.13*n;return (.5*n+.5*filtered)*.22;},true);
        Clips["boost"]=Make(.65f,t=>(rng.NextDouble()*2-1)*.22*Math.Sin(Math.PI*Math.Min(1,t/.65))+Bell(t,1046.5)*.15);
        Clips["land"]=Make(.32f,t=>((rng.NextDouble()*2-1)*.25+Math.Sin((Math.PI*2)*105*t)*.3)*Math.Exp(-t*15));
        Clips["hit"]=Make(.4f,t=>((rng.NextDouble()*2-1)*.3*Math.Exp(-t*16)+Bell(t,330)*.12));
        Clips["throw"]=Make(.23f,t=>(rng.NextDouble()*2-1)*.15*Math.Sin(Math.PI*t/.23)+Bell(t,1396.9)*.1);
        // Contenidor de subministrament, relíquia, mina i paquet de cèl·lules.
        Clips["tio"]=Make(.9f,t=>{double v=0;for(int k=0;k<2;k++){double u=t-k*.14;if(u>=0)v+=Math.Sin((Math.PI*2)*(220+k*40)*u)*Math.Exp(-u*20)*.35+(rng.NextDouble()*2-1)*Math.Exp(-u*45)*.3;}return v+Bell(t-.32,1046.5)*.16+Bell(t-.4,1568)*.16;});
        Clips["caganer"]=Chime(new[]{784d,987.8,1174.7,1568,1174.7,1568,2093},.09f);
        Clips["coal"]=Make(.5f,t=>((rng.NextDouble()*2-1)*.35*Math.Exp(-t*10)+Math.Sin((Math.PI*2)*70*t)*.35*Math.Exp(-t*8)));
        Clips["reis"]=Chime(new[]{523.25,659.25,784,1046.5,1318.5},.12f);
        // Brunzit dels motors (la clau "bells" es manté: FestiveAudio en canvia el to amb la velocitat).
        double hum=0;
        Clips["bells"]=Make(1.0f,t=>{double f=90;double saw=2*((t*f)%1)-1;double saw2=2*((t*f*1.503)%1)-1;double n=rng.NextDouble()*2-1;hum=.92*hum+.08*n;return (saw*.18+saw2*.1+hum*.5)*(.85+.15*Math.Sin((Math.PI*2)*7*t));},true);
        // Ritme de sintetitzador compost per a Dust Runners: arpegi menor i baix pulsant.
        int[] arp={0,3,7,12,10,7,3,7,0,3,8,12,10,8,3,8};
        Clips["music"]=Make(6.4f,t=>{
            int step=(int)(t/.2);double local=t-step*.2;
            int chord=step<16?0:-4;double f=220*Math.Pow(2,(arp[step%16]+chord)/12d);
            double square=Math.Sign(Math.Sin((Math.PI*2)*f*local))*Math.Exp(-local*14)*.07;
            int beat=(int)(t/.4);double lb=t-beat*.4;double bassF=55*Math.Pow(2,(beat<8?0:-4)/12d);
            double bass=Math.Sin((Math.PI*2)*bassF*lb)*Math.Exp(-lb*6)*.16;
            double kick=Math.Sin((Math.PI*2)*(60+90*Math.Exp(-lb*30))*lb)*Math.Exp(-lb*18)*.18;
            return square+bass+kick;
        },true);
    }
}

}
