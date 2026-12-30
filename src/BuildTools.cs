using System;
using System.Windows.Input;
namespace Foley
{
    sealed partial class Game
    {
        Body Position(Body b,V v){
            double x=v.X,y=v.Y;
            if(grid){
                x=30+Math.Round((x-30)/22)*22;
                y=Level.B-b.HY-Math.Round((Level.B-b.HY-y)/22)*22;
            }
            b.P=new V(Limit(x,Level.L+b.HX,Level.R-b.HX),Limit(y,Level.T+b.HY,Level.B-b.HY));
            return b;
        }
        Body AtPointer(Kind k,V v){
            Body b=Archive.New(0,0).Add(k,0,0).Parts[0];
            return Position(b,v);
        }
        int Under(){
            for(int j=design.Parts.Count-1;j>=0;j--){
                Body a=design.Parts[j];if((a.Nearest(pointer)-pointer).Len<=5)return j;
            }
            return -1;
        }
        void EditorDown(string id){
            if(exitPrompt){if(id.Length>0)Do(id);return;}
            if(id.StartsWith("edit/part")){
                Do(id);fromRack=brush>=0;editDrag=fromRack;
                beforeMove=null;return;
            }
            if(id.Length>0){Do(id);return;}
            if(!InField)return;
            if(brush>=0){Place();return;}
            if((pointer-design.Origin).Len<54){
                selected=-2;offset=pointer-design.Origin;
                beforeMove=design.Copy();editDrag=true;fromRack=false;return;
            }
            selected=Under();
            if(selected>=0){
                offset=pointer-design.Parts[selected].P;beforeMove=design.Copy();
                editDrag=true;fromRack=false;
            }
        }
        void Place(){
            if(brush<0||!InField)return;
            if(design.Parts.Count>=Level.Limit){Info("这一关的道具已满");return;}
            if(brush==(int)Kind.Gate&&design.Parts.FindAll(q=>q.K==Kind.Gate).Count>=2){
                Info("同一关最多放置一对传送门");return;
            }
            Track(design.Copy());Body given=AtPointer((Kind)brush,pointer);
            design.Parts.Add(given);selected=design.Parts.Count-1;mixer.Hit(5,0);
            if((Keyboard.Modifiers&ModifierKeys.Shift)==0)brush=-1;else selected=-1;
        }
        void EditorMove(){
            if(!editDrag||fromRack||(pointer-press).Len<3)return;
            if(selected==-2){design.Origin.Y=Limit(pointer.Y-offset.Y,175,632);return;}
            if(selected<0)return;
            design.Parts[selected]=Position(design.Parts[selected],pointer-offset);
        }
        void RollbackEdit(){
            if(beforeMove!=null)design=beforeMove;
            beforeMove=null;editDrag=fromRack=false;
        }
        void EditorUp(){
            if(!editDrag)return;
            EditorMove();editDrag=false;
            if(fromRack){fromRack=false;if(InField)Place();return;}
            if(beforeMove==null)return;
            if(selected!=-1&&(pointer-press).Len>3)Track(beforeMove);
            else design=beforeMove;
            beforeMove=null;
        }
        void DeleteAt(){
            if(exitPrompt){exitPrompt=false;return;}
            if(editDrag){RollbackEdit();return;}
            if(brush>=0){brush=-1;return;}
            selected=Under();RemoveSelection();
        }
        void RemoveSelection(){
            if(selected<0){Info("先点击场内的道具");return;}
            Track(design.Copy());design.Parts.RemoveAt(selected);selected=-1;mixer.Hit(5,1);
        }
        void RotateProp(double angle){Resize(angle,0);}
        void Resize(double angle,double step){
            if(exitPrompt||editDrag)return;
            if(selected<0&&InField)selected=Under();
            if(selected<0){Info("先选一根木梁、钢板、弹板或玻璃");return;}
            Body a=design.Parts[selected];double w=a.W*2,h=a.H*2;
            if(a.K!=Kind.Steel&&a.K!=Kind.Wood&&a.K!=Kind.Glass&&a.K!=Kind.Drum){
                Info("只有长条道具可以旋转和改变长度");return;
            }
            if(w>=h)w=Limit(w+step,74,578);else h=Limit(h+step,74,578);
            Track(design.Copy());
            Body b=new Body(a.K,0,0,w,h,(a.A/V.Rad+angle)%360);
            design.Parts[selected]=Position(b,a.P);
        }
        void EditorKey(Key k){
            if(exitPrompt)return;
            if(k==Key.Delete||k==Key.Back)RemoveSelection();
            if(k==Key.Enter)EditorAction("test");
            if(k==Key.Q||k==Key.E)RotateProp(k==Key.Q?-15:15);
            if(k==Key.OemPlus||k==Key.Add)Resize(0,22);
            if(k==Key.OemMinus||k==Key.Subtract)Resize(0,-22);
            if(Keyboard.Modifiers.HasFlag(ModifierKeys.Control)){
                if(k==Key.S)EditorAction("save");
                if(k==Key.Z)EditorAction("undo");
                if(k==Key.Y)EditorAction("redo");
            }
        }
    }
}
