using UnityEngine;
using UnityEngine.UI;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        private EntityPortraits portraits;
        private EntityPortraitBinding selectionPortrait;

        private EntityPortraitBinding AddEntityPortrait(Transform parent,Rect bounds,Graphic fallback)
        {
            if(portraits==null)portraits=gameObject.AddComponent<EntityPortraits>();
            var image=Rect(parent,"Model portrait",bounds).gameObject.AddComponent<RawImage>();
            image.raycastTarget=false;image.enabled=false;
            var binding=image.gameObject.AddComponent<EntityPortraitBinding>();
            binding.Initialize(portraits,image,fallback,game);
            return binding;
        }

        private void BindEntityPortrait(EntityPortraitBinding portrait,EntityDef definition,int owner,bool available=true)
        {
            var world=game.World;
            var player=owner>=0&&owner<world.Players.Length?world.Players[owner]:null;
            portrait.Bind(definition,player?.civilization,player?.age??1,owner,world.MapId,available);
        }

        private void AddRecruitmentPortrait(Button button,Rect bounds,EntityDef definition)
        {
            if(definition==null)return;
            float side=bounds.height-12;
            var text=button.GetComponentInChildren<FrontierInterfaceText>();
            Position(text.rectTransform,side+17,3,bounds.width-side-25,bounds.height-6);
            text.resizeTextForBestFit=true;
            text.resizeTextMinSize=12;
            text.resizeTextMaxSize=15;
            text.verticalOverflow=VerticalWrapMode.Truncate;
            var portrait=AddEntityPortrait(button.transform,new Rect(6,6,side,side),null);
            BindEntityPortrait(portrait,definition,game.LocalPlayerSlot);
        }

        private EntityDef ProductionPortrait(string caption)
        {
            if(!caption.Contains("\n"))return null;
            string name=caption.Split('\n')[0];
            string civilization=game.World.Players[game.ObserverPlayer].civilization;
            foreach(var definition in game.Rules.entities)
            {
                string displayName=UnitDisplayName(definition,civilization);
                if(name==displayName||name.StartsWith(displayName+" ×",System.StringComparison.Ordinal))return definition;
            }
            return null;
        }
    }

    internal sealed class EntityPortraitBinding : MonoBehaviour
    {
        private EntityPortraits source;
        private RawImage image;
        private Graphic fallback;
        private GameController game;
        private EntityDef definition;
        private string civilization,mapId;
        private int age,owner;
        private bool painted;
        private FrontierHover inspect;
        private RawImage illustration;

        public void InspectOnHover(FrontierHover trigger,RawImage artwork)
        {
            inspect=trigger;
            illustration=artwork;
        }

        public void Initialize(EntityPortraits service,RawImage target,Graphic placeholder,GameController controller)
        {source=service;image=target;fallback=placeholder;game=controller;}

        public void Bind(EntityDef next,string civ,int era,int player,string map,bool available)
        {
            // Only the large badge needs both the painting and the inspectable model.
            if(next!=definition||civ!=civilization||next==null)
            {
                // The musketeer and the field gun carry French colours in the plate.
                bool foreignColours=civ!="france"&&(next?.id is "musketeer" or "cannon");
                var target=illustration!=null?illustration:image;
                painted=CivilizationArt.Paint(target,civ,next?.id)||
                    (!foreignColours&&FieldArt.Paint(target,FieldArt.Subject(next?.id)));
                if(illustration==null&&!painted)image.uvRect=new Rect(0,0,1,1);
            }
            definition=next;civilization=civ;age=era;owner=player;mapId=map;
            image.color=available?Color.white:new Color(.52f,.51f,.49f,.85f);
            if(painted&&illustration==null)
            {
                image.enabled=true;
                if(fallback!=null)fallback.enabled=false;
                return;
            }
            Refresh();
        }

        private void Update(){if(!painted||illustration!=null)Refresh();}
        private void Refresh()
        {
            if(source==null||image==null)return;
            var players=game?.World?.Players;
            var player=players!=null&&owner>=0&&owner<players.Length?players[owner]:null;
            var variant=SkinnedTroopBodies.VariantFor(definition?.id,player);
            var texture=source.Request(definition,civilization,age,owner,mapId,game?.View?.SkinnedUnits,variant);
            image.texture=texture;image.enabled=texture!=null;
            if(illustration!=null)illustration.enabled=painted&&(texture==null||!inspect.Hovering);
            if(fallback!=null)fallback.enabled=texture==null;
        }
    }
}
