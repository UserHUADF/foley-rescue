using System;
using System.Collections.Generic;
namespace Foley
{
    // Snapshots share an immutable map. Scrubbing never advances the simulation
    // or calls the audio device. Editing at the playhead discards only the future.
    sealed class Timeline
    {
        public Level Map;
        public Take Plan;
        public List<World> Frames=new List<World>();
        public int Cursor;
        public int End {get{return Frames.Count-1;}}
        public World Current {get{return Frames[Cursor];}}
        public Timeline(Level map,Take plan){
            Map=map;Plan=plan;
            Frames.Add(new World(map,plan.Velocity));
        }
        public bool Step(){
            if(Current.Over)return false;
            if(Cursor==End)Frames.Add(Current.Next(Plan));
            Cursor++;return true;
        }
        public void Rerun(){
            while(Step()){}
            Cursor=0;
        }
        public void Go(int t){Cursor=Math.Max(0,Math.Min(End,t));}
        public void Fork(){
            if(Cursor<End)Frames.RemoveRange(Cursor+1,End-Cursor);
            Plan.Rebase(Cursor);
        }
        public void Launch(V v){
            Cursor=0;Frames.Clear();Plan.Velocity=v;Plan.Rebase(0);
            Frames.Add(new World(Map,v));
        }
    }
}
