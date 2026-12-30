using System;
using System.Collections.Generic;

namespace Foley
{
    sealed partial class Game
    {
        void SetArt(int id,double t,bool minimal=false){
            Cover(scenery[id],0,0,1600,900,.7);
            if(minimal)return;
            if(!Save.Reduced)for(int i=0;i<(id==2?22:14);i++){
                double x=20+(i*661+t*3)%1560+Sin(i+t*.14)*11;
                double y=760-(i*263+t*(id==2?11:4))%728;
                if(id==2){Dot(x,y,3+i%7,"31A6FFFF","86F4FFFA",1.2);Dot(x-2,y-2,1.6,Paper);}
                else if(id==0)Oval(x,y,7+i%11,1.2,"6DFFE4AF");
                else Spark(x,y,2+2*Sin(i+t*.37),"9EFFFCD5");
            }
            // Floor, footlights and the vertical stage edges are also the colliders.
            Gradient(0,608,1600,134,"00131D20","660C1C22");
            Box(0,Level.B,1600,192,"1A3343",0,Black,5);
            Box(0,Level.B+2,1600,8,Levels.Colors[id]);
            for(int i=0;i<17;i++){
                Line(i*98,Level.B+2,i*98+8,Level.B+11,Ink,4);
                Rivet(i*98+26,Level.B+21,4);
            }
            for(int i=0;i<2;i++){
                double x=i==0?0:1581;
                Box(x,87,19,643,"223847",0,Ink,3);
                for(int k=0;k<15;k++)Box(x+4,110+k*42,10,18,"425869",2);
                Box(x+(i==0?15:0),90,4,635,"88CDF6EE");
            }
            Box(0,83,1600,11,"25394B",0,Black,3);
        }
        void Board(Level map,World w,Take plan,double t,bool miniature,bool editing,bool movie=false){
            if(miniature){
                Box(0,0,1600,900,"081820");SetArt(map.Set,0,true);
                Box(0,724,1600,176,"BF172939");
            }
            int f=w==null?0:w.Frame;
            for(int i=0;i<map.Parts.Count;i++){
                Body b=w==null?map.Parts[i]:w.Items[i];
                if(b.Gone||b.K!=Kind.Cage)continue;
                // Overhead suspension wires fasten the small actor cages to the set.
                Line(b.P.X-24,85,b.P.X-24,b.P.Y-41,"87402827",2.4);
                Line(b.P.X+24,85,b.P.X+24,b.P.Y-41,"87402827",2.4);
            }
            double baseY=map.Origin.Y+85;
            if(baseY<724){
                Box(43,baseY,171,748-baseY,"273744",2,Black,4.5);
                for(int j=0;j<2;j++)Line(55+j*143,baseY+3,55+j*143,724,"60717C",7);
                Box(29,baseY-6,201,22,"596C76",4,Black,4);
                Stripe(38,baseY,182,10,Gold);
            }
            bool loaded=editing||w==null||f==0;
            V direction=plan==null||plan.Velocity.Len<10?new V(1,-.45):plan.Velocity;
            if(!miniature&&aiming&&!movie)direction=AimAt(pointer);
            Launcher(map.Origin,direction,t,loaded);
            for(int layer=0;layer<2;layer++)for(int j=0;j<map.Parts.Count;j++){
                Body b=w==null?map.Parts[j]:w.Items[j];if(b.Gone)continue;
                if((b.K==Kind.Cage||b.K==Kind.Film)!=(layer==1))continue;
                Piece(b,t,f,j,miniature,editing);
            }
            if(plan!=null){
                int i=0;
                foreach(Stamp? s in plan.Slots){
                    int n=i++;
                    if(!s.HasValue||(!movie&&dragStamp==n)||(movie&&(s.Value.Born>f||w.Triggered[n]>0)))continue;
                    bool planned=s.Value.Born>f;
                    if(planned)Op(.48);
                    Sticker(s.Value,n,w==null?0:w.Triggered[n],t,miniature,!movie&&hotStamp==n);
                    if(planned)Pop();
                }
            }
            if(miniature||editing||w==null){
                Bird(map.Origin.X,map.Origin.Y,miniature?.88:.72,-10,t,true,false,false,false,Save.Helmet);
            }
        }
        void Trail(Timeline clip,int idx,bool faint=false){
            int step=faint?4:2;
            int length=faint?clip.End:23;
            for(int j=Math.Max(0,clip.Cursor-length);j<clip.Cursor;j+=step){
                World w=clip.Frames[j];
                if(idx>=w.Count||w.Cast[idx].Gone)continue;
                V a=w.Cast[idx].P;
                double c=(j-clip.Cursor+length)/(double)Math.Max(1,length);
                if(faint){Dot(a.X,a.Y,3.2,"99FFFFF4",Black,1.2);continue;}
                double r=Limit(c)*w.Cast[idx].R*.51;
                Dot(a.X,a.Y,r,w.Cast[idx].Through>j?"955946CF":"C9EF652E");
                Dot(a.X,a.Y,r*.73,"C9FFE180");
            }
        }
        void CastOn(Timeline clip,double t,int tail,bool movie){
            World w=clip.Current;
            for(int i=0;i<w.Count;i++){
                Duck b=w.Cast[i];if(b.Gone)continue;
                if(w.Frame>0&&Save.Trail&&!Save.Reduced)Trail(clip,i);
                double a=b.Angle/V.Rad;
                if(w.Frame==0){
                    V dir=aiming&&!movie?AimAt(pointer):clip.Plan.Velocity;
                    a=dir.Len>10?Limit(dir.Degrees*.47,-35,24):-8+Sin(t*.9)*3;
                }else a=Limit(b.D.Degrees*(b.D.X<0?-1:1),-33,42)+Sin(a*.033)*14;
                bool ghost=b.Through>=w.Frame&&w.Frame>0;
                double scale=b.R/45;
                Oval(b.P.X,718,scale*55,6+6*scale,"5D1F1A2C");
                if(ghost){Dot(b.P.X,b.P.Y,b.R+10,"79C4ABFD",White,3);Ring(b.P.X,b.P.Y,b.R+22,Paper,3,8,t*.8);Op(.73);}
                Bird(b.P.X,b.P.Y,scale,a,t,true,b.D.X< -35,w.Frame-b.Last<5,tail>0&&w.Victory,Save.Helmet);
                if(ghost)Pop();
            }
        }
        static double Rnd(int n){double z=Sin(n*37.029)*37349.44;return z-Math.Floor(z);}
        void Burst(Flash ev,int tick,int seed,bool words){
            double s=(tick+1)/60.0;
            V v=ev.Pos;
            Hit h=ev.H;
            if(!words&&h==Hit.Saved){
                if(tick<65){
                    double u=tick/65.0;
                    Op(Limit(2-2*u));
                    Bird(v.X+Sin(u*8)*43,v.Y-266*u-56*Sin(u*Math.PI),.71+u*.25,Sin(u*14)*10,seed+s*35,false,false,false,true);
                    Pop();
                }
            }
            if(tick>43)return;
            bool explosion=h==Hit.Bang;
            string col=h==Hit.Shards?"98F5FF":h==Hit.Crash?"ECA058":h==Hit.Ghost?"D1BAFF":h==Hit.Bounce?Paper:h==Hit.Spring?"AEF966":h==Hit.Splash?"FF6045":Gold;
            if(!words){
                if(tick<23){
                    double u=(tick+1)/24.0;
                    double size=explosion?ev.Strength: h==Hit.Bounce?47:88;
                    Op((1-u)*(explosion?.84:.59));
                    double rad=size*(1-(1-u)*(1-u));
                    Dot(v.X,v.Y,rad,null,explosion?"FFEBC1":col,(1-u)*13+1);
                    if(explosion){
                        for(int j=0;j<9;j++){
                            double theta=j*2.8;
                            V p=v+V.Dir(theta*57.3)*(rad*.52);
                            Dot(p.X,p.Y,(1-u)*Math.Min(1,u*5)*49+5,j%2==0?"F54B1D":"FF9B19",Dark,3.6);
                        }
                        Star(v.X,v.Y,rad*.9,Gold,null,0,12,.53,s);
                        Star(v.X,v.Y,rad*.59,Paper,null,0,14,.43,-s);
                    }
                    Pop();
                }
                if(Save.Reduced)return;
                int particles=h==Hit.Bounce||h==Hit.Clonk?5:explosion?22:12;
                double u2=tick/44.0;
                Op(1-u2*u2);
                for(int i=0;i<particles;i++){
                    double a=Rnd(seed+i*11)*6.283,l=Rnd(seed+i*7+15);
                    double speed=(130+l*310)*(explosion?1.6:1);
                    double x=v.X+Cos(a)*s*speed,y=v.Y+Sin(a)*s*speed+s*s*540-s*127;
                    At(x,y,(.67+l*.85)*(1-u2*.27),a*200+s*573);
                    if(h==Hit.Crash)Box(-10,-4,22,9,l<.4?"AC5929":"ECAB57",2,Black,2.5);
                    else if(h==Hit.Shards)Poly("AEFEFFFF","206182",1.6,-10,-3,-8,8,14,-9);
                    else if(i%3==0)Star(0,0,8,col,Black,1.8);
                    else Box(-3,-6,6,13,i%2==0?col:Paper,2);
                    Pop();
                }
                Pop();return;
            }
            if(tick>35)return;
            string text=h==Hit.Bang?"轰！":h==Hit.Reel?"+450":h==Hit.Spring?"蹦！":h==Hit.Punch?"砰！":h==Hit.Split?"嘎嘎嘎！":h==Hit.Saved?"得救啦！":h==Hit.Splash?"哎哟！":h==Hit.Ghost?"咻！":"";
            if(text.Length==0)return;
            double alpha=Limit(1-(tick-20)/16.0);
            Op(alpha);
            double xx=Limit(v.X+(explosion?28:-8),115,1485);
            double yy=Limit(v.Y-(h==Hit.Saved?101:66)-tick*1.94,141,662);
            At(xx,yy,.68+.35*Ease(tick/5.0),-10);
            if(explosion)Star(0,0,58,Coral,Black,4,11,.77);
            OutlineText(text,0,0,explosion?48:h==Hit.Saved?27:31,h==Hit.Saved?Sky:Paper);Pop(2);
        }
        void Playfield(Timeline clip,bool movie=false,int linger=0){
            Level map=clip.Map;World w=clip.Current;
            double t=w.Frame==0&&!movie?clock*5:(w.Frame+linger)*.17;
            double shake=0;
            if(!Save.Reduced&&(movie||mode==Mode.Flight||mode==Mode.Replay)){
                for(int j=Math.Max(1,w.Frame-11);j<=w.Frame;j++){
                    var es=clip.Frames[j].Events;if(es==null)continue;
                    foreach(Flash ev in es)if(ev.H==Hit.Bang||ev.H==Hit.Saved)
                        shake=Math.Max(shake,(ev.H==Hit.Bang?10:3)*Limit(1-(w.Frame+linger-j)/12.0));
                }
            }
            Clip(0,84,1600,661);
            SetArt(map.Set,t);
            At(Sin(t*21)*shake,Cos(t*17)*shake);
            Board(map,w,clip.Plan,t,false,false,movie);
            if(!movie&&mode==Mode.Ready&&oldPath!=null&&Save.Trail)Trail(oldPath,0,true);
            for(int pass=0;pass<2;pass++){
                if(pass==1)CastOn(clip,t,linger,movie);
                for(int j=Math.Max(1,w.Frame+linger-66);j<=w.Frame;j++){
                    var es=clip.Frames[j].Events;if(es==null)continue;
                    int n=0;
                    foreach(Flash ev in es)Burst(ev,w.Frame+linger-j,j*97+n++*11,pass==1);
                }
            }
            Pop();
            if(!movie)Overlay();
            Pop();
        }
    }
}
