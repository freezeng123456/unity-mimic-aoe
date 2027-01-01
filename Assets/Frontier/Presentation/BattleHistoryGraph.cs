using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Frontier
{
    internal enum BattleMetric { Army, Workers, Income, Population, Shipments, Kills }

    // A single small UI mesh. The marker snaps to a real, synchronized sample for
    // all seats. Interpolated line segments are never reported as measurements.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class BattleHistoryGraph : MaskableGraphic,IPointerDownHandler,IDragHandler
    {
        public BattleHistoryGraph(){useLegacyMeshGeneration=false;}
        BattleSample[] samples;
        int seats,selected,ceiling;
        BattleMetric metric;
        Action<int> select;
        public int Ceiling=>ceiling;
        public int Cursor=>selected;
        public static Color Seat(int seat)=>Color.Lerp(ProceduralArt.OwnerColor(seat),Color.white,.32f);
        public static int Value(BattleSample row,BattleMetric column)=>column switch
        {
            BattleMetric.Army=>row.army,BattleMetric.Workers=>row.workers,
            BattleMetric.Income=>row.income,BattleMetric.Population=>row.population,
            BattleMetric.Shipments=>row.shipments,_=>row.kills
        };

        public void SetData(BattleSample[] data,int count,Action<int> handler)
        {
            seats=count;samples=data;select=handler;selected=data.Length-count;
            raycastTarget=true;
        }
        public void Show(BattleMetric column)
        {
            metric=column;
            int largest=0;
            foreach(var point in samples)largest=Math.Max(largest,Value(point,column));
            int scale=1;
            while(largest>40f*scale)scale*=10;
            ceiling=Mathf.Max(scale*4,Mathf.CeilToInt(largest/(scale*4f))*scale*4);
            SetVerticesDirty();
            select(selected);
        }
        public void OnPointerDown(PointerEventData evt)=>Pick(evt);
        public void OnDrag(PointerEventData evt)=>Pick(evt);
        void Pick(PointerEventData evt)
        {
            if(samples==null||!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                rectTransform,evt.position,evt.pressEventCamera,out var point))return;
            Rect bounds=rectTransform.rect;
            float second=Mathf.InverseLerp(bounds.xMin,bounds.xMax,point.x)*samples[samples.Length-1].time;
            int best=0;
            for(int i=seats;i<samples.Length;i+=seats)
                if(Mathf.Abs(second-samples[i].time)<Mathf.Abs(second-samples[best].time))best=i;
            if(selected==best)return;
            selected=best;SetVerticesDirty();select(selected);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if(samples==null||samples.Length==0||ceiling==0)return;
            Rect bounds=rectTransform.rect;
            float end=samples[samples.Length-1].time;
            void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color ink)
            {
                int n=mesh.currentVertCount;
                mesh.AddVert(a,ink,Vector2.zero);mesh.AddVert(b,ink,Vector2.zero);
                mesh.AddVert(c,ink,Vector2.zero);mesh.AddVert(d,ink,Vector2.zero);
                mesh.AddTriangle(n,n+1,n+2);mesh.AddTriangle(n,n+2,n+3);
            }
            void Line(Vector2 a,Vector2 b,float width,Color ink)
            {
                var offset=Vector2.Perpendicular(b-a).normalized*(width*.5f);
                Quad(a+offset,b+offset,b-offset,a-offset,ink);
            }
            void Gem(Vector2 center,float size,Color ink)
            {
                var up=Vector2.up*size;var right=Vector2.right*size;
                Quad(center+up,center+right,center-up,center-right,ink);
            }
            Vector2 At(int index)=>new Vector2(bounds.xMin+(end>0?samples[index].time/end:0)*bounds.width,
                bounds.yMin+Value(samples[index],metric)/(float)ceiling*bounds.height);
            var grid=new Color(.82f,.76f,.57f,.22f);
            for(int i=0;i<=4;i++)
            {
                float x=bounds.xMin+i*bounds.width/4,y=bounds.yMin+i*bounds.height/4;
                Line(new Vector2(bounds.xMin,y),new Vector2(bounds.xMax,y),1.2f,grid);
                Line(new Vector2(x,bounds.yMin),new Vector2(x,bounds.yMax),1,grid);
            }
            // Different marker sizes keep overlapping armies distinguishable.
            for(int seat=0;seat<seats;seat++)
            {
                var color=Seat(seat);
                for(int i=seats+seat;i<samples.Length;i+=seats)
                {
                    var a=At(i-seats);var b=At(i);
                    Line(a,b,3.4f-seat*.5f,color);
                    if(samples[i].age>samples[i-seats].age)
                    {
                        Gem(b,6,new Color(1,.84f,.45f));
                        Gem(b,3,new Color(.12f,.15f,.16f));
                    }
                }
            }
            float now=At(selected).x;
            Line(new Vector2(now,bounds.yMin),new Vector2(now,bounds.yMax),1.8f,new Color(1,.84f,.52f,.9f));
            for(int seat=0;seat<seats;seat++)
            {
                var position=At(selected+seat);float radius=7-seat;
                Gem(position,radius+1.4f,new Color(.04f,.07f,.08f));
                Gem(position,radius,Seat(seat));
            }
        }
    }
}
