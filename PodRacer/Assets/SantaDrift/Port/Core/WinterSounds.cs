// Migrated from Scripts/WinterSounds.cs; Unity bridge in Port/.
using SantaDrift.Engine;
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
        // Nadal català: cops de bastó al tió, fanfara del caganer, carbó i Reis.
        Clips["tio"]=Make(.9f,t=>{double v=0;for(int k=0;k<3;k++){double u=t-k*.12;if(u>=0)v+=Math.Sin((Math.PI*2)*(140-k*12)*u)*Math.Exp(-u*28)*.45+(rng.NextDouble()*2-1)*Math.Exp(-u*60)*.25;}return v+Bell(t-.38,1318.5)*.16+Bell(t-.46,1568)*.16+Bell(t-.54,2093)*.14;});
        Clips["caganer"]=Chime(new[]{784d,987.8,1174.7,1568,1174.7,1568,2093},.09f);
        Clips["coal"]=Make(.5f,t=>((rng.NextDouble()*2-1)*.35*Math.Exp(-t*10)+Math.Sin((Math.PI*2)*70*t)*.35*Math.Exp(-t*8)));
        Clips["reis"]=Chime(new[]{523.25,659.25,784,1046.5,1318.5},.12f);
        Clips["bells"]=Make(1.2f,t=>{double v=0;for(int i=0;i<6;i++)v+=Bell(t-i*.2,1760+(i%3)*310)*.12;return v;},true);
        // A newly composed 16-note motif, with a simple tonic/subdominant bass.
        int[] melody={0,7,4,12,9,7,4,2,5,9,12,7,4,2,7,0};
        Clips["music"]=Make(6.4f,t=>{
            int beat=(int)(t/.4);double local=t-beat*.4;
            double f=523.251*Math.Pow(2,melody[beat%16]/12d);
            double v=Bell(local,f)*.18;
            if(beat>0)v+=Bell(local+.4,523.251*Math.Pow(2,melody[(beat-1)%16]/12d))*.18;
            int chord=beat<8?0:5;double bass=130.813*Math.Pow(2,chord/12d);
            return v+Math.Sin((Math.PI*2)*bass*local)*Math.Exp(-local*9)*.045;
        },true);
    }
}

}
