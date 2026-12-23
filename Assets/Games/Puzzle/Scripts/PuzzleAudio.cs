using UnityEngine;

namespace Semicolon.Games.Puzzle
{
    public sealed class PuzzleAudio : MonoBehaviour
    {
        const int Rate=16000;
        [Range(0,1)] public float music=.32f, effects=.5f;
        PuzzleManager game;
        AudioSource engine, pad, pulse, cues;
        AudioClip click, release, connected, fault, arrival, abort;
        int seed, revision, mistakes, solved;
        bool unlocked, breaker, practiceEnd, sync;
        PuzzleResult result;
        float duckUntil;

        AudioSource Channel(AudioClip clip=null)
        {
            var source=gameObject.AddComponent<AudioSource>();
            source.playOnAwake=false;
            source.spatialBlend=0;
            if(clip)
            {
                source.clip=clip;
                source.loop=true;
                source.volume=0;
                source.Play();
            }
            return source;
        }

        static AudioClip Clip(string name,float[] samples)
        {
            var clip=AudioClip.Create(name,samples.Length,1,Rate,false);
            clip.SetData(samples,0);
            return clip;
        }

        // A soft attack and a slightly detuned overtone keep the notes below speech.
        static void Note(float[] data,float start,float duration,float hz,float gain)
        {
            int count=(int)(duration*Rate),offset=(int)(start*Rate);
            float step=2*Mathf.PI*hz/Rate;
            for(int i=0;i<count;i++)
            {
                float u=i/(float)count;
                float envelope=Mathf.Min(1,u*32)*(1-u)*(1-u);
                float p=step*i;
                data[(offset+i)%data.Length]+=gain*envelope*(Mathf.Sin(p)+.18f*Mathf.Sin(p*2.003f));
            }
        }

        static AudioClip Phrase(string name,float spacing,float length,params float[] notes)
        {
            var data=new float[Mathf.CeilToInt(Rate*(spacing*notes.Length+length))];
            for(int i=0;i<notes.Length;i++)Note(data,i*spacing,length,notes[i],.32f);
            return Clip(name,data);
        }

        void Awake()
        {
            game=GetComponent<PuzzleManager>();
            var hum=new float[Rate*4];
            for(int i=0;i<hum.Length;i++)
            {
                float p=2*Mathf.PI*i/Rate;
                hum[i]=.32f*Mathf.Sin(55*p)+.14f*Mathf.Sin(110.25f*p)+.065f*Mathf.Sin(165*p);
            }
            engine=Channel(Clip("Reactor",hum));
            var bed=new float[Rate*16];
            var rhythm=new float[bed.Length];
            float[] roots={110,87.31f,130.81f,98};
            float[] upper={329.63f,261.63f,392,293.66f};
            float[] motif={440,329.63f,493.88f,523.25f,392,293.66f,329.63f,246.94f};
            for(int bar=0;bar<4;bar++)
            {
                float t=bar*4;
                Note(bed,t,6,roots[bar],.32f);
                Note(bed,t+.12f,5,upper[bar],.13f);
                Note(bed,t+1,3,motif[bar*2],.11f);
                Note(bed,t+2.5f,2.8f,motif[bar*2+1],.095f);
                for(int i=0;i<8;i++)
                {
                    Note(rhythm,t+i*.5f,.43f,roots[bar],i%2==0?.39f:.2f);
                    if(i%3==0)Note(rhythm,t+i*.5f+.25f,.24f,upper[bar],.12f);
                }
            }
            pad=Channel(Clip("Transit",bed));
            pulse=Channel(Clip("Closing window",rhythm));
            cues=Channel();
            click=Phrase("Contact",.04f,.115f,660,880);
            release=Phrase("Breaker release",.07f,.19f,392,196);
            connected=Phrase("Link restored",.105f,.54f,440,659.26f,880);
            fault=Phrase("Rejected",.135f,.29f,233.08f,174.61f);
            arrival=Phrase("Lunar approach",.64f,3.4f,220,329.63f,440,493.88f,554.37f,659.26f,554.37f,440,329.63f,440);
            abort=Phrase("Drifting",.86f,3.6f,220,164.81f,146.83f,130.81f,110,82.41f);
        }

        void Cue(AudioClip clip)
        {
            cues.PlayOneShot(clip,effects);
            duckUntil=Time.unscaledTime+.5f;
        }

        void LateUpdate()
        {
            if(!game.IsSpawned)
            {
                engine.volume=pad.volume=pulse.volume=0;
                cues.Stop();
                return;
            }
            bool running=game.Running.Value;
            bool mission=running && !game.Practice.Value;
            bool ending=game.Result.Value!=PuzzleResult.None;
            if(result!=game.Result.Value)
            {
                result=game.Result.Value;
                cues.Stop();
                if(ending)Cue(result==PuzzleResult.Won?arrival:abort);
            }
            else if(running && seed==game.Seed.Value && (game.IsHost || game.Mission!=2 || game.FinalSync))
            {
                if(game.Mistakes.Value>mistakes)Cue(fault);
                else if(game.Solved.Value>solved || (!practiceEnd && game.PracticeComplete) || (!sync && game.FinalSync))Cue(connected);
                else if(breaker!=game.BreakerHeld.Value)Cue(breaker?release:click);
                else if((!unlocked && game.Unlocked.Value) || revision!=game.Revision.Value)Cue(click);
            }
            seed=game.Seed.Value;
            revision=game.Revision.Value;
            mistakes=game.Mistakes.Value;
            solved=game.Solved.Value;
            breaker=game.BreakerHeld.Value;
            practiceEnd=game.PracticeComplete;
            sync=game.FinalSync;
            unlocked=game.Unlocked.Value;
            float urgent=mission?Mathf.InverseLerp(48,8,game.TimeLeft):0;
            float mix=music*(Time.unscaledTime<duckUntil?.34f:unlocked?.62f:1);
            float step=Time.unscaledDeltaTime*.32f;
            engine.volume=Mathf.MoveTowards(engine.volume,ending?0:.19f*effects,step);
            pad.volume=Mathf.MoveTowards(pad.volume,ending?0:mix*(mission?.8f:.38f),step);
            pulse.volume=Mathf.MoveTowards(pulse.volume,mix*urgent*.82f,step);
        }

        void OnDestroy()
        {
            foreach(var source in new[]{engine,pad,pulse,cues})
            {
                if(!source)continue;
                source.Stop();
                if(source.clip)Destroy(source.clip);
                Destroy(source);
            }
            foreach(var clip in new[]{click,release,connected,fault,arrival,abort})
                if(clip)Destroy(clip);
        }
    }
}
