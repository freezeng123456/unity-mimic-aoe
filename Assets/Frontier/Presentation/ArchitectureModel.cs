using UnityEngine;

namespace Frontier
{
    // Presentation state only. Buildings retain their simulation footprint and
    // full foundation through construction instead of growing like scaled toys.
    public sealed class ArchitectureModel:MonoBehaviour
    {
        public string Civilization;
        public int Age;
        public Bounds LocalBounds;
        public Transform Walls,Roofs,Details,Scaffold;
        internal Transform TimberFrame,PartialShell,FinishingScaffold;
        internal Transform PalisadeLeft,PalisadeRight;
        private bool palisadeOpen;
        internal void SetPalisadeGate(bool open)
        {
            if(PalisadeLeft==null||PalisadeRight==null||palisadeOpen==open)return;
            palisadeOpen=open;
            PalisadeLeft.localRotation=Quaternion.Euler(0,open?-92:0,0);
            PalisadeRight.localRotation=Quaternion.Euler(0,open?92:0,0);
        }
        int stage=-1;
        public int ConstructionStage(float progress)=>progress>=1?4:progress>=.78f?3:progress>=.55f?2:progress>=.18f?1:0;
        public void SetConstruction(float progress)
        {
            int next=ConstructionStage(progress);
            if(next==stage)return;stage=next;
            bool stagedShell=TimberFrame!=null;
            if(Walls!=null)Walls.gameObject.SetActive(next>=(stagedShell?3:1));
            if(Roofs!=null)Roofs.gameObject.SetActive(next>=(stagedShell?3:2));
            if(Details!=null)Details.gameObject.SetActive(next>=(stagedShell?4:3));
            if(TimberFrame!=null)TimberFrame.gameObject.SetActive(next==1||next==2);
            if(PartialShell!=null)PartialShell.gameObject.SetActive(next==2);
            if(FinishingScaffold!=null)FinishingScaffold.gameObject.SetActive(next==3);
            if(Scaffold!=null)Scaffold.gameObject.SetActive(next<4);
        }
    }
}
