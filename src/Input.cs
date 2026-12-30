using System;
using System.Windows;
using System.Windows.Input;
namespace Foley
{
    sealed partial class Game
    {
        bool Grabbing {get{return aiming||dragging||sliding||editDrag;}}
        bool InField {get{return pointer.X>=20&&pointer.X<=1580&&pointer.Y>=94&&pointer.Y<724;}}
        bool LiveBoard {get{return page==Page.Play&&!Cinematic&&mode!=Mode.End;}}
        V AimAt(V p){
            V a=p-Map.Origin;
            if(a.X< -8)a*= -2.2;
            return (a*2.75).MaxLen(1290);
        }
        void CancelGrab(){
            if(editDrag)RollbackEdit();
            aiming=dragging=sliding=fromTray=false;
            dragStamp=-1;chosenTool=-1;
            if(IsMouseCaptured)ReleaseMouseCapture();
        }
        void UpdateMouse(MouseEventArgs e){
            Point p=e.GetPosition(this);
            pointer=new V((p.X-ox)/scale,(p.Y-oy)/scale);
            Cursor=Pick().Length>0?Cursors.Hand:InField&&(LiveBoard||page==Page.Editor)?Cursors.Cross:Cursors.Arrow;
        }
        string Pick(){
            for(int i=zones.Count-1;i>=0;i--)if(zones[i].Bounds.Contains(pointer.X,pointer.Y))return zones[i].ID;
            return "";
        }
        bool Hot(string id,double x,double y,double w,double h){
            Rect r=new Rect(x,y,w,h);
            bool hit=(keyboard==-1&&r.Contains(pointer.X,pointer.Y))||keyboard==zones.Count;
            if(hit)hover=zones.Count;
            zones.Add(new Zone{ID=id,Bounds=r});return hit;
        }
        int Closest(){
            if(!LiveBoard)return -1;
            int n=-1;double dist=49;
            for(int i=0;i<Take.Capacity;i++){
                if(!film.Plan.Slots[i].HasValue||Now.Triggered[i]!=0)continue;
                double r=(pointer-film.Plan.Slots[i].Value.P).Len;
                if(r<dist){dist=r;n=i;}
            }
            return n;
        }
        void SelectStamp(int tool,bool grab){
            if(!LiveBoard||!Map.Has((Trick)tool))return;
            PauseIfPlaying();
            if(chosenTool==tool){chosenTool=-1;return;}
            if(film.Plan.Count>=Map.Budget){Info("贴纸已用完。右键收回，或倒带到触发前。");return;}
            chosenTool=tool;dragStamp=-1;hotStamp=-1;
            pending=new Stamp((Trick)tool,pointer,-36,film.Cursor);
            if(grab){fromTray=dragging=true;}
            mixer.Hit(tool==0?2:tool==1?5:tool==2?3:13,1);
        }
        int slideRange;
        bool turnGrip;
        void Move(){
            if(page==Page.Editor){EditorMove();return;}
            if(page!=Page.Play)return;
            hotStamp=Closest();
            if(sliding){Scrub();return;}
            if(dragging){
                if(fromTray||dragStamp>=0&&!turnGrip)pending.P=pointer;
                else if(pending.Type==Trick.Punch&&(pointer-press).Len>10)pending.Angle=(pointer-pending.P).Degrees;
            }
            if(aiming||dragging)InvalidateVisual();
        }
        void Scrub(){
            int t=(int)Math.Round(Limit((pointer.X-timeX)/timeW)*slideRange);
            Seek(t);
        }
        void Down(){
            if(Grabbing)return;
            press=pointer;
            string id=Pick();
            if(page==Page.Editor){EditorDown(id);return;}
            if(page==Page.Play){
                if(id=="seek"){
                    slideRange=Math.Max(1,film.End);sliding=true;Scrub();return;
                }
                if(id.StartsWith("stamp/")){
                    SelectStamp(int.Parse(id.Substring(6)),true);return;
                }
                if(id.Length>0){Do(id);return;}
                if(!InField||!LiveBoard)return;
                hotStamp=Closest();turnGrip=false;
                if(chosenTool>=0){
                    pending=new Stamp((Trick)chosenTool,pointer,-36,film.Cursor);
                    dragging=true;fromTray=false;dragStamp=-1;return;
                }
                for(int i=0;i<film.Plan.Slots.Length;i++){
                    if(!film.Plan.Slots[i].HasValue||Now.Triggered[i]>0)continue;
                    Stamp g=film.Plan.Slots[i].Value;
                    if(g.Type==Trick.Punch&&(g.P+V.Dir(g.Angle)*84-pointer).Len<25){
                        hotStamp=i;turnGrip=true;break;
                    }
                }
                if(hotStamp>=0){
                    PauseIfPlaying();dragStamp=hotStamp;
                    pending=film.Plan.Slots[dragStamp].Value;fromTray=false;dragging=true;return;
                }
                if(mode==Mode.Ready){aiming=true;return;}
                ToggleRun();return;
            }
            Do(id);
        }
        void Up(){
            if(page==Page.Editor){EditorUp();return;}
            if(page!=Page.Play)return;
            if(sliding){Scrub();sliding=false;return;}
            if(aiming){
                aiming=false;
                if(pointer.X>=0&&pointer.X<=1600&&pointer.Y>=0&&pointer.Y<750)Fire(AimAt(pointer));
                return;
            }
            if(!dragging)return;
            Move();dragging=false;
            if(fromTray&&!InField){
                fromTray=false;
                if((pointer-press).Len>32)chosenTool=-1;
                return;
            }
            if(dragStamp>=0&&pending.Type==Trick.Punch&&(pointer-press).Len<5&&!turnGrip){
                pending=film.Plan.Slots[dragStamp].Value;pending.Angle=(pending.Angle+45)%360;
            }
            bool valid=pending.P.X>=23&&pending.P.X<=1577&&pending.P.Y>=97&&pending.P.Y<=722;
            if(valid){
                int i=dragStamp>=0?dragStamp:film.Plan.FirstFree;
                if(i>=0){
                    film.Fork();pending.Born=film.Cursor;
                    film.Plan.Slots[i]=pending;
                    mixer.Hit(5,i);hotStamp=i;
                }
            }else if(dragStamp>=0&&pointer.Y>735){
                film.Fork();film.Plan.Slots[dragStamp]=null;
            }
            fromTray=turnGrip=false;chosenTool=dragStamp=-1;
        }
        void Right(){
            if(Grabbing||chosenTool>=0){CancelGrab();return;}
            if(page==Page.Editor){DeleteAt();return;}
            if(LiveBoard){
                int i=Closest();
                if(i>=0){PauseIfPlaying();film.Fork();film.Plan.Slots[i]=null;hotStamp=-1;mixer.Hit(9,0);}
                else PauseIfPlaying();
            }else if(page!=Page.Home)Back();
        }
        void Rotate(double delta){
            if(page==Page.Editor){RotateProp(delta);return;}
            if(!LiveBoard)return;
            int i=Closest();
            if(i>=0){
                Stamp s=film.Plan.Slots[i].Value;if(s.Type!=Trick.Punch)return;
                PauseIfPlaying();film.Fork();s.Angle=(s.Angle+delta)%360;
                s.Born=film.Cursor;film.Plan.Slots[i]=s;
            }
        }
        void PressKey(object sender,KeyEventArgs e){
            Key k=e.Key==Key.System?e.SystemKey:e.Key==Key.ImeProcessed?e.ImeProcessedKey:e.Key;
            if(k==Key.F4&&Keyboard.Modifiers.HasFlag(ModifierKeys.Alt))return;
            e.Handled=true;
            if(e.IsRepeat&&k!=Key.Left&&k!=Key.Right&&k!=Key.Z&&k!=Key.Q&&k!=Key.E)return;
            if(k==Key.Escape){Back();return;}
            if(k==Key.F11||k==Key.Enter&&Keyboard.Modifiers.HasFlag(ModifierKeys.Alt)){Do("full");return;}
            if(page==Page.Print){if(k==Key.Enter&&printing==null)LeavePrint();return;}
            if(k==Key.M){Do("sound");return;}
            if(Grabbing)return;
            if(page==Page.Editor){EditorKey(k);return;}
            if(page==Page.Play){
                if(mode==Mode.End){
                    if(k==Key.Return){Do(Now.Victory?"next":"retry");return;}
                    if(k==Key.P){Do("replay");return;}
                }
                if(k==Key.R){Do("retry");return;}
                if(k==Key.Space||k==Key.Return){ToggleRun();return;}
                if(k==Key.Z||k==Key.Left){if(film.End>0)Seek(film.Cursor-24);return;}
                if(k==Key.Right&&film.End>0){Seek(film.Cursor+15);return;}
                if(k==Key.Home&&film.End>0){Seek(0);return;}
                if(k==Key.Tab){Do("speed");return;}
                if(k==Key.E&&(Cinematic||mode==Mode.End)){Do("export");return;}
                if(k>=Key.D1&&k<=Key.D4){SelectStamp(k-Key.D1,false);return;}
                if(k==Key.H){help=!help;return;}
                if(k==Key.Back&&LiveBoard)ResetShot(true);
                return;
            }
            if(page==Page.Book){
                if(k==Key.Left||k==Key.Right){chapter=(chapter+(k==Key.Left?3:1))%4;keyboard=-1;return;}
                if(k>=Key.D1&&k<=Key.D8){Do("start/"+(chapter*8+(k-Key.D1)));return;}
            }
            if(k==Key.Tab||k==Key.Up||k==Key.Down||k==Key.Right||k==Key.Left){
                int dir=k==Key.Up||k==Key.Left||Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)?-1:1;
                if(zones.Count>0)keyboard=keyboard<0?(dir>0?0:zones.Count-1):(keyboard+dir+zones.Count)%zones.Count;
                return;
            }
            if(k==Key.Enter||k==Key.Space){
                if(keyboard>=0&&keyboard<zones.Count)Do(zones[keyboard].ID);
                else if(page==Page.Home)Do("start");
                else if(page==Page.Book)Do("start/"+(chapter*8));
                else if(page==Page.Slots)OpenSlot(0);
                else Back();
            }
        }
    }
}
