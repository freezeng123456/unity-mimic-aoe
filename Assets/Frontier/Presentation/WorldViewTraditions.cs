using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public sealed partial class WorldView
    {
        // Reuse the normal selection ring. A second, thinner ring marks a
        // staffing radius. Only true same-bank links get a line to a neighbour.
        LineRenderer supportRadius;
        readonly List<LineRenderer> traditionLinks=new List<LineRenderer>();
        readonly List<Vector2> linkTargets=new List<Vector2>();
        int displayedLinks;

        void ShowTraditionLinks(int count)
        {
            for(int i=count;i<displayedLinks;i++)SetActive(traditionLinks[i].gameObject,false);
            displayedLinks=count;
        }

        void UpdateTraditionLinks(string id,Vector2 origin,int source,float reach,float support,bool active)
        {
            int used=0;
            if(reach>0&&id is ("house" or World.AztecChinampa))
            {
                game.World.TraditionLinks(game.ObserverPlayer,id,source,origin,linkTargets);
                foreach(var destination in linkTargets)
                {
                    if(used==traditionLinks.Count)
                    {
                        var added=NewLine("Linked district",.09f);added.positionCount=9;
                        traditionLinks.Add(added);
                    }
                    var link=traditionLinks[used++];
                    SetActive(link.gameObject,true);
                    TintLine(link,active?new Color(.37f,.91f,.69f):new Color(1,.78f,.37f));
                    for(int i=0;i<link.positionCount;i++)
                    {
                        var point=Vector2.Lerp(origin,destination,i/8f);
                        link.SetPosition(i,new Vector3(point.x,game.World.SurfaceHeight(point,false)+.2f,point.y));
                    }
                }
            }
            ShowTraditionLinks(used);
            if(support<=0)
            {
                if(supportRadius!=null)SetActive(supportRadius.gameObject,false);
                return;
            }
            if(supportRadius==null)
            {
                supportRadius=NewLine("Staffing radius",.065f);
                supportRadius.loop=true;supportRadius.positionCount=32;
                TintLine(supportRadius,new Color(1f,.78f,.42f));
            }
            SetRing(supportRadius,origin,support,false);
            SetActive(supportRadius.gameObject,true);
        }
    }
}
